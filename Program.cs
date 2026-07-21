using System.Text.Json;
using System.Threading.RateLimiting;
using AppBeautyAuthServer.Models;
using AppBeautyAuthServer.Options;
using AppBeautyAuthServer.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Azure App Service injects App Settings as environment variables.
// Nested settings use double underscores, for example:
// Authentication__UserName, Authentication__Password.
builder.Configuration.AddEnvironmentVariables();

var serverOptions = builder.Configuration
    .GetSection(ServerOptions.SectionName)
    .Get<ServerOptions>()
    ?? throw new InvalidOperationException("Missing Server configuration.");

var authOptions = builder.Configuration
    .GetSection(AuthenticationOptions.SectionName)
    .Get<AuthenticationOptions>()
    ?? throw new InvalidOperationException("Missing Authentication configuration.");

ValidateConfiguration(serverOptions, authOptions);

// Do not bind to a fixed port. Azure App Service selects and manages the port.
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = serverOptions.MaxRequestBodyBytes;
});

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.Configure<ServerOptions>(
    builder.Configuration.GetSection(ServerOptions.SectionName));
builder.Services.Configure<AuthenticationOptions>(
    builder.Configuration.GetSection(AuthenticationOptions.SectionName));

builder.Services.AddSingleton<TokenService>();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("login", context =>
    {
        var remoteIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: remoteIp,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = serverOptions.LoginRateLimitRequests,
                Window = TimeSpan.FromSeconds(
                    serverOptions.LoginRateLimitWindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType =
            "application/json; charset=utf-8";

        await context.HttpContext.Response.WriteAsJsonAsync(
            LoginResponse.Fail("Too many requests"),
            cancellationToken);
    };
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy =
        JsonNamingPolicy.CamelCase;
    options.SerializerOptions.PropertyNameCaseInsensitive = true;
    options.SerializerOptions.WriteIndented = false;
});

var app = builder.Build();

var forwardedHeadersOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto
};

// Azure App Service terminates HTTPS at its front-end proxy.
forwardedHeadersOptions.KnownNetworks.Clear();
forwardedHeadersOptions.KnownProxies.Clear();

app.UseForwardedHeaders(forwardedHeadersOptions);
app.UseRateLimiter();

app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store, no-cache";
    context.Response.Headers.Pragma = "no-cache";
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";

    await next();
});

app.MapGet("/", (HttpContext context, IHostEnvironment environment) =>
{
    var baseUrl = $"{context.Request.Scheme}://{context.Request.Host}";

    return Results.Ok(new
    {
        service = "APP BEAUTY Authentication Server",
        status = "running",
        version = "2.0.0-azure",
        environment = environment.EnvironmentName,
        loginEndpoint = $"{baseUrl}/Account/Login",
        healthEndpoint = $"{baseUrl}/health"
    });
});

app.MapGet("/health", () =>
{
    return Results.Ok(new
    {
        service = "APP BEAUTY Authentication Server",
        status = "ok",
        version = "2.0.0-azure",
        platform = "Azure App Service",
        timeUtc = DateTimeOffset.UtcNow
    });
});

app.MapPost("/Account/Login", (
    LoginRequest request,
    HttpContext httpContext,
    TokenService tokenService,
    IOptions<AuthenticationOptions> authentication,
    ILoggerFactory loggerFactory) =>
{
    var logger = loggerFactory.CreateLogger("LoginEndpoint");
    var clientIp =
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    if (string.IsNullOrWhiteSpace(request.UserName) ||
        string.IsNullOrWhiteSpace(request.Password))
    {
        logger.LogWarning(
            "Rejected empty login request from {ClientIp}",
            clientIp);

        return Results.BadRequest(
            LoginResponse.Fail("Username and password are required"));
    }

    var usernameValid = ConstantTimeComparer.Equals(
        request.UserName,
        authentication.Value.UserName);

    var passwordValid = ConstantTimeComparer.Equals(
        request.Password,
        authentication.Value.Password);

    if (!usernameValid || !passwordValid)
    {
        logger.LogWarning(
            "Authentication failed from {ClientIp} for user {UserName}",
            clientIp,
            request.UserName);

        return Results.Json(
            LoginResponse.Fail("Invalid username or password"),
            statusCode: StatusCodes.Status401Unauthorized);
    }

    var token = tokenService.CreatePermanentToken(request.UserName);

    logger.LogInformation(
        "Authentication succeeded from {ClientIp} for user {UserName}",
        clientIp,
        request.UserName);

    return Results.Ok(LoginResponse.Success(token));
})
.RequireRateLimiting("login");

app.MapFallback(() =>
{
    return Results.Json(
        LoginResponse.Fail("Endpoint not found"),
        statusCode: StatusCodes.Status404NotFound);
});

app.Run();

static void ValidateConfiguration(
    ServerOptions server,
    AuthenticationOptions authentication)
{
    if (server.MaxRequestBodyBytes < 1024)
    {
        throw new InvalidOperationException(
            "Server:MaxRequestBodyBytes is too small.");
    }

    if (server.LoginRateLimitRequests < 1)
    {
        throw new InvalidOperationException(
            "Server:LoginRateLimitRequests must be at least 1.");
    }

    if (server.LoginRateLimitWindowSeconds < 1)
    {
        throw new InvalidOperationException(
            "Server:LoginRateLimitWindowSeconds must be at least 1.");
    }

    if (string.IsNullOrWhiteSpace(authentication.UserName))
    {
        throw new InvalidOperationException(
            "Authentication:UserName is required.");
    }

    if (string.IsNullOrWhiteSpace(authentication.Password) ||
        authentication.Password.StartsWith("CHANGE_ME", StringComparison.Ordinal))
    {
        throw new InvalidOperationException(
            "Set Authentication__Password in Azure App Service.");
    }

    if (string.IsNullOrWhiteSpace(authentication.TokenSecret) ||
        authentication.TokenSecret.Length < 32 ||
        authentication.TokenSecret.StartsWith("CHANGE_ME", StringComparison.Ordinal))
    {
        throw new InvalidOperationException(
            "Set Authentication__TokenSecret to at least 32 characters.");
    }
}
