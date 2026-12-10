namespace AnimalClassifier.Core.Identity.EmailConfirmation.Models
{
    public class ConfirmEmailRequest
    {
        public string Email { get; init; } = string.Empty;

        /// <summary>
        /// The token from the emailed link, still encoded as it travelled.
        /// </summary>
        public string Token { get; init; } = string.Empty;
    }
}
