namespace AnimalClassifier.Core.Identity.Authentication.Models
{
    public class RegisterResponse
    {
        public required string UserId { get; init; }
        public required string FullName { get; init; }
        public required string Email { get; init; }
    }
}