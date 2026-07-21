using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AppBeautyAuthServer.Options;
using Microsoft.Extensions.Options;

namespace AppBeautyAuthServer.Services;

public sealed class TokenService
{
    private readonly AuthenticationOptions _options;

    public TokenService(IOptions<AuthenticationOptions> options)
    {
        _options = options.Value;
    }

    public string CreatePermanentToken(string username)
    {
        var payload = new PermanentTokenPayload(
            Subject: username,
            IssuedAtUnix: DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Service: "APP_BEAUTY_AUTH",
            Permanent: true);

        var payloadJson = JsonSerializer.Serialize(payload);
        var payloadEncoded = Base64UrlEncode(
            Encoding.UTF8.GetBytes(payloadJson));

        using var hmac = new HMACSHA256(
            Encoding.UTF8.GetBytes(_options.TokenSecret));

        var signature = hmac.ComputeHash(
            Encoding.ASCII.GetBytes(payloadEncoded));

        return $"{payloadEncoded}.{Base64UrlEncode(signature)}";
    }

    private static string Base64UrlEncode(byte[] data)
    {
        return Convert
            .ToBase64String(data)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private sealed record PermanentTokenPayload(
        string Subject,
        long IssuedAtUnix,
        string Service,
        bool Permanent);
}
