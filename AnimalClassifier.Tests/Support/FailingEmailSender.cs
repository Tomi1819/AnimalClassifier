namespace AnimalClassifier.Tests.Support
{
    using AnimalClassifier.Core.Common.Email;

    /// <summary>
    /// A mail server that is down, or refuses the credentials it is given.
    /// </summary>
    public sealed class FailingEmailSender : IEmailSender
    {
        public Task SendAsync(string recipient, string subject, string htmlBody) =>
            throw new InvalidOperationException("The mail server is down.");
    }
}
