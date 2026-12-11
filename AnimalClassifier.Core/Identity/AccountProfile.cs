namespace AnimalClassifier.Core.Identity
{
    using AnimalClassifier.Core.Data.Entities;

    /// <summary>
    /// An account, as every answer about one shows it: registering's, and
    /// the signed-in user's own.
    /// </summary>
    public class AccountProfile
    {
        public required string Id { get; init; }

        public required string FullName { get; init; }

        public required string Email { get; init; }

        /// <summary>
        /// Whether the email has been confirmed by the link mailed to it.
        /// </summary>
        public required bool EmailConfirmed { get; init; }

        public required DateTime DateRegistered { get; init; }

        public static AccountProfile From(ApplicationUser user) => new()
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            EmailConfirmed = user.EmailConfirmed,
            DateRegistered = user.DateRegistered
        };
    }
}
