namespace AnimalClassifier.Tests.Recognitions
{
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Recognitions;
    using AnimalClassifier.Core.Recognitions.Classification;
    using AnimalClassifier.Core.Recognitions.Feedback.Models;
    using AnimalClassifier.Core.Recognitions.History;
    using AnimalClassifier.Core.Recognitions.Media;
    using AnimalClassifier.Core.Recognitions.Notes.Models;
    using AnimalClassifier.Core.Recognitions.Places.Models;
    using AnimalClassifier.Core.Recognitions.Uploads;
    using AnimalClassifier.Core.Recognitions.Uploads.Models;
    using AnimalClassifier.Infrastructure.Imaging;
    using AnimalClassifier.Infrastructure.Storage;
    using AnimalClassifier.RateLimiting;
    using AnimalClassifier.Tests.Support;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Http.Metadata;
    using Microsoft.AspNetCore.Routing;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Options;
    using OpenCvSharp;
    using System.Globalization;
    using System.Net;
    using System.Net.Http.Headers;
    using System.Net.Http.Json;

    /// <summary>
    /// Uploads are recognised by the stand-ins <see cref="ApiFactory"/> puts
    /// in place of the model, which see whatever a test tells them to. Tests
    /// in one class run one at a time, so a test can set them without
    /// another seeing it.
    /// </summary>
    public class RecognitionsControllerTests : ApiTest
    {
        private const string ImagePath = "/api/recognitions/images";
        private const string VideoPath = "/api/recognitions/videos";
        private const string HistoryPath = "/api/history";
        private const string StatisticsTotalPath = "/api/statistics/total";
        private const string JpegContentType = "image/jpeg";
        private const string Mp4ContentType = "video/mp4";

        // Real images, since each is decoded and encoded afresh before the
        // model reads it.
        private static readonly byte[] Jpeg = Image(".jpg", width: 64, height: 32);
        private static readonly byte[] Png = Image(".png", width: 64, height: 32);

        // What a camera writes beside the pixels: that the photo is to be
        // turned a quarter clockwise to be seen as it was taken, and anything
        // else, such as where it was taken.
        private static readonly byte[] Metadata =
        [
            .. "Exif\0\0"u8,
            .. "II"u8, 0x2A, 0x00, 0x08, 0x00, 0x00, 0x00,
            0x01, 0x00, 0x12, 0x01, 0x03, 0x00, 0x01, 0x00, 0x00, 0x00, 0x06, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00,
            .. "GPS 42.6977 N, 23.3219 E"u8
        ];

        public RecognitionsControllerTests(ApiFactory factory)
            : base(factory)
        {
            Factory.Classifier.Fails = false;
            Factory.FrameSampler.Unreadable = false;
            Factory.FrameSampler.Frames = 5;
        }

        [Fact]
        public async Task UploadImage_WithoutToken_ReturnsUnauthorized()
        {
            var response = await Factory.CreateClient().PostAsync(ImagePath, ImageForm(Jpeg));

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        // A file of each format an image can be uploaded in, by its name and
        // the content type a browser gives it.
        public static TheoryData<string, string> UploadableImages => new()
        {
            { "cat.jpg", JpegContentType },
            { "cat.jpeg", JpegContentType },
            { "cat.png", "image/png" },
            { "cat.webp", "image/webp" },
            { "cat.gif", "image/gif" }
        };

        [Theory]
        [MemberData(nameof(UploadableImages))]
        public async Task UploadImage_IsRecognisedAndPointsToItself(string fileName, string contentType)
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);

            var response = await user.PostAsync(ImagePath, ImageForm(ImageNamed(fileName), fileName, contentType));

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var result = (await response.Content.ReadFromJsonAsync<RecognitionDetails>())!;
            Assert.Equal(Factory.Classifier.Animal, result.RecognizedAnimal);
            Assert.False(result.IsVideo);
            Assert.StartsWith($"/{MediaLinkService.Route}/", result.MediaPath);
            Assert.DoesNotContain(account.Id, result.MediaPath);

