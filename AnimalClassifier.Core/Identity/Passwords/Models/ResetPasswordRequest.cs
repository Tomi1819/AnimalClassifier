namespace AnimalClassifier.Core.Identity.Passwords.Models
{
    public class ResetPasswordRequest
    {
        public string Email { get; init; } = string.Empty;

        /// <summary>
        /// The token from the emailed link, still encoded as it travelled.
        /// </summary>
        public string Token { get; init; } = string.Empty;

        public string NewPassword { get; init; } = string.Empty;
    }
}
