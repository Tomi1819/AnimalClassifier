namespace AnimalClassifier.Infrastructure.Data.Queries
{
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Data.Queries;
    using Microsoft.EntityFrameworkCore;

    public class FeedbackSummaryQueries : IFeedbackSummaryQueries
    {
        private readonly AnimalClassifierDbContext context;

        public FeedbackSummaryQueries(AnimalClassifierDbContext context)
        {
            this.context = context;
        }

        public Task<Dictionary<FeedbackVerdict, int>> CountByVerdictAsync(CancellationToken cancellationToken) =>
            context.RecognitionFeedback
                .GroupBy(f => f.Verdict)
                .Select(g => new { Verdict = g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.Verdict, g => g.Count, cancellationToken);

        public Task<Dictionary<FeedbackReviewStatus, int>> CountForReviewByStatusAsync(CancellationToken cancellationToken) =>
            context.RecognitionFeedback.ForReview()
                .GroupBy(f => f.ReviewStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.Status, g => g.Count, cancellationToken);

        // Ties are put in alphabetical order, so that the same counts always
        // list the same mistakes.
        public async Task<IReadOnlyList<MistakeCount>> GetMostCommonMistakesAsync(int count, CancellationToken cancellationToken) =>
            await context.RecognitionFeedback
                .Where(f => f.Verdict == FeedbackVerdict.WrongAnimal)
                .GroupBy(f => new { RecognizedAnimal = f.Recognition.AnimalName, ActualAnimal = f.ActualAnimal! })
                .Select(g => new MistakeCount { RecognizedAnimal = g.Key.RecognizedAnimal, ActualAnimal = g.Key.ActualAnimal, Count = g.Count() })
                .OrderByDescending(m => m.Count)
                .ThenBy(m => m.RecognizedAnimal)
                .ThenBy(m => m.ActualAnimal)
                .Take(count)
                .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<AnimalCount>> GetMostNamedUnlistedAnimalsAsync(int count, CancellationToken cancellationToken) =>
            await context.RecognitionFeedback
                .Where(f => f.Verdict == FeedbackVerdict.UnlistedAnimal)
                .GroupBy(f => f.ActualAnimal!)
                .Select(g => new AnimalCount { AnimalName = g.Key, Count = g.Count() })
                .OrderByDescending(a => a.Count)
                .ThenBy(a => a.AnimalName)
                .Take(count)
                .ToListAsync(cancellationToken);
    }
}
