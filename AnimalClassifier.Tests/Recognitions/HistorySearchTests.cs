namespace AnimalClassifier.Tests.Recognitions
{
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Recognitions.Feedback.Models;
    using AnimalClassifier.Core.Recognitions.Search;
    using AnimalClassifier.Core.Recognitions.Search.Models;
    using AnimalClassifier.Tests.Support;
    using System.Net;
    using System.Net.Http.Json;

    public class HistorySearchTests : ApiTest
    {
        private const string SearchPath = "/api/history/search";

        public HistorySearchTests(ApiFactory factory)
            : base(factory)
        {
        }

        [Fact]
        public async Task Search_AnimalNeverRecognised_ReturnsNotFound()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);

            var response = await user.GetAsync($"{SearchPath}?term=animal{Guid.NewGuid():N}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task Search_AnimalOnlyAnotherUserRecognised_ReturnsNotFound()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);
            var animalName = $"animal{Guid.NewGuid():N}";
            await AddRecognitionAsync((await RegisterAsync()).Id, animalName);

            var response = await user.GetAsync($"{SearchPath}?term={animalName}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        // Another user's images of the same animal are neither counted nor
        // linked to.
        [Fact]
        public async Task Search_LeavesOutOtherUsersImages()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            var animalName = $"animal{Guid.NewGuid():N}";
            await AddRecognitionAsync(account.Id, animalName);

            var otherUserId = (await RegisterAsync()).Id;
            await AddRecognitionAsync(otherUserId, animalName);
            await AddRecognitionAsync(otherUserId, animalName);

            var results = await user.GetFromJsonAsync<List<AnimalSearchResult>>($"{SearchPath}?term={animalName}");

            var result = Assert.Single(results!);
            Assert.Equal(1, result.Count);
            Assert.Single(result.Images);
        }

        [Fact]
        public async Task Search_IgnoresCase()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            var animalName = $"animal{Guid.NewGuid():N}";
            await AddRecognitionAsync(account.Id, animalName);

            var results = await user.GetFromJsonAsync<List<AnimalSearchResult>>($"{SearchPath}?term={animalName.ToUpperInvariant()}");

            var result = Assert.Single(results!);
            Assert.Equal(animalName, result.AnimalName);
        }

        [Fact]
        public async Task Search_WithoutATerm_ReturnsBadRequest()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);

            var response = await user.GetAsync($"{SearchPath}?term=%20");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(SearchMessages.EnterSearchTerm, (await response.Content.ReadFromJsonAsync<MessageResponse>())!.Message);
        }

        // The page shows images, and a video has none to show.
        [Fact]
        public async Task Search_LeavesOutVideos()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            var animalName = $"animal{Guid.NewGuid():N}";
            await AddRecognitionAsync(account.Id, animalName, fileName: "clip.mp4");

            var response = await user.GetAsync($"{SearchPath}?term={animalName}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        // Its owner put it away, so it leaves the search with the history.
        [Fact]
        public async Task Search_LeavesOutClearedRecognitions()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            var animalName = $"animal{Guid.NewGuid():N}";
            await AddRecognitionAsync(account.Id, animalName, isCleared: true);

            var response = await user.GetAsync($"{SearchPath}?term={animalName}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task Search_LeavesOutMatchesRecognisedFarLessOften()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            var term = $"animal{Guid.NewGuid():N}";
            for (var i = 0; i < 3; i++)
            {
                await AddRecognitionAsync(account.Id, $"{term}-often");
            }
            await AddRecognitionAsync(account.Id, $"{term}-rarely");

            var results = await user.GetFromJsonAsync<List<AnimalSearchResult>>($"{SearchPath}?term={term}");

            var result = Assert.Single(results!);
            Assert.Equal($"{term}-often", result.AnimalName);
            Assert.Equal(3, result.Images.Count);
        }

        // A cat is asked for, however many more caterpillars there are.
        [Fact]
        public async Task Search_ShowsTheAnimalNamedInFull_First_HoweverRare()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            await AddRecognitionAsync(account.Id, "cat");
            for (var i = 0; i < 3; i++)
            {
                await AddRecognitionAsync(account.Id, "caterpillar");
            }

            var results = await user.GetFromJsonAsync<List<AnimalSearchResult>>($"{SearchPath}?term=%20Cat");

            Assert.Equal([("cat", 1), ("caterpillar", 3)], results!.Select(result => (result.AnimalName, result.Images.Count)).ToArray());
        }

        // Every image is counted, but only so many are linked to, and a video
        // is neither.
        [Fact]
        public async Task Search_LinksOnlyTheMostRecentImages_ButCountsThemAll()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            var animalName = $"animal{Guid.NewGuid():N}";
            for (var i = 0; i <= AnimalSearchService.MaxImagesPerAnimal; i++)
            {
                await AddRecognitionAsync(account.Id, animalName);
            }
            await AddRecognitionAsync(account.Id, animalName, fileName: "clip.mp4");

            var results = await user.GetFromJsonAsync<List<AnimalSearchResult>>($"{SearchPath}?term={animalName}");

            var result = Assert.Single(results!);
            Assert.Equal(AnimalSearchService.MaxImagesPerAnimal + 1, result.Count);
            Assert.Equal(AnimalSearchService.MaxImagesPerAnimal, result.Images.Count);
        }

        // As every answer shows one, so that the page can open it, along with
        // what the user said of it.
        [Fact]
        public async Task Search_AnswersEachImageAsItsRecognition_WithItsFeedback()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            var animalName = $"animal{Guid.NewGuid():N}";
            var recognition = await AddRecognitionAsync(account.Id, animalName, predictionScore: 0.8f);
            var feedback = new FeedbackRequest { Verdict = FeedbackVerdict.Correct };
            (await user.PutAsJsonAsync($"/api/recognitions/{recognition.Id}/feedback", feedback)).EnsureSuccessStatusCode();

            var results = await user.GetFromJsonAsync<List<AnimalSearchResult>>($"{SearchPath}?term={animalName}");

            var image = Assert.Single(Assert.Single(results!).Images);
            Assert.Equal(recognition.Id, image.Id);
            Assert.Equal(animalName, image.RecognizedAnimal);
            Assert.Equal(0.8f, image.PredictionScore);
            Assert.False(image.IsVideo);
            Assert.Equal(FeedbackVerdict.Correct, image.Feedback?.Verdict);
        }
    }
}
