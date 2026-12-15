namespace AnimalClassifier.Identity
{
    using AnimalClassifier.Core.Identity.EmailConfirmation;
    using Microsoft.AspNetCore.Identity;

    /// <summary>
    /// A type of its own, so that setting the lifetime of these tokens leaves
    /// that of every other alone.
    /// </summary>
    public class EmailConfirmationTokenProviderOptions : DataProtectionTokenProviderOptions
    {
        public EmailConfirmationTokenProviderOptions()
        {
            Name = EmailConfirmationTokenProvider.ProviderName;
            TokenLifespan = EmailConfirmationEmail.LinkLifespan;
        }
    }
}
