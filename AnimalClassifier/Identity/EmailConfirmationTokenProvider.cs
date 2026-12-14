namespace AnimalClassifier.Identity
{
    using AnimalClassifier.Core.Data.Entities;
    using Microsoft.AspNetCore.DataProtection;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.Extensions.Options;

    /// <summary>
    /// Issues the tokens that confirm an email. Identity's default provider
    /// would issue them with those that reset a password, and give both the
    /// same lifetime.
    /// </summary>
    public class EmailConfirmationTokenProvider : DataProtectorTokenProvider<ApplicationUser>
    {
        public const string ProviderName = "EmailConfirmation";

        public EmailConfirmationTokenProvider(IDataProtectionProvider dataProtectionProvider,
                                              IOptions<EmailConfirmationTokenProviderOptions> options,
                                              ILogger<EmailConfirmationTokenProvider> logger)
            : base(dataProtectionProvider, options, logger)
        {
        }
    }
}
