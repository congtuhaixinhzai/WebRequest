FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY APP_BEAUTY_AUTH_SERVER.csproj .
RUN dotnet restore APP_BEAUTY_AUTH_SERVER.csproj

COPY . .
RUN dotnet publish APP_BEAUTY_AUTH_SERVER.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://0.0.0.0:10000
EXPOSE 10000

ENTRYPOINT ["dotnet", "APP_BEAUTY_AUTH_SERVER.dll"]
