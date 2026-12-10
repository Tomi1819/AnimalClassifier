namespace AnimalClassifier.Core.Recognitions.Feedback
{
    using AnimalClassifier.Core.Common.Exceptions;
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Data.Repositories;
    using AnimalClassifier.Core.Recognitions.Classification;
    using AnimalClassifier.Core.Recognitions.Feedback.Models;
    using AnimalClassifier.Core.Recognitions.Media;
    using static AnimalClassifier.Core.Recognitions.Feedback.FeedbackMessages;
    using static AnimalClassifier.Core.Recognitions.RecognitionMessages;

    public class FeedbackService : IFeedbackService
    {
        private const int PageSize = 20;

        private readonly IImageClassifier classifier;
        private readonly IRecognitionRepository recognitions;
        private readonly IRecognitionFeedbackRepository feedbackRepository;
        private readonly IMediaLinkService mediaLinks;
        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;

        public FeedbackService(IImageClassifier classifier,
                               IRecognitionRepository recognitions,
                               IRecognitionFeedbackRepository feedbackRepository,
                               IMediaLinkService mediaLinks,
                               IUnitOfWork unitOfWork,
                               TimeProvider timeProvider)
        {
            this.classifier = classifier;
            this.recognitions = recognitions;
            this.feedbackRepository = feedbackRepository;
            this.mediaLinks = mediaLinks;
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
        }

        public IReadOnlyList<string> GetKnownAnimals() => classifier.KnownAnimals.Names;

        public async Task<PagedResult<FeedbackItem>> GetFeedbackAsync(string userId, int page, CancellationToken cancellationToken)
        {
            var feedback = await feedbackRepository.GetPageForUserAsync(userId, page, PageSize, cancellationToken);

            return feedback.Map(ToFeedbackItem);
        }

        // A caller who goes away stops it before anything is written.
        public async Task<FeedbackDetails> GiveFeedbackAsync(string userId, int recognitionId, FeedbackRequest request, CancellationToken cancellationToken)
        {
            var recognition = await recognitions.GetForUserAsync(userId, recognitionId, cancellationToken)
                ?? throw new NotFoundException(RecognitionNotFound);

            // A video's recognition names only the animal seen in it most, so
            // it cannot say which frames were wrong, and there is no image of
            // its own to train on.
            if (!MediaFile.IsImage(recognition.FileName))
            {
                throw new RequestRefusedException(ImagesOnly);
            }

            var actualAnimal = FeedbackValidator.TidyActualAnimal(request.Verdict, request.ActualAnimal, recognition.AnimalName, classifier.KnownAnimals);
            var comment = FeedbackValidator.TidyComment(request.Comment);

            try
            {
                return await SaveFeedbackAsync(userId, recognitionId, request, actualAnimal, comment);
            }
            catch (DuplicateKeyException)
            {
                // Another request gave the recognition its first feedback since
                // this one looked, so this one changes that, as it would have a
                // moment later.
                return await SaveFeedbackAsync(userId, recognitionId, request, actualAnimal, comment);
            }
        }

        public async Task WithdrawFeedbackAsync(string userId, int recognitionId)
        {
            var feedback = await feedbackRepository.FindForUserAsync(userId, recognitionId)
                ?? throw new NotFoundException(FeedbackNotFound);

            feedbackRepository.Remove(feedback);
            await unitOfWork.SaveChangesAsync();
        }

        // Adds the recognition's feedback, or changes the one it has.
        private async Task<FeedbackDetails> SaveFeedbackAsync(string userId, int recognitionId, FeedbackRequest request, string? actualAnimal, string? comment)
        {
            var feedback = await feedbackRepository.FindForUserAsync(userId, recognitionId);
            var now = timeProvider.GetUtcNow().UtcDateTime;

            if (feedback is null)
            {
                feedback = new RecognitionFeedback(recognitionId, request.Verdict, actualAnimal, comment, request.AllowsTraining, now);
                feedbackRepository.Add(feedback);
            }
            else
            {
                feedback.Change(request.Verdict, actualAnimal, comment, request.AllowsTraining, now);
            }

            await unitOfWork.SaveChangesAsync();

            return FeedbackDetails.From(feedback);
        }

        private FeedbackItem ToFeedbackItem(RecognitionFeedback feedback) => new()
        {
            RecognitionId = feedback.RecognitionId,
            ImagePath = mediaLinks.CreateLink(feedback.Recognition.UserId, feedback.Recognition.FileName),
            RecognizedAnimal = feedback.Recognition.AnimalName,
            PredictionScore = feedback.Recognition.PredictionScore,
            DateRecognized = feedback.Recognition.DateRecognized,
            Feedback = FeedbackDetails.From(feedback)
        };
    }
}
