namespace AnimalClassifier.Core.Recognitions.Achievements
{
    using AnimalClassifier.Core.Common.Exceptions;
    using AnimalClassifier.Core.Data.Queries;
    using AnimalClassifier.Core.Recognitions.Achievements.Models;
    using AnimalClassifier.Core.Recognitions.Classification;
    using AnimalClassifier.Core.Recognitions.Collection;
    using Microsoft.Extensions.Options;
    using static AnimalClassifier.Core.Recognitions.Achievements.AchievementMessages;

    // Nothing is stored: the user's recognitions are read in one query, a
    // short row each, and the rules run over them here, where they can be
    // tested without a database. The rules also say which recognition earned
    // what, so nothing needs to remember what the user was told before.
    public class AchievementService : IAchievementService
    {
        private readonly IRecognitionAchievementQueries recognitionAchievements;
        private readonly IImageClassifier classifier;
        private readonly CollectionSettings collectionSettings;

        public AchievementService(IRecognitionAchievementQueries recognitionAchievements,
                                  IImageClassifier classifier,
                                  IOptions<CollectionSettings> collectionSettingsOptions)
        {
            this.recognitionAchievements = recognitionAchievements;
            this.classifier = classifier;
            collectionSettings = collectionSettingsOptions.Value;
        }

        public async Task<AchievementProgress> GetAchievementsAsync(string userId, string? timeZoneId, CancellationToken cancellationToken) =>
            AchievementEvaluator.Evaluate(await ReadFactsAsync(userId, timeZoneId, cancellationToken));

        public async Task<RecognitionAchievements> GetRecognitionAchievementsAsync(string userId, int recognitionId, string? timeZoneId, CancellationToken cancellationToken)
        {
            var facts = await ReadFactsAsync(userId, timeZoneId, cancellationToken);

            return facts.Contains(recognitionId)
                ? AchievementEvaluator.EvaluateRecognition(facts, recognitionId)
                : throw new NotFoundException(RecognitionNotFound);
        }

        // The time zone is checked first, so that a request refused for it
        // reads nothing.
        private async Task<AchievementFacts> ReadFactsAsync(string userId, string? timeZoneId, CancellationToken cancellationToken)
        {
            var timeZone = UserTimeZone.Find(timeZoneId);

            var recognitions = await recognitionAchievements.GetFactsAsync(userId, collectionSettings.MinimumScore, cancellationToken);

            return new AchievementFacts(recognitions, classifier.KnownAnimals, timeZone);
        }
    }
}
