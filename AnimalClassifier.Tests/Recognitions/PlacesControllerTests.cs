namespace AnimalClassifier.Tests.Recognitions
{
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Recognitions;
    using AnimalClassifier.Core.Recognitions.Collection.Models;
    using AnimalClassifier.Core.Recognitions.Feedback.Models;
    using AnimalClassifier.Core.Recognitions.Places.Models;
    using AnimalClassifier.Core.Recognitions.Search.Models;
    using AnimalClassifier.Tests.Support;
    using System.Net;
    using System.Net.Http.Json;
    using static AnimalClassifier.Core.Recognitions.Places.PlaceMessages;
    using static AnimalClassifier.Core.Recognitions.RecognitionMessages;

    public class PlacesControllerTests : ApiTest
    {
        private const string HistoryPath = "/api/history";

        private static readonly PlaceRequest Sofia = new() { Latitude = 42.6977, Longitude = 23.3219 };
        private static readonly PlaceRequest Sydney = new() { Latitude = -33.8568, Longitude = 151.2153 };

        public PlacesControllerTests(ApiFactory factory)
            : base(factory)
        {
        }

        [Fact]
        public async Task SetPlace_WithoutSigningIn_IsRefused()
        {
            var response = await Factory.CreateClient().PutAsJsonAsync(PlaceOf(1), Sofia);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        // An image or a video, as an animal is found the same way in both.
        [Theory]
        [InlineData("fox.jpg")]
        [InlineData("fox.mp4")]
        public async Task SetPlace_IsShownWithTheRecognition(string fileName)
        {
            var (user, recognition) = await SignInWithRecognitionAsync($"{Guid.NewGuid():N}-{fileName}");

            var kept = await ReadAsync<PlaceDetails>(await SetPlaceAsync(user, recognition, Sofia));

            AssertIs(Sofia, kept);
            AssertIs(Sofia, await ReadPlaceAsync(user, recognition));
        }

        [Fact]
        public async Task ARecognition_HasNoPlace_UntilOneIsSet()
        {
            var (user, recognition) = await SignInWithRecognitionAsync();

            Assert.Null(await ReadPlaceAsync(user, recognition));
        }

        [Fact]
        public async Task SetPlace_Again_ReplacesTheOneBefore()
        {
            var (user, recognition) = await SignInWithRecognitionAsync();
            (await SetPlaceAsync(user, recognition, Sofia)).EnsureSuccessStatusCode();

            (await SetPlaceAsync(user, recognition, Sydney)).EnsureSuccessStatusCode();

            AssertIs(Sydney, await ReadPlaceAsync(user, recognition));
        }

        [Fact]
        public async Task SetPlace_LeavesTheUsersOtherRecognitionsAlone()
        {
            var (user, recognition) = await SignInWithRecognitionAsync();
            var other = await AddRecognitionAsync(recognition.UserId);

            (await SetPlaceAsync(user, recognition, Sofia)).EnsureSuccessStatusCode();

            Assert.Null(await ReadPlaceAsync(user, other));
        }

        [Theory]
        [InlineData(91, 0)]
        [InlineData(0, 181)]
        [InlineData(0, 0)]
        public async Task SetPlace_ThatIsNotOnTheMap_IsRefused_AndKeepsTheOneBefore(double latitude, double longitude)
        {
            var (user, recognition) = await SignInWithRecognitionAsync();
            (await SetPlaceAsync(user, recognition, Sofia)).EnsureSuccessStatusCode();

            var response = await SetPlaceAsync(user, recognition, new PlaceRequest { Latitude = latitude, Longitude = longitude });

            await AssertAnsweredAsync(response, HttpStatusCode.BadRequest, InvalidPlace);
            AssertIs(Sofia, await ReadPlaceAsync(user, recognition));
        }

        [Fact]
        public async Task SetPlace_WithHalfAPosition_IsABadRequest()
        {
            var (user, recognition) = await SignInWithRecognitionAsync();

            var response = await user.PutAsJsonAsync(PlaceOf(recognition.Id), new { Latitude = 42.6977 });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        // The answer is the one for a recognition that does not exist, so that
        // ids cannot be tested for by asking.
        [Fact]
        public async Task AnotherUsersRecognition_CannotBeGivenAPlace_OrLoseIts()
        {
            var (owner, recognition) = await SignInWithRecognitionAsync();
            (await SetPlaceAsync(owner, recognition, Sofia)).EnsureSuccessStatusCode();
            var stranger = await SignInAsync((await RegisterAsync()).Email);

            await AssertAnsweredAsync(await SetPlaceAsync(stranger, recognition, Sydney), HttpStatusCode.NotFound, RecognitionNotFound);
            await AssertAnsweredAsync(await stranger.DeleteAsync(PlaceOf(recognition.Id)), HttpStatusCode.NotFound, RecognitionNotFound);
            AssertIs(Sofia, await ReadPlaceAsync(owner, recognition));
        }

        [Fact]
        public async Task RemovePlace_ForgetsIt_AndIsAnsweredTheSameWhenThereIsNone()
        {
            var (user, recognition) = await SignInWithRecognitionAsync();
            (await SetPlaceAsync(user, recognition, Sofia)).EnsureSuccessStatusCode();

            var removed = await user.DeleteAsync(PlaceOf(recognition.Id));
            var removedAgain = await user.DeleteAsync(PlaceOf(recognition.Id));

            Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, removedAgain.StatusCode);
            Assert.Null(await ReadPlaceAsync(user, recognition));
        }

        // Each page opens a recognition from its own list, so each list has to
        // carry the place.
        [Fact]
        public async Task EveryListTheUserReads_ShowsThePlace()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            var recognition = await AddRecognitionAsync(account.Id, "Fox", predictionScore: 0.9f);
            (await SetPlaceAsync(user, recognition, Sofia)).EnsureSuccessStatusCode();
            (await user.PutAsJsonAsync($"/api/recognitions/{recognition.Id}/feedback", new FeedbackRequest { Verdict = FeedbackVerdict.Correct })).EnsureSuccessStatusCode();

            var history = await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>(HistoryPath);
            var feedback = await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>("/api/feedback");
            var search = await user.GetFromJsonAsync<List<AnimalSearchResult>>($"{HistoryPath}/search?term=fox");
            var collection = await user.GetFromJsonAsync<CollectionProgress>("/api/collection");

            AssertIs(Sofia, Assert.Single(history!.Items).Place);
            AssertIs(Sofia, Assert.Single(feedback!.Items).Place);
            AssertIs(Sofia, Assert.Single(Assert.Single(search!).Images).Place);
            AssertIs(Sofia, Assert.Single(collection!.Animals, animal => animal.BestImage is not null).BestImage!.Place);
        }

        // It can show where the user lives.
        [Fact]
        public async Task AnAdministrator_ReadingTheUsersHistory_IsNotToldThePlace()
        {
            var (user, recognition) = await SignInWithRecognitionAsync();
            (await SetPlaceAsync(user, recognition, Sofia)).EnsureSuccessStatusCode();
            var administrator = await RegisterAsync();
            await MakeAdministratorAsync(administrator.Id);
            var admin = await SignInAsync(administrator.Email);

            var history = await admin.GetFromJsonAsync<PagedResult<RecognitionDetails>>($"/api/admin/users/{recognition.UserId}/history");

            var item = Assert.Single(history!.Items);
            Assert.Equal(recognition.Id, item.Id);
            Assert.Null(item.Place);
        }

        private static string PlaceOf(int recognitionId) => $"/api/recognitions/{recognitionId}/place";

        private static Task<HttpResponseMessage> SetPlaceAsync(HttpClient user, Recognition recognition, PlaceRequest place) =>
            user.PutAsJsonAsync(PlaceOf(recognition.Id), place);

        private static async Task<PlaceDetails?> ReadPlaceAsync(HttpClient user, Recognition recognition) =>
            (await user.GetFromJsonAsync<RecognitionDetails>($"/api/recognitions/{recognition.Id}"))!.Place;

        private async Task<(HttpClient User, Recognition Recognition)> SignInWithRecognitionAsync(string? fileName = null)
        {
            var account = await RegisterAsync();

            return (await SignInAsync(account.Email), await AddRecognitionAsync(account.Id, fileName: fileName));
        }

        private static void AssertIs(PlaceRequest expected, PlaceDetails? place)
        {
            Assert.NotNull(place);
            Assert.Equal(expected.Latitude, place.Latitude);
            Assert.Equal(expected.Longitude, place.Longitude);
        }

        private static async Task AssertAnsweredAsync(HttpResponseMessage response, HttpStatusCode status, string message)
        {
            Assert.Equal(status, response.StatusCode);
            Assert.Equal(message, (await response.Content.ReadFromJsonAsync<MessageResponse>())!.Message);
        }
    }
}
