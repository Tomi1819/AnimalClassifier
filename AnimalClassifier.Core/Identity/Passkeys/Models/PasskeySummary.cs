namespace AnimalClassifier.Core.Identity.Passkeys.Models
{
    /// <summary>
    /// One of the passkeys registered to an account, as its owner sees it.
    /// </summary>
    public class PasskeySummary
    {
        /// <summary>
        /// The credential id, in the base64url form it travels in.
        /// </summary>
        public required string Id { get; init; }

        public required string Name { get; init; }

        public required DateTime DateAdded { get; init; }
    }
}
