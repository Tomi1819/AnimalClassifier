namespace AnimalClassifier.Core.Recognitions.History
{
    using AnimalClassifier.Core.Common.Exceptions;
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.Core.Common.Storage;
    using AnimalClassifier.Core.Data.Repositories;
    using AnimalClassifier.Core.Recognitions.Media;
    using Microsoft.Extensions.Logging;
    using static AnimalClassifier.Core.Recognitions.RecognitionMessages;

    public partial class RecognitionHistoryService : IRecognitionHistoryService
    {
        /// <summary>
        /// How many recognitions a page of the history holds.
        /// </summary>
        public const int PageSize = 20;

        private readonly IRecognitionRepository recognitions;
        private readonly IFileStorageService fileStorage;
        private readonly IMediaLinkService mediaLinks;
        private readonly ILogger<RecognitionHistoryService> logger;

        public RecognitionHistoryService(IRecognitionRepository recognitions,
                                         IFileStorageService fileStorage,
                                         IMediaLinkService mediaLinks,
                                         ILogger<RecognitionHistoryService> logger)
        {
            this.recognitions = recognitions;
            this.fileStorage = fileStorage;
            this.mediaLinks = mediaLinks;
            this.logger = logger;
        }

        public async Task<PagedResult<RecognitionDetails>> GetHistoryAsync(string userId, int page, CancellationToken cancellationToken)
        {
            var history = await recognitions.GetHistoryPageAsync(userId, page, PageSize, cancellationToken);

            return history.Map(recognition => recognition.ToDetails(mediaLinks));
        }

        public async Task<PagedResult<RecognitionDetails>> GetHistoryForOthersAsync(string userId, int page, CancellationToken cancellationToken)
        {
            var history = await GetHistoryAsync(userId, page, cancellationToken);

            return history.Map(recognition => recognition with { Place = null, Note = null });
        }

        public async Task<RecognitionDetails> GetRecognitionAsync(string userId, int recognitionId, CancellationToken cancellationToken)
        {
            var recognition = await recognitions.GetForUserAsync(userId, recognitionId, cancellationToken)
                ?? throw new NotFoundException(RecognitionNotFound);

            return recognition.ToDetails(mediaLinks);
        }

        public async Task ClearHistoryAsync(string userId)
        {
            var cleared = await recognitions.ClearHistoryAsync(userId);

            LogHistoryCleared(cleared, userId);
        }

        public async Task DeleteRecognitionAsync(string userId, int recognitionId)
        {
            var recognition = await recognitions.GetForUserAsync(userId, recognitionId, CancellationToken.None)
                ?? throw new NotFoundException(RecognitionNotFound);

            await recognitions.DeleteAsync(recognition.Id);

            // Only once the recognition is gone, since nothing could bring
            // the file back if removing the recognition failed.
            DeleteFile(userId, recognition.FileName);

            LogRecognitionDeleted(recognition.Id, userId);
        }

        // The recognition is gone by now, so a file that will not go, such as
        // one still being read, must not turn the answer into a failure. It
        // is logged for someone to remove by hand.
        private void DeleteFile(string userId, string fileName)
        {
            try
            {
                fileStorage.Delete(userId, fileName);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                LogFileNotDeleted(exception, fileName, userId);
            }
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "Cleared {Count} recognition(s) from the history of user {UserId}.")]
        private partial void LogHistoryCleared(int count, string userId);

        [LoggerMessage(Level = LogLevel.Information, Message = "Deleted recognition {RecognitionId} of user {UserId}.")]
        private partial void LogRecognitionDeleted(int recognitionId, string userId);

        [LoggerMessage(Level = LogLevel.Error, Message = "Could not delete {FileName} of user {UserId}, whose recognition was deleted.")]
        private partial void LogFileNotDeleted(Exception exception, string fileName, string userId);
    }
}
