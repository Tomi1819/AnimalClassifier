using AnimalClassifier.Cors;
using AnimalClassifier.ErrorHandling;
using AnimalClassifier.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplicationHosting(builder.Environment);

builder.Services.AddApplicationClock();

builder.Services.AddApplicationPersistence(builder.Configuration);

builder.Services.AddApplicationEmail(builder.Configuration, builder.Environment);

builder.Services.AddApplicationStorage(builder.Environment);

builder.Services.AddApplicationFrontend();

builder.Services.AddApplicationIdentity();

builder.Services.AddApplicationAuthentication();

builder.Services.AddApplicationPasskeys();

builder.Services.AddApplicationRecognitions(builder.Configuration, builder.Environment);

builder.Services.AddApplicationAdmin();

builder.Services.AddApplicationApi();

builder.Services.AddApplicationRateLimiting();

builder.Services.AddApplicationCors();

var app = builder.Build();

await app.SeedRolesAsync();

// First, so that everything after it sees the caller's own address and scheme
// rather than a reverse proxy's.
app.UseForwardedHeaders();

// Next, so that a failure anywhere after it is answered in the same shape.
app.UseExceptionHandler();

// And one answered with a status alone, such as a request without a session.
app.UseStatusCodePages(StatusCodeResponse.WriteAsync);

app.UseSecurityHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseCors(CorsSettings.PolicyName);

app.UseAuthentication();
app.UseAuthorization();

// After authorization, so that a limit kept per account knows whose request it
// is, and a request refused for want of a session is not counted.
app.UseRateLimiter();

// Every controller asks for a session unless it is marked [AllowAnonymous], so
// that one added without saying either is closed rather than open.
app.MapControllers().RequireAuthorization();

// The API's description, at /openapi/v1.json, for whoever writes a client for
// it. Only in Development, where that client is written.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// What a deployment asks once the new API has started, before calling it done.
// Under /api, as that is all the reverse proxy passes on to the API, and it
// says only whether the API is healthy, never why not.
app.MapHealthChecks("/api/health");

app.Run();
