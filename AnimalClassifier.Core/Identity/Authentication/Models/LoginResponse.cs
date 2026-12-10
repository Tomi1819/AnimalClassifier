namespace AnimalClassifier.Core.Identity.Authentication.Models
{
    public class LoginResponse
    {
        public required string Token { get; init; }
        public required DateTime Expiration { get; init; }
        public required IReadOnlyList<string> Roles { get; init; }
    }
}
