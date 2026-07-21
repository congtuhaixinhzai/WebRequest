namespace AppBeautyAuthServer.Models;

public sealed record LoginRequest(
    string UserName,
    string Password);
