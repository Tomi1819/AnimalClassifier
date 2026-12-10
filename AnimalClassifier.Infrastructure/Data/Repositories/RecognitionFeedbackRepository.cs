namespace AnimalClassifier.Infrastructure.Data.Repositories
{
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Data.Repositories;
    using Microsoft.EntityFrameworkCore;

    public class RecognitionFeedbackRepository : IRecognitionFeedbackRepository
    {
        private readonly AnimalClassifierDbContext context;

        public RecognitionFeedbackRepository(AnimalClassifierDbContext context)
        {
            this.context = context;
        }

        public void Add(RecognitionFeedback feedback) => context.RecognitionFeedback.Add(feedback);

        public void Remove(RecognitionFeedback feedback) => context.RecognitionFeedback.Remove(feedback);

        public Task<RecognitionFeedback?> FindForUserAsync(string userId, int recognitionId) =>
            context.RecognitionFeedback
                .FirstOrDefaultAsync(f => f.RecognitionId == recognitionId && f.Recognition.UserId == userId);

        public Task<PagedResult<RecognitionFeedback>> GetPageForUserAsync(string userId, int page, int pageSize, CancellationToken cancellationToken) =>
            context.RecognitionFeedback
                .Where(f => f.Recognition.UserId == userId)
                .AsNoTracking()
                .Include(f => f.Recognition)
                .OrderByDescending(f => f.DateSubmitted)
                .ThenByDescending(f => f.Id)
                .ToPageAsync(page, pageSize, cancellationToken);

        public Task<PagedResult<RecognitionFeedback>> GetPageForReviewAsync(FeedbackReviewStatus status, int page, int pageSize, CancellationToken cancellationToken) =>
            context.RecognitionFeedback.ForReview()
                .Where(f => f.ReviewStatus == status)
                .AsNoTracking()
                .Include(f => f.Recognition)
                .OrderBy(f => f.DateSubmitted)
                .ThenBy(f => f.Id)
                .ToPageAsync(page, pageSize, cancellationToken);

        public Task<RecognitionFeedback?> FindForReviewAsync(int id) =>
            context.RecognitionFeedback.ForReview().FirstOrDefaultAsync(f => f.Id == id);

        public async Task<IReadOnlyList<RecognitionFeedback>> GetAcceptedForTrainingAsync(CancellationToken cancellationToken) =>
            await context.RecognitionFeedback.ForReview()
                .Where(f => f.ReviewStatus == FeedbackReviewStatus.Accepted)
                .AsNoTracking()
                .Include(f => f.Recognition)
                .OrderBy(f => f.DateSubmitted)
                .ThenBy(f => f.Id)
                .ToListAsync(cancellationToken);
    }
}
