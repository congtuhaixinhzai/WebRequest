namespace AppBeautyAuthServer.Options;

public sealed class ServerOptions
{
    public const string SectionName = "Server";

    public string AdvertisedHost { get; init; } = "192.168.1.58";

    public int Port { get; init; } = 444;

    public long MaxRequestBodyBytes { get; init; } = 65_536;

    public int LoginRateLimitRequests { get; init; } = 30;

    public int LoginRateLimitWindowSeconds { get; init; } = 60;
}
