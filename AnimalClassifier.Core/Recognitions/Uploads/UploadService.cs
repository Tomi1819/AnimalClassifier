namespace AnimalClassifier.Core.Recognitions.Uploads
{
    using AnimalClassifier.Core.Common.Exceptions;
    using AnimalClassifier.Core.Common.Storage;
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Data.Repositories;
    using AnimalClassifier.Core.Recognitions.Classification.Models;
    using AnimalClassifier.Core.Recognitions.Media;
    using AnimalClassifier.Core.Recognitions.Uploads.Models;
    using Microsoft.Extensions.Logging;
    using System.Globalization;
    using static AnimalClassifier.Core.Recognitions.RecognitionMessages;
    using static AnimalClassifier.Core.Recognitions.Uploads.UploadMessages;

    public partial class UploadService : IUploadService
    {
        /// <summary>
        /// What a video is recorded as when no animal shows clearly enough in
        /// it.
        /// </summary>
        public const string UnrecognisedAnimal = "Unknown";

        // The form the frontend reads a video's scores in.
        private const string ScoreFormat = "0.00";

        private readonly IUploadClassifier uploadClassifier;
        private readonly IFileStorageService fileStorage;
        private readonly IMediaLinkService mediaLinks;
        private readonly IRecognitionRepository recognitions;
        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;
        private readonly ILogger<UploadService> logger;

        public UploadService(IUploadClassifier uploadClassifier,
                             IFileStorageService fileStorage,
                             IMediaLinkService mediaLinks,
                             IRecognitionRepository recognitions,
                             IUnitOfWork unitOfWork,
                             TimeProvider timeProvider,
                             ILogger<UploadService> logger)
        {
            this.uploadClassifier = uploadClassifier;
            this.fileStorage = fileStorage;
            this.mediaLinks = mediaLinks;
            this.recognitions = recognitions;
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
            this.logger = logger;
        }

        public async Task<ImageUploadResult> UploadImageAsync(string userId, UploadedFile file, CancellationToken cancellationToken)
        {
            UploadValidator.ValidateImage(file);

            // Classified before it is stored, so that an image the model fails
            // on leaves nothing to remove.
            var (image, prediction) = await uploadClassifier.ClassifyImageAsync(await ReadAllBytesAsync(file), cancellationToken);

            await using var content = new MemoryStream(image);
            var storedFile = await fileStorage.SaveAsync(userId, content, MediaFile.StoredImageExtension);

            var recognition = await RemovingOnFailureAsync(storedFile, () =>
                RecordAsync(userId, storedFile, prediction.Animal, prediction.Score, framesProcessed: null));

            return ToImageUploadResult(recognition);
        }

        public async Task<VideoUploadResult> UploadVideoAsync(string userId, UploadedFile file, CancellationToken cancellationToken)
        {
            UploadValidator.ValidateVideo(file);

            var storedFile = await StoreAsync(userId, file);

            return await RemovingOnFailureAsync(storedFile, async () =>
            {
                // Read back from where it was stored, since a video's frames
                // are read from a file.
                var frames = await uploadClassifier.ClassifyVideoAsync(storedFile.PhysicalPath, cancellationToken);

                var topAnimals = VideoSummary.TopAnimals(frames);
                var strongest = topAnimals.FirstOrDefault();

                var recognition = await RecordAsync(userId, storedFile, strongest?.Animal ?? UnrecognisedAnimal, strongest?.Score ?? 0, frames.Count);

                return new VideoUploadResult
                {
                    VideoId = recognition.Id,
                    FramesProcessed = frames.Count,
                    TopAnimals = topAnimals.Select(ToAnimalSummary).ToList(),
                    VideoPath = mediaLinks.CreateLink(userId, storedFile.FileName)
                };
            });
        }

        public async Task<ImageUploadResult> GetImageUploadAsync(string userId, int recognitionId, CancellationToken cancellationToken)
        {
            var recognition = await recognitions.GetForUserAsync(userId, recognitionId, cancellationToken)
                ?? throw new NotFoundException(RecognitionNotFound);

            return ToImageUploadResult(recognition);
        }

        private async Task<StoredFile> StoreAsync(string userId, UploadedFile file)
        {
            await using var content = file.OpenReadStream();

            return await fileStorage.SaveAsync(userId, content, Path.GetExtension(file.FileName));
        }

        private async Task<Recognition> RecordAsync(string userId, StoredFile storedFile, string animal, float score, int? framesProcessed)
        {
            var recognition = new Recognition
            {
                UserId = userId,
                FileName = storedFile.FileName,
                AnimalName = animal,
                PredictionScore = score,
                FramesProcessed = framesProcessed,
                DateRecognized = timeProvider.GetUtcNow().UtcDateTime
            };

            recognitions.Add(recognition);
            await unitOfWork.SaveChangesAsync();

            return recognition;
        }

        // A file without a recognition would be nobody's to see or delete, so
        // one whose recognition fails is removed again.
        private async Task<T> RemovingOnFailureAsync<T>(StoredFile storedFile, Func<Task<T>> work)
        {
            try
            {
                return await work();
            }
            catch
            {
                Remove(storedFile);
                throw;
            }
        }

        // Failing to remove it must not hide why the upload failed, so it is
        // logged for someone to remove by hand.
        private void Remove(StoredFile storedFile)
        {
            try
            {
                fileStorage.Delete(storedFile);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                LogFileNotRemoved(exception, storedFile.PhysicalPath);
            }
        }

        private static async Task<byte[]> ReadAllBytesAsync(UploadedFile file)
        {
            await using var content = file.OpenReadStream();
            using var buffer = new MemoryStream();

            await content.CopyToAsync(buffer);

            return buffer.ToArray();
        }

        private ImageUploadResult ToImageUploadResult(Recognition recognition) => new()
        {
            ImageId = recognition.Id,
            ImagePath = mediaLinks.CreateLink(recognition.UserId, recognition.FileName),
            RecognizedAnimal = recognition.AnimalName,
            DateRecognized = recognition.DateRecognized,
            PredictionScore = recognition.PredictionScore
        };

        private static AnimalSummary ToAnimalSummary(Prediction animal) => new()
        {
            Animal = animal.Animal,
            AverageScore = animal.Score.ToString(ScoreFormat, CultureInfo.InvariantCulture)
        };

        [LoggerMessage(Level = LogLevel.Error, Message = "Could not remove {Path}, stored for an upload that failed.")]
        private partial void LogFileNotRemoved(Exception exception, string path);
    }
}
