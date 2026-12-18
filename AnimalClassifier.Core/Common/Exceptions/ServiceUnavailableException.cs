namespace AnimalClassifier.Core.Common.Exceptions
{
    /// <summary>
    /// The request was fine, but a service outside the app that it needs, such
    /// as the mail server, failed it. Trying again later may well succeed.
    /// </summary>
    public class ServiceUnavailableException : DomainException
    {
        public ServiceUnavailableException(string message)
            : base(message)
        {
        }
    }
}
