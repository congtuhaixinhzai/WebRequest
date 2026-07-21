namespace AppBeautyAuthServer.Options;

public sealed class AuthenticationOptions
{
    public const string SectionName = "Authentication";

    public string UserName { get; init; } = "Key";

    public string Password { get; init; } = "123456";

    public string TokenSecret { get; init; } =
        "CHANGE_THIS_TO_A_LONG_RANDOM_SECRET_32_CHARS_MINIMUM";
}
