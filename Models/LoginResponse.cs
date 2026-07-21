namespace AppBeautyAuthServer.Models;

public sealed record LoginResponse(
    bool Result,
    LoginData Data)
{
    public static LoginResponse Success(string token) =>
        new(
            true,
            new LoginData(
                Success: true,
                Error: string.Empty,
                Token: token));

    public static LoginResponse Fail(string error) =>
        new(
            false,
            new LoginData(
                Success: false,
                Error: error,
                Token: string.Empty));
}

public sealed record LoginData(
    bool Success,
    string Error,
    string Token);
