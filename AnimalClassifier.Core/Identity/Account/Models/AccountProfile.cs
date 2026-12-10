namespace AnimalClassifier.Core.Identity.Account.Models
{
    /// <summary>
    /// What the signed-in user's account says about them.
    /// </summary>
    public class AccountProfile
    {
        public required string FullName { get; init; }

        public required string Email { get; init; }

        /// <summary>
        /// Whether the email has been confirmed by the link mailed to it.
        /// </summary>
        public required bool EmailConfirmed { get; init; }

        public required DateTime DateRegistered { get; init; }
    }
}
