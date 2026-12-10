namespace AnimalClassifier.ErrorHandling
{
    using AnimalClassifier.Core.Common.Models;
    using Microsoft.AspNetCore.Diagnostics;

    /// <summary>
    /// Gives a message to the failures ASP.NET Core answers with a status
    /// alone: a request without a valid session, or from an account without
    /// the role it needs, to an address the API does not serve, with a method
    /// the address does not take, or with a body of a type it does not read.
    /// Any other status without a body, such as that of a range past the end
    /// of a file, is left as it is.
    /// </summary>
    public static class StatusCodeResponse
    {
        private static readonly Dictionary<int, string> Messages = new()
        {
            [StatusCodes.Status401Unauthorized] = ErrorMessages.NotSignedIn,
            [StatusCodes.Status403Forbidden] = ErrorMessages.Forbidden,
            [StatusCodes.Status404NotFound] = ErrorMessages.NotFound,
            [StatusCodes.Status405MethodNotAllowed] = ErrorMessages.MethodNotAllowed,
            [StatusCodes.Status415UnsupportedMediaType] = ErrorMessages.UnsupportedMediaType
        };

        public static async Task WriteAsync(StatusCodeContext context)
        {
            var response = context.HttpContext.Response;

            if (Messages.TryGetValue(response.StatusCode, out var message))
            {
                await response.WriteAsJsonAsync(new MessageResponse { Message = message }, context.HttpContext.RequestAborted);
            }
        }
    }
}
