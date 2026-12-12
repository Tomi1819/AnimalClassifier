namespace AnimalClassifier.Extensions
{
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.ErrorHandling;
    using AnimalClassifier.RateLimiting;
    using Microsoft.AspNetCore.RateLimiting;
    using Microsoft.Extensions.Options;
    using System.Net;
    using System.Net.Sockets;
    using System.Threading.RateLimiting;

    public static class RateLimitingServiceCollectionExtension
    {
        private const string UnknownClient = "unknown";

        // The half of an IPv6 address that names the network, in bytes.
        private const int IPv6NetworkLength = 8;

        /// <summary>
        /// Caps how often one caller may try to sign in, since a lockout
        /// guards only the account a wrong password was tried on, and a passkey
        /// is work to check even when it is refused; how often one may register,
        /// confirm an email or ask for a password reset, since the endpoints
        /// mail an address the caller picks or hand out attempts at a token;
        /// how often one account may export its data, since each export reads
        /// every file the account uploaded; how often one may ask for another
        /// link to confirm its email, for the same reason as registering; and
        /// how often one may upload, since each upload is stored and takes a
        /// processor for as long as the model runs on it.
        ///
        /// How often an account's password may be confirmed from inside a
        /// session is capped as well, by the service that confirms it rather
        /// than by an endpoint, so that nothing asking for the password can
        /// leave the cap out. So is how many uploads are worked on at once,
        /// by the service that works on them, so that only an upload this
        /// limit let through ever waits for a turn.
        /// </summary>
        public static IServiceCollection AddApplicationRateLimiting(this IServiceCollection services)
        {
            services.AddSettings<RateLimitSettings>();

            // Otherwise the refusal arrives as a bare status the frontend
            // has nothing to show for.
            services.AddRateLimiter(options => options.OnRejected = RespondTooManyRequestsAsync);

            // Read from the settings once they can be, which is after they
            // have been checked.
            services.AddOptions<RateLimiterOptions>()
                .Configure<IOptions<RateLimitSettings>>((options, settings) => AddPolicies(options, settings.Value));

            return services;
        }

        private static void AddPolicies(RateLimiterOptions options, RateLimitSettings settings)
        {
            options.AddPolicy<string>(RateLimitPolicies.Login, context => LimitPerAddress(
                context, settings.LoginPermitLimit, settings.LoginWindowMinutes));

            options.AddPolicy<string>(RateLimitPolicies.PasskeyLogin, context => LimitPerAddress(
                context, settings.PasskeyLoginPermitLimit, settings.PasskeyLoginWindowMinutes));

            options.AddPolicy<string>(RateLimitPolicies.Register, context => LimitPerAddress(
                context, settings.RegisterPermitLimit, settings.RegisterWindowMinutes));

            options.AddPolicy<string>(RateLimitPolicies.PasswordReset, context => LimitPerAddress(
                context, settings.PasswordResetPermitLimit, settings.PasswordResetWindowMinutes));

            options.AddPolicy<string>(RateLimitPolicies.ConfirmEmail, context => LimitPerAddress(
                context, settings.ConfirmEmailPermitLimit, settings.ConfirmEmailWindowMinutes));

            // Counted per account rather than per address, as only a
            // signed-in user can export, and people sharing an address
            // should not use up each other's exports.
            options.AddPolicy<string>(RateLimitPolicies.DataExport, context => FixedWindow(
                context.User.Id() ?? UnknownClient, settings.DataExportPermitLimit, settings.DataExportWindowMinutes));

            options.AddPolicy<string>(RateLimitPolicies.ConfirmationEmail, context => FixedWindow(
                context.User.Id() ?? UnknownClient, settings.ConfirmationEmailPermitLimit, settings.ConfirmationEmailWindowMinutes));

            options.AddPolicy<string>(RateLimitPolicies.Upload, context => FixedWindow(
                context.User.Id() ?? UnknownClient, settings.UploadPermitLimit, settings.UploadWindowMinutes));
        }

        // Callers sharing an address share a window. Counting them all as one
        // instead would let a single caller spend everybody's attempts.
        private static RateLimitPartition<string> LimitPerAddress(HttpContext context, int permitLimit, int windowMinutes) =>
            FixedWindow(CallerKey(context.Connection.RemoteIpAddress), permitLimit, windowMinutes);

        // An IPv6 caller is usually given a whole /64 network, and could have a
        // new address for every request, so the network is counted as one. An IPv4
        // address can arrive written as an IPv6 one, all of which are in the same
        // network, so it is turned back first.
        private static string CallerKey(IPAddress? address)
        {
            if (address is null)
            {
                return UnknownClient;
            }

            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }

            return address.AddressFamily == AddressFamily.InterNetworkV6
                ? Convert.ToHexString(address.GetAddressBytes(), 0, IPv6NetworkLength)
                : address.ToString();
        }

        private static RateLimitPartition<string> FixedWindow(string partitionKey, int permitLimit, int windowMinutes) =>
            RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromMinutes(windowMinutes)
            });

        private static async ValueTask RespondTooManyRequestsAsync(OnRejectedContext context, CancellationToken cancellationToken)
        {
            context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

            await context.HttpContext.Response.WriteAsJsonAsync(
                new MessageResponse { Message = ErrorMessages.TooManyRequests }, cancellationToken);
        }
    }
}
