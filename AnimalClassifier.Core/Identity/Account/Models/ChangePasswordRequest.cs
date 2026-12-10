namespace AnimalClassifier.Core.Identity.Account.Models
{
    public class ChangePasswordRequest
    {
        public string CurrentPassword { get; init; } = string.Empty;

        public string NewPassword { get; init; } = string.Empty;
    }
}
