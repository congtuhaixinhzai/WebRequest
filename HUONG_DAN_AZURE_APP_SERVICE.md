# HƯỚNG DẪN DEPLOY AZURE APP SERVICE

## Dự án này khác bản Windows Service

Bản Azure không sử dụng:

- Windows Service
- Cổng TCP 444
- Firewall rule
- `BAT_SERVER.bat`
- `TAT_TOAN_BO.bat`
- IP LAN `192.168.1.58`

Azure tự vận hành ứng dụng và cấp HTTPS:

```text
https://TEN-APP.azurewebsites.net
```

API đăng nhập:

```text
POST https://TEN-APP.azurewebsites.net/Account/Login
```

## 1. Tạo Azure App Service

Trong Azure Portal:

1. Chọn **Create a resource**.
2. Chọn **Web App**.
3. Publish: **Code**.
4. Runtime stack: **.NET 10 (LTS)**.
5. Operating System: **Linux** hoặc **Windows**.
6. Chọn region gần người dùng.
7. Chọn App Service Plan phù hợp.
8. Đặt tên app, ví dụ:

```text
app-beauty-auth
```

Địa chỉ dự kiến:

```text
https://app-beauty-auth.azurewebsites.net
```

Tên App Service phải là tên chưa có người sử dụng.

## 2. Thiết lập biến bí mật

Azure Portal → App Service → **Settings** → **Environment variables**.

Thêm:

```text
Authentication__UserName
Authentication__Password
Authentication__TokenSecret
ASPNETCORE_ENVIRONMENT
```

Giá trị ví dụ:

```text
Authentication__UserName = Key
Authentication__Password = mật_khẩu_thật
Authentication__TokenSecret = chuỗi_ngẫu_nhiên_tối_thiểu_32_ký_tự
ASPNETCORE_ENVIRONMENT = Production
```

Có thể thêm:

```text
Server__LoginRateLimitRequests = 30
Server__LoginRateLimitWindowSeconds = 60
Server__MaxRequestBodyBytes = 65536
```

Nhấn **Apply**. Azure sẽ tự restart ứng dụng.

Không đưa mật khẩu và TokenSecret thật vào GitHub.

## 3. Deploy trực tiếp bằng Deployment Center

Azure Portal → App Service → **Deployment Center**:

1. Source: GitHub.
2. Đăng nhập GitHub.
3. Chọn Organization.
4. Chọn Repository.
5. Chọn branch `main`.
6. Save.

Azure có thể tự tạo GitHub Actions workflow. Dự án này cũng đã có sẵn:

```text
.github/workflows/azure-deploy.yml
```

## 4. Sửa GitHub Actions có sẵn

Mở:

```text
.github/workflows/azure-deploy.yml
```

Đổi:

```yaml
AZURE_WEBAPP_NAME: REPLACE_WITH_YOUR_AZURE_APP_NAME
```

thành đúng tên App Service, ví dụ:

```yaml
AZURE_WEBAPP_NAME: app-beauty-auth
```

## 5. Thêm Publish Profile vào GitHub

Trong Azure Portal:

1. Mở App Service.
2. Trang Overview.
3. Chọn **Download publish profile**.
4. Mở file tải về bằng Notepad và copy toàn bộ nội dung.

Trong GitHub:

1. Repository → Settings.
2. Secrets and variables → Actions.
3. New repository secret.
4. Name:

```text
AZURE_WEBAPP_PUBLISH_PROFILE
```

5. Value: dán toàn bộ nội dung publish profile.
6. Save.

Publish profile là dữ liệu bí mật. Không commit file đó vào GitHub.

## 6. Đẩy source lên GitHub

Trong thư mục dự án:

```powershell
git init
git add .
git commit -m "Azure App Service version"
git branch -M main
git remote add origin URL_REPOSITORY_GITHUB
git push -u origin main
```

GitHub Actions sẽ tự build và deploy.

## 7. Kiểm tra

Health:

```powershell
Invoke-RestMethod https://TEN-APP.azurewebsites.net/health
```

Login:

```powershell
.\scripts\test_azure_api.ps1 `
  -BaseUrl "https://TEN-APP.azurewebsites.net" `
  -UserName "Key" `
  -Password "MẬT_KHẨU_THẬT"
```

Kết quả login đúng:

```json
{
  "result": true,
  "data": {
    "success": true,
    "error": "",
    "token": "..."
  }
}
```

## 8. Xem log

Azure Portal → App Service:

```text
Monitoring → Log stream
```

Có thể bật Application Logging trong:

```text
Monitoring → App Service logs
```

## 9. Bật/tắt ứng dụng

Azure Portal → App Service → Overview:

```text
Start
Stop
Restart
```

Không còn dùng file BAT bật/tắt như bản Windows Service.

## 10. Lưu ý về gói Azure

Gói miễn phí hoặc giá thấp có thể:

- ngủ khi không có truy cập;
- khởi động chậm ở request đầu tiên;
- có giới hạn CPU, RAM và thời gian sử dụng.

Dùng gói có **Always On** khi cần API phản hồi liên tục.

## 11. Token

Token vẫn dùng HMAC-SHA256 và không chứa thời hạn hết hạn.

Đổi `Authentication__TokenSecret` sẽ làm token cũ không còn xác thực được.
