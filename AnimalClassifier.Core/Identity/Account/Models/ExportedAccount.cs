namespace AnimalClassifier.Core.Identity.Account.Models
{
    /// <summary>
    /// The account itself, as its owner's copy of their data holds it.
    /// </summary>
    public class ExportedAccount
    {
        public required string FullName { get; init; }

        public required string Email { get; init; }

        public required DateTime DateRegistered { get; init; }

        public required IReadOnlyList<ExportedPasskey> Passkeys { get; init; }
    }
}
