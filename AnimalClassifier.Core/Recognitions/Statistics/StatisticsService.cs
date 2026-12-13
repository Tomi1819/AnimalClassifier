namespace AnimalClassifier.Core.Recognitions.Statistics
{
    using AnimalClassifier.Core.Data.Queries;
    using AnimalClassifier.Core.Recognitions.Statistics.Models;

    // Everything is counted by the database, so that the work and what is
    // read do not grow with every recognition the user made. Only the dates
    // of the days asked for are read, to be put into their days in the
    // caller's time zone, which the database does not know.
    public class StatisticsService : IStatisticsService
    {
        /// <summary>
        /// How many of the animals recognised most are listed.
        /// </summary>
        public const int MostCommonAnimalCount = 3;

        private readonly IRecognitionStatisticsQueries recognitionStatistics;
        private readonly TimeProvider timeProvider;

        public StatisticsService(IRecognitionStatisticsQueries recognitionStatistics, TimeProvider timeProvider)
        {
            this.recognitionStatistics = recognitionStatistics;
            this.timeProvider = timeProvider;
        }

        public Task<int> GetTotalRecognitionsAsync(string userId, CancellationToken cancellationToken) =>
            recognitionStatistics.CountAsync(userId, cancellationToken);

        public async Task<IReadOnlyList<MostCommonAnimal>> GetMostCommonAnimalsAsync(string userId, CancellationToken cancellationToken)
        {
            var animals = await recognitionStatistics.GetMostRecognisedAnimalsAsync(userId, MostCommonAnimalCount, cancellationToken);

            // As the search finds them, whose collation ignores case.
            var withImages = (await recognitionStatistics.GetAnimalsInHistoryAsync(
                userId, animals.Select(animal => animal.AnimalName), MediaFile.ImageExtensions, cancellationToken))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            return animals
                .Select(animal => new MostCommonAnimal
                {
                    AnimalName = animal.AnimalName,
                    Count = animal.Count,
                    HasImages = withImages.Contains(animal.AnimalName)
                })
                .ToList();
        }

        public async Task<IReadOnlyList<DailyRecognitionCount>> GetDailyRecognitionCountsAsync(string userId, int days, string? timeZoneId, CancellationToken cancellationToken)
        {
            var timeZone = UserTimeZone.Find(timeZoneId);

            // Read once, so that today and the days read are the same
            // whenever the request runs across midnight.
            var now = timeProvider.GetUtcNow().UtcDateTime;
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, timeZone));
            var firstDay = today.AddDays(1 - days);

            // A day more than asked for, which covers the first day wherever
            // it starts in relation to UTC.
            var dates = await recognitionStatistics.GetDatesSinceAsync(userId, now.AddDays(-(days + 1)), cancellationToken);

            var counts = dates
                .GroupBy(date => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(date, timeZone)))
                .ToDictionary(day => day.Key, day => day.Count());

            return Enumerable.Range(0, days)
                .Select(offset => firstDay.AddDays(offset))
                .Select(day => new DailyRecognitionCount
                {
                    Date = day,
                    Count = counts.GetValueOrDefault(day)
                })
                .ToList();
        }
    }
}
