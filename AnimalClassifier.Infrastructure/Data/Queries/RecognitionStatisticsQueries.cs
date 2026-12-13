namespace AnimalClassifier.Infrastructure.Data.Queries
{
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Data.Queries;
    using AnimalClassifier.Core.Recognitions.Uploads;
    using Microsoft.EntityFrameworkCore;

    // Reads only, untracked, since nothing changes what they return and the
    // context need not keep a copy of each row to compare against.
    public class RecognitionStatisticsQueries : IRecognitionStatisticsQueries
    {
        private readonly AnimalClassifierDbContext context;

        public RecognitionStatisticsQueries(AnimalClassifierDbContext context)
        {
            this.context = context;
        }

        private IQueryable<Recognition> RecognitionsOf(string userId) =>
            context.Recognitions.AsNoTracking().Where(r => r.UserId == userId);

        public Task<int> CountAsync(string userId, CancellationToken cancellationToken) =>
            RecognitionsOf(userId).CountAsync(cancellationToken);

        // Ties are put in alphabetical order, so that the same counts always
        // list the same animals.
        public async Task<IReadOnlyList<AnimalCount>> GetMostRecognisedAnimalsAsync(string userId, int count, CancellationToken cancellationToken) =>
            await RecognitionsOf(userId)
                .Where(r => r.AnimalName != UploadService.UnrecognisedAnimal)
                .GroupBy(r => r.AnimalName)
                .Select(g => new AnimalCount { AnimalName = g.Key, Count = g.Count() })
                .OrderByDescending(a => a.Count)
                .ThenBy(a => a.AnimalName)
                .Take(count)
                .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<string>> GetAnimalsInHistoryAsync(string userId, IEnumerable<string> animalNames, IEnumerable<string> extensions, CancellationToken cancellationToken) =>
            await context.Recognitions.AsNoTracking()
                .InHistoryOf(userId, extensions)
                .Where(r => animalNames.Contains(r.AnimalName))
                .Select(r => r.AnimalName)
                .Distinct()
                .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<DateTime>> GetDatesSinceAsync(string userId, DateTime since, CancellationToken cancellationToken) =>
            await RecognitionsOf(userId)
                .Where(r => r.DateRecognized >= since)
                .Select(r => r.DateRecognized)
                .ToListAsync(cancellationToken);
    }
}
