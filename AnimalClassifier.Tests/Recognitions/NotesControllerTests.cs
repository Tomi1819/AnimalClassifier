namespace AnimalClassifier.Tests.Recognitions
{
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Recognitions;
    using AnimalClassifier.Core.Recognitions.Collection.Models;
    using AnimalClassifier.Core.Recognitions.Feedback.Models;
    using AnimalClassifier.Core.Recognitions.Notes.Models;
    using AnimalClassifier.Core.Recognitions.Search.Models;
    using AnimalClassifier.Tests.Support;
    using System.Globalization;
    using System.Net;
    using System.Net.Http.Json;
    using static AnimalClassifier.Core.Recognitions.Notes.NoteMessages;
    using static AnimalClassifier.Core.Recognitions.RecognitionMessages;

    public class NotesControllerTests : ApiTest
    {
        private const string HistoryPath = "/api/history";

        private const string AtTheZoo = "Sofia Zoo, with the kids.\nIt slept the whole time.";
        private const string InTheGarden = "Behind the shed, at dusk.";

        public NotesControllerTests(ApiFactory factory)
            : base(factory)
        {
        }

        [Fact]
        public async Task ANote_WithoutSigningIn_IsRefused()
        {
            var visitor = Factory.CreateClient();

            Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PutAsJsonAsync(NoteOf(1), new NoteRequest { Note = AtTheZoo })).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.DeleteAsync(NoteOf(1))).StatusCode);
        }

        // An image or a video, as either can be worth a note.
        [Theory]
        [InlineData("fox.jpg")]
        [InlineData("fox.mp4")]
        public async Task SetNote_IsShownWithTheRecognition(string fileName)
        {
            var (user, recognition) = await SignInWithRecognitionAsync($"{Guid.NewGuid():N}-{fileName}");

            var kept = await ReadAsync<NoteResponse>(await SetNoteAsync(user, recognition, AtTheZoo));

            Assert.Equal(AtTheZoo, kept.Note);
            Assert.Equal(AtTheZoo, await ReadNoteAsync(user, recognition));
        }

        [Fact]
        public async Task ARecognition_HasNoNote_UntilOneIsSet()
        {
            var (user, recognition) = await SignInWithRecognitionAsync();

            Assert.Null(await ReadNoteAsync(user, recognition));
        }

        [Fact]
        public async Task SetNote_Again_ReplacesTheOneBefore()
        {
            var (user, recognition) = await SignInWithRecognitionAsync();
            (await SetNoteAsync(user, recognition, AtTheZoo)).EnsureSuccessStatusCode();

            (await SetNoteAsync(user, recognition, InTheGarden)).EnsureSuccessStatusCode();

            Assert.Equal(InTheGarden, await ReadNoteAsync(user, recognition));
        }

        [Fact]
        public async Task SetNote_LeavesTheUsersOtherRecognitionsAlone()
        {
            var (user, recognition) = await SignInWithRecognitionAsync();
            var other = await AddRecognitionAsync(recognition.UserId);

            (await SetNoteAsync(user, recognition, AtTheZoo)).EnsureSuccessStatusCode();

            Assert.Null(await ReadNoteAsync(user, other));
        }

        [Fact]
        public async Task SetNote_IsKeptWithoutTheSpaceAroundIt()
        {
            var (user, recognition) = await SignInWithRecognitionAsync();

            var kept = await ReadAsync<NoteResponse>(await SetNoteAsync(user, recognition, $"\n  {AtTheZoo} \n"));

            Assert.Equal(AtTheZoo, kept.Note);
            Assert.Equal(AtTheZoo, await ReadNoteAsync(user, recognition));
        }

        // Kept as it was written, for the page to show as text.
        [Fact]
        public async Task SetNote_InAnyLanguage_IsKeptAsWritten()
        {
            const string note = "\u041b\u044a\u0432 \U0001F981 <b>\"\u0437\u043e\u043e\"</b>";
            var (user, recognition) = await SignInWithRecognitionAsync();

            (await SetNoteAsync(user, recognition, note)).EnsureSuccessStatusCode();

            Assert.Equal(note, await ReadNoteAsync(user, recognition));
        }

        [Fact]
        public async Task SetNote_OfTheMostCharacters_IsKept_AndOneMoreIsRefused()
        {
            var longest = new string('a', Recognition.MaxNoteLength);
            var (user, recognition) = await SignInWithRecognitionAsync();
            (await SetNoteAsync(user, recognition, longest)).EnsureSuccessStatusCode();

            var response = await SetNoteAsync(user, recognition, longest + "a");

            await AssertAnsweredAsync(response, HttpStatusCode.BadRequest, string.Format(CultureInfo.InvariantCulture, NoteTooLong, Recognition.MaxNoteLength));
            Assert.Equal(longest, await ReadNoteAsync(user, recognition));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" \n ")]
        public async Task SetNote_WithNothingInIt_IsRefused_AndKeepsTheOneBefore(string? note)
        {
            var (user, recognition) = await SignInWithRecognitionAsync();
            (await SetNoteAsync(user, recognition, AtTheZoo)).EnsureSuccessStatusCode();

            var response = await SetNoteAsync(user, recognition, note);

            await AssertAnsweredAsync(response, HttpStatusCode.BadRequest, EmptyNote);
            Assert.Equal(AtTheZoo, await ReadNoteAsync(user, recognition));
        }

        // The answer is the one for a recognition that does not exist, so that
        // ids cannot be tested for by asking.
        [Fact]
        public async Task AnotherUsersRecognition_CannotBeGivenANote_OrLoseIts()
        {
            var (owner, recognition) = await SignInWithRecognitionAsync();
            (await SetNoteAsync(owner, recognition, AtTheZoo)).EnsureSuccessStatusCode();
            var stranger = await SignInAsync((await RegisterAsync()).Email);

            await AssertAnsweredAsync(await SetNoteAsync(stranger, recognition, InTheGarden), HttpStatusCode.NotFound, RecognitionNotFound);
            await AssertAnsweredAsync(await stranger.DeleteAsync(NoteOf(recognition.Id)), HttpStatusCode.NotFound, RecognitionNotFound);
            Assert.Equal(AtTheZoo, await ReadNoteAsync(owner, recognition));
        }

        [Fact]
        public async Task RemoveNote_ForgetsIt_AndIsAnsweredTheSameWhenThereIsNone()
        {
            var (user, recognition) = await SignInWithRecognitionAsync();
            (await SetNoteAsync(user, recognition, AtTheZoo)).EnsureSuccessStatusCode();

            var removed = await user.DeleteAsync(NoteOf(recognition.Id));
            var removedAgain = await user.DeleteAsync(NoteOf(recognition.Id));

            Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, removedAgain.StatusCode);
            Assert.Null(await ReadNoteAsync(user, recognition));
        }

        // Each page opens a recognition from its own list, so each list has to
        // carry the note.
        [Fact]
        public async Task EveryListTheUserReads_ShowsTheNote()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            var recognition = await AddRecognitionAsync(account.Id, "Fox", predictionScore: 0.9f);
            (await SetNoteAsync(user, recognition, AtTheZoo)).EnsureSuccessStatusCode();
            await GiveFeedbackAsync(user, recognition, allowsTraining: false);

            var history = await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>(HistoryPath);
            var feedback = await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>("/api/feedback");
            var search = await user.GetFromJsonAsync<List<AnimalSearchResult>>($"{HistoryPath}/search?term=fox");
            var collection = await user.GetFromJsonAsync<CollectionProgress>("/api/collection");

            Assert.Equal(AtTheZoo, Assert.Single(history!.Items).Note);
            Assert.Equal(AtTheZoo, Assert.Single(feedback!.Items).Note);
            Assert.Equal(AtTheZoo, Assert.Single(Assert.Single(search!).Images).Note);
            Assert.Equal(AtTheZoo, Assert.Single(collection!.Animals, animal => animal.BestImage is not null).BestImage!.Note);
        }

        // It was written for the user alone.
        [Fact]
        public async Task AnAdministrator_ReadingTheUsersHistory_IsNotToldTheNote()
        {
            var (user, recognition) = await SignInWithRecognitionAsync();
            (await SetNoteAsync(user, recognition, AtTheZoo)).EnsureSuccessStatusCode();
            var admin = await SignInAsAdministratorAsync();

            var history = await admin.GetFromJsonAsync<PagedResult<RecognitionDetails>>($"/api/admin/users/{recognition.UserId}/history");

            var item = Assert.Single(history!.Items);
            Assert.Equal(recognition.Id, item.Id);
            Assert.Null(item.Note);
        }

        // Letting the model train on an image shares the image, and not what
        // the user wrote about it for themselves.
        [Fact]
        public async Task AnAdministrator_ReviewingFeedback_IsNotToldTheNote()
        {
            var (user, recognition) = await SignInWithRecognitionAsync();
            (await SetNoteAsync(user, recognition, AtTheZoo)).EnsureSuccessStatusCode();
            await GiveFeedbackAsync(user, recognition, allowsTraining: true);
            var admin = await SignInAsAdministratorAsync();

            var review = await admin.GetStringAsync("/api/admin/feedback");

            // The one feedback any test here offers for training.
            Assert.Contains("\"totalCount\":1", review, StringComparison.Ordinal);
            Assert.DoesNotContain("Sofia Zoo", review, StringComparison.Ordinal);
        }

        private static string NoteOf(int recognitionId) => $"/api/recognitions/{recognitionId}/note";

        private static Task<HttpResponseMessage> SetNoteAsync(HttpClient user, Recognition recognition, string? note) =>
            user.PutAsJsonAsync(NoteOf(recognition.Id), new NoteRequest { Note = note });

        private static async Task<string?> ReadNoteAsync(HttpClient user, Recognition recognition) =>
            (await user.GetFromJsonAsync<RecognitionDetails>($"/api/recognitions/{recognition.Id}"))!.Note;

        private static async Task GiveFeedbackAsync(HttpClient user, Recognition recognition, bool allowsTraining)
        {
            var feedback = new FeedbackRequest { Verdict = FeedbackVerdict.Correct, AllowsTraining = allowsTraining };

            (await user.PutAsJsonAsync($"/api/recognitions/{recognition.Id}/feedback", feedback)).EnsureSuccessStatusCode();
        }

        private async Task<(HttpClient User, Recognition Recognition)> SignInWithRecognitionAsync(string? fileName = null)
        {
            var account = await RegisterAsync();

            return (await SignInAsync(account.Email), await AddRecognitionAsync(account.Id, fileName: fileName));
        }

        private async Task<HttpClient> SignInAsAdministratorAsync()
        {
            var administrator = await RegisterAsync();
            await MakeAdministratorAsync(administrator.Id);

            return await SignInAsync(administrator.Email);
        }

        private static async Task AssertAnsweredAsync(HttpResponseMessage response, HttpStatusCode status, string message)
        {
            Assert.Equal(status, response.StatusCode);
            Assert.Equal(message, (await response.Content.ReadFromJsonAsync<MessageResponse>())!.Message);
        }
    }
}
