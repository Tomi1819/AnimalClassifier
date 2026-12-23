namespace AnimalClassifier.Infrastructure.Data.Queries
{
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Data.Queries;
    using Microsoft.EntityFrameworkCore;

    // Reads only, untracked, since nothing changes what they return and the
    // context need not keep a copy of each row to compare against.
    public class RecognitionSearchQueries : IRecognitionSearchQueries
    {
        private readonly AnimalClassifierDbContext context;

        public RecognitionSearchQueries(AnimalClassifierDbContext context)
        {
            this.context = context;
        }

        // What a search finds: the user's recognitions but the cleared ones,
        // of a file whose name ends with one of the extensions.
        private IQueryable<Recognition> Searchable(string userId, IEnumerable<string> extensions) =>
            context.Recognitions.AsNoTracking().InHistoryOf(userId, extensions);

        public async Task<IReadOnlyList<AnimalCount>> CountByAnimalNameAsync(string userId, string term, IEnumerable<string> extensions, CancellationToken cancellationToken) =>
            await Searchable(userId, extensions)
                .Where(r => r.AnimalName.Contains(term))
                .GroupBy(r => r.AnimalName)
                .Select(g => new AnimalCount { AnimalName = g.Key, Count = g.Count() })
                .OrderByDescending(a => a.Count)
                .ThenBy(a => a.AnimalName)
                .ToListAsync(cancellationToken);

        // EF Core cannot take a few from each group a GroupBy makes, but it
        // can from a query made for each distinct name, which it reads in one
        // go, numbering each animal's recognitions to keep the first few.
        public async Task<IReadOnlyList<Recognition>> GetLatestByAnimalsAsync(string userId, IEnumerable<string> animalNames, IEnumerable<string> extensions, int countPerAnimal, CancellationToken cancellationToken)
        {
            var matching = Searchable(userId, extensions).Where(r => animalNames.Contains(r.AnimalName));

            return await matching
                .Select(r => r.AnimalName)
                .Distinct()
                .SelectMany(animalName => matching
                    .Where(r => r.AnimalName == animalName)
                    .OrderByDescending(r => r.DateRecognized)
                    .ThenByDescending(r => r.Id)
                    .Take(countPerAnimal))
                .Include(r => r.Feedback)
                .OrderBy(r => r.AnimalName)
                .ThenByDescending(r => r.DateRecognized)
                .ThenByDescending(r => r.Id)
                .ToListAsync(cancellationToken);
        }
    }
}
