namespace AnimalClassifier.Core.Recognitions.Training.Models
{
    /// <summary>
    /// What the feedback says of the model as a whole: how often users agree
    /// with it, the animals it takes for others, and those it does not know
    /// that users looked for. It counts all of it, whether or not it allows
    /// training, as none of it names whose it is.
    /// </summary>
    public class FeedbackSummary
    {
        public required int TotalCount { get; init; }

        public required int CorrectCount { get; init; }

        public required int WrongAnimalCount { get; init; }

        public required int UnlistedAnimalCount { get; init; }

        /// <summary>
        /// How much of the feedback that allows training waits for review.
        /// </summary>
        public required int PendingCount { get; init; }

        /// <summary>
        /// How much of the feedback that allows training was accepted, which
        /// is what an export holds.
        /// </summary>
        public required int AcceptedCount { get; init; }

        public required int RejectedCount { get; init; }

        /// <summary>
        /// The animals the model took for others most often, most first.
        /// </summary>
        public required IReadOnlyList<CommonMistake> CommonMistakes { get; init; }

        /// <summary>
        /// The animals the model does not know that users named most, most
        /// first, which are the ones to add to it.
        /// </summary>
        public required IReadOnlyList<RequestedAnimal> RequestedAnimals { get; init; }
    }
}
