namespace AnimalClassifier.Infrastructure.Data.Queries
{
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Data.Queries;
    using Microsoft.EntityFrameworkCore;

    // Reads only, untracked, since nothing changes what they return and the
    // context need not keep a copy of each row to compare against.
    public class RecognitionCollectionQueries : IRecognitionCollectionQueries
    {
        private readonly AnimalClassifierDbContext context;

        public RecognitionCollectionQueries(AnimalClassifierDbContext context)
        {
            this.context = context;
        }

        private IQueryable<Recognition> Recognitions => context.Recognitions.AsNoTracking();

        public async Task<IReadOnlyList<AnimalFinds>> CountFindsByAnimalAsync(string userId, float minimumScore, CancellationToken cancellationToken) =>
            await Recognitions.Where(r => r.UserId == userId).Select(RecognitionFacts.Projection(minimumScore))
                .Where(f => f.FoundAnimal != null)
                .GroupBy(f => f.FoundAnimal!)
                .Select(g => new AnimalFinds { AnimalName = g.Key, Count = g.Count(), FirstFound = g.Min(f => f.DateRecognized) })
                .ToListAsync(cancellationToken);

        // EF Core cannot take the first of each group a GroupBy makes, but it
        // can from a query made for each distinct name, which it reads in one
        // go, as the search does.
        public async Task<IReadOnlyList<BestFind>> GetBestFindsAsync(string userId, IEnumerable<string> animalNames, IEnumerable<string> extensions, float minimumScore, CancellationToken cancellationToken)
        {
            var matching = Recognitions.InHistoryOf(userId, extensions).Select(RecognitionFacts.Projection(minimumScore))
                .Where(f => f.FoundAnimal != null && animalNames.Contains(f.FoundAnimal));

            // Among the finds, one with feedback is one whose user said it
            // shows the animal.
            var best = await matching
                .Select(f => f.FoundAnimal)
                .Distinct()
                .SelectMany(animalName => matching
                    .Where(f => f.FoundAnimal == animalName)
                    .OrderByDescending(f => f.Verdict != null)
                    .ThenByDescending(f => f.PredictionScore)
                    .ThenByDescending(f => f.DateRecognized)
                    .ThenByDescending(f => f.Id)
                    .Take(1))
                .Select(f => new { AnimalName = f.FoundAnimal!, f.Id })
                .ToListAsync(cancellationToken);

            // The facts are not the recognitions themselves, so those picked
            // are read whole afterwards, a row for each animal at most. One
            // deleted in between is left out, as though it had not been picked.
            var ids = best.Select(find => find.Id).ToList();
            var recognitions = await Recognitions
                .Where(r => ids.Contains(r.Id))
                .Include(r => r.Feedback)
                .ToListAsync(cancellationToken);

            return best
                .Join(recognitions, find => find.Id, r => r.Id, (find, r) => new BestFind { AnimalName = find.AnimalName, Recognition = r })
                .ToList();
        }

        public Task<RecognitionFind?> GetFindAsync(string userId, int recognitionId, float minimumScore, CancellationToken cancellationToken)
        {
            var finds = Recognitions.Where(r => r.UserId == userId).Select(RecognitionFacts.Projection(minimumScore));

            return finds
                .Where(f => f.Id == recognitionId)
                .Select(f => new RecognitionFind
                {
                    RecognizedAnimal = f.RecognizedAnimal,
                    FoundAnimal = f.FoundAnimal,
                    HasFeedback = f.Verdict != null,
                    IsFirstFind = f.FoundAnimal != null && !finds.Any(earlier =>
                        earlier.FoundAnimal == f.FoundAnimal
                        && (earlier.DateRecognized < f.DateRecognized
                            || (earlier.DateRecognized == f.DateRecognized && earlier.Id < f.Id)))
                })
                .SingleOrDefaultAsync(cancellationToken);
        }
    }
}
