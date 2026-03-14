# Deploy STOMS.BE lên Render

## 1. Không lộ key

- **Đã làm:** Toàn bộ secret đã bỏ khỏi repo (trong `appsettings.Development.json` chỉ còn placeholder).
- **Local:** Dùng **User Secrets** hoặc file `appsettings.Development.local.json` (đã gitignore) để cấu hình key khi dev. File local không được commit.
- **Render:** Cấu hình toàn bộ secret qua **Environment** trong dashboard Render (xem mục 3).

## 2. CORS

- Backend đọc danh sách origin từ config/env.
- Trên Render cần set **một** trong hai:
  - **Env:** `Cors__AllowedOrigins` = `https://your-frontend.onrender.com` (nhiều origin cách nhau bằng `;`).
  - **Hoặc** trong appsettings chỉnh `Cors:AllowedOrigins` (thường dùng env trên Render).

## 3. Biến môi trường cần set trên Render

Trong **Dashboard Render → Service → Environment**, thêm:

| Key | Mô tả | Ví dụ (không dùng thật) |
|-----|--------|---------------------------|
| `ConnectionStrings__DefaultConnection` | Chuỗi kết nối PostgreSQL | `Host=...;Port=5432;Database=STOMS;Username=...;Password=...` |
| `Jwt__Key` | Secret key JWT (≥ 32 ký tự) | `your-super-secret-key-min-32-chars` |
| `Jwt__Issuer` | Issuer JWT | `STOMSBE` |
| `Jwt__Audience` | Audience JWT | `STOMCLIENT` |
| `BrevoSettings__ApiKey` | API key Brevo (email) | `xkeysib-...` |
| `BrevoSettings__FromEmail` | Email gửi đi | `your@email.com` |
| `BrevoSettings__FromName` | Tên hiển thị | `STOMS` |
| `CloudinarySettings__CloudName` | Cloud name Cloudinary | `xxx` |
| `CloudinarySettings__ApiKey` | API Key Cloudinary | `xxx` |
| `CloudinarySettings__ApiSecret` | API Secret Cloudinary | `xxx` |
| `Cors__AllowedOrigins` | Origin frontend (cách nhau bằng `;`) | `https://stoms-fe.onrender.com` |

**Lưu ý:** ASP.NET Core dùng `__` (hai gạch dưới) thay cho `:` trong config khi set env (ví dụ `Jwt:Key` → `Jwt__Key`).

## 4. Render: Build & Start

- **Root Directory:** Nếu repo là cả solution, set `STOMS.BE` (hoặc thư mục chứa `.sln` và `STOMS.API`).
- **Build Command:**
  ```bash
  dotnet publish STOMS.API/STOMS.API.csproj -c Release -o out
  ```
- **Start Command:**
  ```bash
  ./out/STOMS.API
  ```
- **Port:** Ứng dụng đã cấu hình lắng nghe port **8080** (Render dùng port này).

(Needs: Render PostgreSQL add-on hoặc external Postgres; sau đó điền `ConnectionStrings__DefaultConnection`.)

## 5. CI/CD

- **CD (deploy):** Render tự deploy khi bạn push lên branch đã kết nối (ví dụ `main`). Không cần cấu hình thêm.
- **CI (build/test trước khi deploy):** Tùy chọn — có thể thêm GitHub Actions để chạy `dotnet build` (và test nếu có) trên mỗi push/PR; deploy vẫn do Render kéo code và chạy build/start như trên.

## 6. Local dev sau khi bỏ key khỏi repo

- **Cách 1 – User Secrets (khuyến nghị):**
  ```bash
  cd STOMS.BE/STOMS.API
  dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;..."
  dotnet user-secrets set "Jwt:Key" "your-dev-jwt-key-min-32-chars"
  # ... set tương tự BrevoSettings, CloudinarySettings
  ```
- **Cách 2:** Tạo file `STOMS.API/appsettings.Development.local.json` (đã gitignore), copy nội dung cần từ appsettings.Development cũ và điền giá trị thật. File này không được commit.
