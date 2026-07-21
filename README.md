# APP BEAUTY AUTH — AZURE APP SERVICE

Bản chuyển đổi từ Windows Service sang Azure App Service.

## Chạy local

Trước khi chạy, đặt biến môi trường:

```powershell
$env:Authentication__UserName = "Key"
$env:Authentication__Password = "123456"
$env:Authentication__TokenSecret = "replace-with-a-random-secret-at-least-32-chars"
dotnet run
```

## Azure

Đọc:

```text
HUONG_DAN_AZURE_APP_SERVICE.md
```

## API

```text
GET  /health
POST /Account/Login
```
