namespace AnimalClassifier.Core.Admin.Models
{
    public class AdminUserItem
    {
        public required string Id { get; init; }
        public required string FullName { get; init; }
        public required string Email { get; init; }
        public required DateTime DateRegistered { get; init; }
        public required bool IsAdmin { get; init; }
        public required bool IsLocked { get; init; }
        public required int RecognitionCount { get; init; }
    }
}