            var readBack = await user.GetFromJsonAsync<RecognitionDetails>(response.Headers.Location);
            Assert.Equal(result.Id, readBack!.Id);
        }

        // Whatever it came as, so that what is classified, shown and exported
        // for training is always the one format.
        [Theory]
        [MemberData(nameof(UploadableImages))]
        public async Task UploadImage_IsStoredAsAJpeg(string fileName, string contentType)
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);

            (await user.PostAsync(ImagePath, ImageForm(ImageNamed(fileName), fileName, contentType))).EnsureSuccessStatusCode();

            var stored = Assert.Single(UploadedFiles(account.Id));
            Assert.Equal(MediaFile.StoredImageExtension, Path.GetExtension(stored));

            var content = await File.ReadAllBytesAsync(stored);
            Assert.Equal<byte>([0xFF, 0xD8, 0xFF], content[..3]);
        }

        [Fact]
        public async Task UploadImage_IsAddedToTheHistory()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);

            var result = await ReadAsync<RecognitionDetails>(await user.PostAsync(ImagePath, ImageForm(Jpeg)));

            var item = Assert.Single((await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>(HistoryPath))!.Items);
            Assert.Equal(result.Id, item.Id);
            Assert.False(item.IsVideo);
        }

        // The name and the content type are whatever the caller says, so the
        // content is what shows it is not an image.
        [Fact]
        public async Task UploadImage_ThatIsNoImage_IsRefused()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);

            var response = await user.PostAsync(ImagePath, ImageForm("<html></html>"u8.ToArray()));

            await AssertRefusedAsync(response, UploadMessages.UnsupportedImage);
        }

        [Fact]
        public async Task UploadImage_WithAVideosExtension_IsRefused()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);

            var response = await user.PostAsync(ImagePath, ImageForm(Jpeg, "cat.mp4"));

            await AssertRefusedAsync(response, UploadMessages.UnsupportedImage);
        }

        [Fact]
        public async Task UploadImage_ThatCannotBeDecoded_IsRefused()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);

            var response = await user.PostAsync(ImagePath, ImageForm([0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46]));

            await AssertRefusedAsync(response, UploadMessages.UnreadableImage);
        }

        // A WebP keeps its size in a header of its own when it is lossy, when
        // it is lossless, and when it is extended, as one with transparency is.
        public static TheoryData<byte[]> WebPImages => new()
        {
            Image(".webp", width: 64, height: 32, new ImageEncodingParam(ImwriteFlags.WebPQuality, 80)),
            Image(".webp", width: 64, height: 32),
            TransparentImage(".webp", new Scalar(40, 120, 200, 128), new ImageEncodingParam(ImwriteFlags.WebPQuality, 80))
        };

        [Theory]
        [MemberData(nameof(WebPImages))]
        public async Task UploadImage_AsAnyKindOfWebP_IsStoredWhole(byte[] content)
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);

            (await user.PostAsync(ImagePath, ImageForm(content, "cat.webp", "image/webp"))).EnsureSuccessStatusCode();

            using var stored = Cv2.ImRead(Assert.Single(UploadedFiles(account.Id)));
            Assert.Equal(new Size(64, 32), stored.Size());
        }

        // A single pixel, red and then blue.
        [Fact]
        public async Task UploadImage_AsAnAnimatedGif_IsStoredAsItsFirstFrame()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            byte[] animation =
            [
                .. "GIF89a"u8, 0x01, 0x00, 0x01, 0x00, 0x80, 0x00, 0x00,
                0xFF, 0x00, 0x00, 0x00, 0x00, 0xFF,
                .. GifFrame(paletteIndex: 0),
                .. GifFrame(paletteIndex: 1),
                0x3B
            ];

            (await user.PostAsync(ImagePath, ImageForm(animation, "cat.gif", "image/gif"))).EnsureSuccessStatusCode();

            using var stored = Cv2.ImRead(Assert.Single(UploadedFiles(account.Id)));
            var pixel = stored.At<Vec3b>(0, 0);
            Assert.True(pixel.Item2 > 200 && pixel.Item0 < 50, $"The pixel is {pixel}, rather than red.");
        }

        // Each format that can be see-through, as one whose pixels are black
        // underneath and not there at all.
        public static TheoryData<string, string> SeeThroughImages => new()
        {
            { "cat.png", "image/png" },
            { "cat.webp", "image/webp" },
            { "cat.gif", "image/gif" }
        };

        [Theory]
        [MemberData(nameof(SeeThroughImages))]
        public async Task UploadImage_ThatIsSeeThrough_IsStoredOverWhite(string fileName, string contentType)
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            var image = TransparentImage(Path.GetExtension(fileName), new Scalar(0, 0, 0, 0));

            (await user.PostAsync(ImagePath, ImageForm(image, fileName, contentType))).EnsureSuccessStatusCode();

            using var stored = Cv2.ImRead(Assert.Single(UploadedFiles(account.Id)));
            var pixel = stored.At<Vec3b>(16, 32);
            Assert.True(pixel.Item0 > 245 && pixel.Item1 > 245 && pixel.Item2 > 245, $"The pixel is {pixel}, rather than white.");
        }

        // Black, half see-through, which shows as the grey between it and white.
        [Fact]
        public async Task UploadImage_ThatIsPartlySeeThrough_IsBlendedWithWhite()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            var image = TransparentImage(".png", new Scalar(0, 0, 0, 128));

            (await user.PostAsync(ImagePath, ImageForm(image, "cat.png", "image/png"))).EnsureSuccessStatusCode();

            using var stored = Cv2.ImRead(Assert.Single(UploadedFiles(account.Id)));
            var pixel = stored.At<Vec3b>(16, 32);
            Assert.True(pixel.Item0 is > 117 and < 137, $"The pixel is {pixel}, rather than grey.");
        }

        // A PNG can keep 16 bits a channel, which is more than a JPEG holds.
        [Fact]
        public async Task UploadImage_ThatIsSeeThroughInSixteenBits_IsStoredOverWhite()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            using var deep = new Mat(32, 64, MatType.CV_16UC4, new Scalar(0, 0, 0, 0));

            (await user.PostAsync(ImagePath, ImageForm(deep.ToBytes(".png"), "cat.png", "image/png"))).EnsureSuccessStatusCode();

            using var stored = Cv2.ImRead(Assert.Single(UploadedFiles(account.Id)));
            var pixel = stored.At<Vec3b>(16, 32);
            Assert.True(pixel.Item0 > 245, $"The pixel is {pixel}, rather than white.");
        }

        // Headers claiming 7,072 pixels by 7,071, a row more than the limit
        // allows, so that each is shown to be read to the pixel. The JPEG gives
        // the height first, and the lossless and extended WebP each size less
        // one.
        public static TheoryData<string, byte[]> ImagesWithTooManyPixels => new()
        {
            { "cat.png", [.. Png[..16], 0x00, 0x00, 0x1B, 0xA0, 0x00, 0x00, 0x1B, 0x9F, .. Png[24..]] },
            { "cat.jpg", [0xFF, 0xD8, 0xFF, 0xC0, 0x00, 0x11, 0x08, 0x1B, 0x9F, 0x1B, 0xA0, 0x03] },
            { "cat.webp", WebP("VP8 "u8, [0x00, 0x00, 0x00, 0x9D, 0x01, 0x2A, 0xA0, 0x1B, 0x9F, 0x1B]) },
            { "cat.webp", WebP("VP8L"u8, [0x2F, 0x9F, 0x9B, 0xE7, 0x06]) },
            { "cat.webp", WebP("VP8X"u8, [0x00, 0x00, 0x00, 0x00, 0x9F, 0x1B, 0x00, 0x9E, 0x1B, 0x00]) },
            { "cat.gif", [.. "GIF89a"u8, 0xA0, 0x1B, 0x9F, 0x1B, 0x00, 0x00, 0x00] },

            // A GIF whose palette spells out a PNG's header, of a single
            // pixel, where a PNG keeps it.
            { "cat.gif", [.. "GIF89a"u8, 0xA0, 0x1B, 0x9F, 0x1B, 0x80, 0x00, .. "IHDR"u8, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01] }
        };

        // Decoding takes the memory of every pixel the header claims, which a
        // file of a few bytes can put at billions.
        [Theory]
        [MemberData(nameof(ImagesWithTooManyPixels))]
        public async Task UploadImage_WithTooManyPixels_IsRefused(string fileName, byte[] content)
        {
            var user = await SignInAsync((await RegisterAsync()).Email);

            var response = await user.PostAsync(ImagePath, ImageForm(content, fileName));

            await AssertRefusedAsync(response, string.Format(CultureInfo.InvariantCulture, UploadMessages.ImageTooLarge, ImageSanitizer.MaxMegapixels));
        }

        [Fact]
        public async Task UploadImage_IsStoredWithoutItsMetadata()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);

            (await user.PostAsync(ImagePath, ImageForm(WithMetadata(Jpeg)))).EnsureSuccessStatusCode();

            var stored = await File.ReadAllBytesAsync(Assert.Single(UploadedFiles(account.Id)));
            Assert.Equal(-1, stored.AsSpan().IndexOf("GPS"u8));
            Assert.Equal(-1, stored.AsSpan().IndexOf("Exif"u8));
        }

        // The turn the camera recorded goes with the metadata, so it is made
        // to the pixels instead.
        [Fact]
        public async Task UploadImage_IsStoredTheWayUpItWasTaken()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);

            (await user.PostAsync(ImagePath, ImageForm(WithMetadata(Jpeg)))).EnsureSuccessStatusCode();

            using var stored = Cv2.ImRead(Assert.Single(UploadedFiles(account.Id)));
            Assert.Equal(new Size(32, 64), stored.Size());
        }

        [Fact]
        public async Task UploadImage_TooLarge_IsRefused()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);
            var tooLarge = new byte[UploadValidator.MaxFileSize + 1];
            Jpeg.CopyTo(tooLarge, 0);

            var response = await user.PostAsync(ImagePath, ImageForm(tooLarge));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        // Cut off by the server once it passes the limit, rather than read
        // whole to be refused, which the test server does not do itself.
        [Theory]
        [InlineData(ImagePath)]
        [InlineData(VideoPath)]
        public void Upload_IsReadNoFurtherThanAnUploadCanBe(string path)
        {
            var endpoint = Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
                .OfType<RouteEndpoint>()
                .Single(endpoint => string.Equals($"/{endpoint.RoutePattern.RawText}", path, StringComparison.OrdinalIgnoreCase));

            Assert.Equal(UploadValidator.MaxRequestSize, endpoint.Metadata.GetMetadata<IRequestSizeLimitMetadata>()?.MaxRequestBodySize);
        }

        [Fact]
        public async Task Upload_BeyondTheLimit_IsRefused()
        {
            using var limited = Factory.WithWebHostBuilder(builder =>
                builder.UseSetting(ApiFactory.Key<RateLimitSettings>(nameof(RateLimitSettings.UploadPermitLimit)), "1"));
            var user = await SignInAsync(limited, (await RegisterAsync()).Email);

            var allowed = await user.PostAsync(ImagePath, ImageForm(Jpeg));
            var refused = await user.PostAsync(VideoPath, VideoForm());

            Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);
            Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        }

        // Nothing is stored for an image the model fails on, and the caller is
        // not told what failed inside the app.
        [Fact]
        public async Task UploadImage_TheModelFailsOn_LeavesNothingBehind()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            Factory.Classifier.Fails = true;

            var response = await user.PostAsync(ImagePath, ImageForm(Jpeg));

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Empty(UploadedFiles(account.Id));
            Assert.Empty((await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>(HistoryPath))!.Items);
        }

        [Fact]
        public async Task UploadVideo_IsRecognisedAndPointsToItself()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);

            var response = await user.PostAsync(VideoPath, VideoForm());

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var result = (await response.Content.ReadFromJsonAsync<VideoRecognitionDetails>())!;
            Assert.True(result.IsVideo);
            Assert.Equal(Factory.Classifier.Animal, result.RecognizedAnimal);
            Assert.StartsWith($"/{MediaLinkService.Route}/", result.MediaPath);

            var readBack = await user.GetFromJsonAsync<RecognitionDetails>(response.Headers.Location);
            Assert.Equal(result.Id, readBack!.Id);
            Assert.True(readBack.IsVideo);
        }

        [Fact]
        public async Task UploadVideo_IsSummedUpFromItsFrames()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);
            Factory.FrameSampler.Frames = 4;

            var result = await ReadAsync<VideoRecognitionDetails>(await user.PostAsync(VideoPath, VideoForm()));

            Assert.Equal(4, result.FramesProcessed);
            var animal = Assert.Single(result.TopAnimals);
            Assert.Equal(Factory.Classifier.Animal, animal.AnimalName);
            Assert.Equal(Factory.Classifier.Score, animal.AverageScore, 0.0001f);

            var item = Assert.Single((await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>(HistoryPath))!.Items);
            Assert.Equal(result.Id, item.Id);
            Assert.True(item.IsVideo);
            Assert.Equal(4, item.FramesProcessed);
        }

        // The video is stored before its frames can be read, so one that
        // turns out unreadable has to be removed again.
        [Fact]
        public async Task UploadVideo_ThatCannotBeRead_IsRefusedAndRemoved()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            Factory.FrameSampler.Unreadable = true;

            var response = await user.PostAsync(VideoPath, VideoForm());

            await AssertRefusedAsync(response, ClassificationMessages.UnreadableVideo);
            Assert.Empty(UploadedFiles(account.Id));
        }

        // A decoder that knows a great many formats reads it, and some of them,
        // such as a playlist, can point it at other files.
        [Fact]
        public async Task UploadVideo_ThatIsNoVideo_IsRefused()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);

            var response = await user.PostAsync(VideoPath, VideoForm("#EXTM3U\n#EXTINF:1,\nfile:///etc/hosts\n"u8.ToArray()));

            await AssertRefusedAsync(response, UploadMessages.UnsupportedVideo);
            Assert.Empty(UploadedFiles(account.Id));
        }

        [Fact]
        public async Task UploadVideo_AsAnAvi_IsSummedUpFromItsFrames()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);

            var response = await user.PostAsync(VideoPath, AviForm("AVI "u8));

            Assert.Equal(Factory.FrameSampler.Frames, (await ReadAsync<VideoRecognitionDetails>(response)).FramesProcessed);
        }

        // A RIFF file can hold sound as well as video, which only the type
        // after its length tells apart.
        [Fact]
        public async Task UploadVideo_ThatIsAnotherKindOfRiffFile_IsRefused()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);

            var response = await user.PostAsync(VideoPath, AviForm("WAVE"u8));

            await AssertRefusedAsync(response, UploadMessages.UnsupportedVideo);
        }

        [Fact]
        public async Task UploadVideo_WithoutAClearAnimal_IsRecordedAsUnknown()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);
            Factory.FrameSampler.Frames = VideoSummary.MinFrames - 1;

            var result = await ReadAsync<VideoRecognitionDetails>(await user.PostAsync(VideoPath, VideoForm()));

            Assert.Empty(result.TopAnimals);
            var item = Assert.Single((await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>(HistoryPath))!.Items);
            Assert.Equal(UploadService.UnrecognisedAnimal, item.RecognizedAnimal);
        }

        // Told apart from one that does not exist by nothing, so that ids
        // cannot be tested for by asking.
        [Fact]
        public async Task GetRecognition_AnotherUsers_ReturnsNotFound()
        {
            var other = await RegisterAsync();
            var recognition = await AddRecognitionAsync(other.Id);
            var user = await SignInAsync((await RegisterAsync()).Email);

            var response = await user.GetAsync(RecognitionPath(recognition.Id));

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetRecognition_ByWhatIsNotAnId_ReturnsNotFound()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);

            var response = await user.GetAsync("/api/recognitions/latest");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetHistory_ListsOnlyTheUsersOwn_MostRecentFirst()
        {
            var account = await RegisterAsync();
            var older = await AddRecognitionAsync(account.Id, dateRecognized: DateTime.UtcNow.AddDays(-1));
            var newer = await AddRecognitionAsync(account.Id, fileName: "clip.mp4");
            await AddRecognitionAsync((await RegisterAsync()).Id);
            var user = await SignInAsync(account.Email);

            var history = (await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>(HistoryPath))!.Items;

            Assert.Equal([newer.Id, older.Id], history.Select(item => item.Id));
            Assert.True(history[0].IsVideo);
        }

        [Fact]
        public async Task GetHistory_IsPaged_MostRecentFirst()
        {
            var account = await RegisterAsync();
            var oldest = await AddRecognitionAsync(account.Id, dateRecognized: DateTime.UtcNow.AddDays(-1));
            for (var i = 0; i < RecognitionHistoryService.PageSize; i++)
            {
                await AddRecognitionAsync(account.Id);
            }
            var user = await SignInAsync(account.Email);

            var first = (await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>(HistoryPath))!;
            var second = (await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>($"{HistoryPath}?page=2"))!;

            Assert.Equal(RecognitionHistoryService.PageSize + 1, first.TotalCount);
            Assert.Equal(RecognitionHistoryService.PageSize, first.Items.Count);
            Assert.DoesNotContain(first.Items, item => item.Id == oldest.Id);
            Assert.Equal(oldest.Id, Assert.Single(second.Items).Id);
        }

        [Fact]
        public async Task GetHistory_OnAPageBeforeTheFirst_IsABadRequest()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);

            var response = await user.GetAsync($"{HistoryPath}?page=0");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        // So far past the last that the entries before it number more than an
        // int holds.
        [Fact]
        public async Task GetHistory_OnTheLastPagePossible_IsEmpty()
        {
            var account = await RegisterAsync();
            await AddRecognitionAsync(account.Id);
            var user = await SignInAsync(account.Email);

            var result = await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>($"{HistoryPath}?page={int.MaxValue}");

            Assert.Empty(result!.Items);
            Assert.Equal(1, result.TotalCount);
        }

        [Fact]
        public async Task ClearHistory_HidesEveryRecognition()
        {
            var account = await RegisterAsync();
            await AddRecognitionAsync(account.Id);
            await AddRecognitionAsync(account.Id);
            var user = await SignInAsync(account.Email);

            var response = await user.DeleteAsync(HistoryPath);

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Empty((await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>(HistoryPath))!.Items);
        }

        // Only the user ever read them, and nothing counts them, so keeping
        // them would be keeping what the user thinks is gone.
        [Fact]
        public async Task ClearHistory_ForgetsThePlacesAndNotes_OfThatUserAlone()
        {
            var (user, recognition) = await SignInWithPlaceAndNoteAsync();
            var (otherUser, otherRecognition) = await SignInWithPlaceAndNoteAsync();

            (await user.DeleteAsync(HistoryPath)).EnsureSuccessStatusCode();

            var cleared = await user.GetFromJsonAsync<RecognitionDetails>(RecognitionPath(recognition.Id));
            Assert.Null(cleared!.Place);
            Assert.Null(cleared.Note);

            var kept = await otherUser.GetFromJsonAsync<RecognitionDetails>(RecognitionPath(otherRecognition.Id));
            Assert.NotNull(kept!.Place);
            Assert.NotNull(kept.Note);
        }

        [Fact]
        public async Task DeleteRecognition_WithoutToken_ReturnsUnauthorized()
        {
            var recognition = await AddRecognitionAsync((await RegisterAsync()).Id);

            var response = await Factory.CreateClient().DeleteAsync(RecognitionPath(recognition.Id));

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        // Unlike clearing, which the statistics still count.
        [Fact]
        public async Task DeleteRecognition_LeavesTheHistoryAndTheStatistics()
        {
            var account = await RegisterAsync();
            var deleted = await AddRecognitionAsync(account.Id);
            var kept = await AddRecognitionAsync(account.Id);
            var user = await SignInAsync(account.Email);

            var response = await user.DeleteAsync(RecognitionPath(deleted.Id));

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            var history = (await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>(HistoryPath))!.Items;
            Assert.Equal(kept.Id, Assert.Single(history).Id);
            Assert.Equal(1, await user.GetFromJsonAsync<int>(StatisticsTotalPath));
        }

        [Fact]
        public async Task DeleteRecognition_ThatWasCleared_IsDeletedToo()
        {
            var account = await RegisterAsync();
            var recognition = await AddRecognitionAsync(account.Id, isCleared: true);
            var user = await SignInAsync(account.Email);

            var response = await user.DeleteAsync(RecognitionPath(recognition.Id));

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Equal(0, await user.GetFromJsonAsync<int>(StatisticsTotalPath));
        }

        [Fact]
        public async Task DeleteRecognition_RemovesItsFile()
        {
            var account = await RegisterAsync();
            var user = await SignInAsync(account.Email);
            var upload = await ReadAsync<RecognitionDetails>(await user.PostAsync(ImagePath, ImageForm(Jpeg)));

            (await user.DeleteAsync(RecognitionPath(upload.Id))).EnsureSuccessStatusCode();

            Assert.Empty(UploadedFiles(account.Id));
        }

        [Fact]
        public async Task DeleteRecognition_RemovesTheFeedbackOnIt()
        {
            var account = await RegisterAsync();
            var recognition = await AddRecognitionAsync(account.Id);
            var user = await SignInAsync(account.Email);
            var feedback = new FeedbackRequest { Verdict = FeedbackVerdict.Correct, AllowsTraining = true };
            (await user.PutAsJsonAsync($"{RecognitionPath(recognition.Id)}/feedback", feedback)).EnsureSuccessStatusCode();

            (await user.DeleteAsync(RecognitionPath(recognition.Id))).EnsureSuccessStatusCode();

            Assert.Empty((await user.GetFromJsonAsync<PagedResult<RecognitionDetails>>("/api/feedback"))!.Items);
        }

        // Told apart from one that does not exist by nothing, as reading one is.
        [Fact]
        public async Task DeleteRecognition_AnotherUsers_ReturnsNotFoundAndKeepsIt()
        {
            var other = await RegisterAsync();
            var recognition = await AddRecognitionAsync(other.Id);
            var user = await SignInAsync((await RegisterAsync()).Email);

            var response = await user.DeleteAsync(RecognitionPath(recognition.Id));

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal(RecognitionMessages.RecognitionNotFound, (await response.Content.ReadFromJsonAsync<MessageResponse>())!.Message);
            var owner = await SignInAsync(other.Email);
            Assert.Equal(1, await owner.GetFromJsonAsync<int>(StatisticsTotalPath));
        }

        private async Task<(HttpClient User, Recognition Recognition)> SignInWithPlaceAndNoteAsync()
        {
            var account = await RegisterAsync();
            var recognition = await AddRecognitionAsync(account.Id);
            var user = await SignInAsync(account.Email);

            (await user.PutAsJsonAsync($"{RecognitionPath(recognition.Id)}/place", new PlaceRequest { Latitude = 42.6977, Longitude = 23.3219 })).EnsureSuccessStatusCode();
            (await user.PutAsJsonAsync($"{RecognitionPath(recognition.Id)}/note", new NoteRequest { Note = "Behind the shed." })).EnsureSuccessStatusCode();

            return (user, recognition);
        }

        private static string RecognitionPath(int id) => $"/api/recognitions/{id}";

        private static MultipartFormDataContent ImageForm(byte[] content, string fileName = "cat.jpg", string contentType = JpegContentType) =>
            Form("file", content, fileName, contentType);

        // What an MP4 file starts with, which is all that is checked of one
        // before its frames are read, which the stand-in does.
        private static MultipartFormDataContent VideoForm() =>
            VideoForm([0x00, 0x00, 0x00, 0x18, .. "ftypmp42"u8]);

        private static MultipartFormDataContent VideoForm(byte[] content) =>
            Form("file", content, "clip.mp4", Mp4ContentType);

        // A RIFF file of the type given, as an AVI file is one of type AVI.
        private static MultipartFormDataContent AviForm(ReadOnlySpan<byte> riffType) =>
            Form("file", [.. "RIFF"u8, 0x04, 0x00, 0x00, 0x00, .. riffType], "clip.avi", "video/x-msvideo");

        private static MultipartFormDataContent Form(string field, byte[] content, string fileName, string contentType)
        {
            var file = new ByteArrayContent(content);
            file.Headers.ContentType = new MediaTypeHeaderValue(contentType);

            return new MultipartFormDataContent { { file, field, fileName } };
        }

        private static byte[] Image(string extension, int width, int height, params ImageEncodingParam[] parameters)
        {
            using var image = new Mat(height, width, MatType.CV_8UC3, new Scalar(40, 120, 200));

            return image.ToBytes(extension, parameters);
        }

        // Of the colour given, whose last part is how opaque it is.
        private static byte[] TransparentImage(string extension, Scalar colour, params ImageEncodingParam[] parameters)
        {
            using var image = new Mat(32, 64, MatType.CV_8UC4, colour);

            return image.ToBytes(extension, parameters);
        }

        // In the format its name says it is in.
        private static byte[] ImageNamed(string fileName) =>
            Image(Path.GetExtension(fileName), width: 64, height: 32);

        // A frame of a single pixel in the colour given, which the LZW codes
        // for clearing the table, the index and the end name, three bits each.
        private static byte[] GifFrame(byte paletteIndex) =>
        [
            0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00,
            0x02, 0x02, (byte)(0x44 | (paletteIndex << 3)), 0x01, 0x00
        ];

        // A WebP file whose first chunk is the one given, as only that one is
        // read before the image is decoded.
        private static byte[] WebP(ReadOnlySpan<byte> chunkType, byte[] chunk) =>
            [.. "RIFF"u8, 0x00, 0x00, 0x00, 0x00, .. "WEBP"u8, .. chunkType, (byte)chunk.Length, 0x00, 0x00, 0x00, .. chunk];

        // As an APP1 segment, right after the marker every JPEG starts with.
        private static byte[] WithMetadata(byte[] jpeg)
        {
            var length = Metadata.Length + 2;

            return [.. jpeg[..2], 0xFF, 0xE1, (byte)(length >> 8), (byte)length, .. Metadata, .. jpeg[2..]];
        }

        private static async Task AssertRefusedAsync(HttpResponseMessage response, string message)
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(message, (await response.Content.ReadFromJsonAsync<MessageResponse>())!.Message);
        }

        private IEnumerable<string> UploadedFiles(string userId)
        {
            var uploadPath = Factory.Services.GetRequiredService<IOptions<UploadSettings>>().Value.UploadPath;
            var userDirectory = Path.Combine(uploadPath, userId);

            return Directory.Exists(userDirectory) ? Directory.GetFiles(userDirectory) : [];
        }
    }
}
