# Hệ thống Quản lý Sinh viên (Student Information Management System - SIMS)

Dự án này là hệ thống quản lý sinh viên được xây dựng dựa trên kiến trúc **Clean Architecture** sử dụng ASP.NET Core MVC 8, Entity Framework Core và SQL Server.

## 🛠 Yêu cầu hệ thống (Prerequisites)
Để có thể chạy được mã nguồn này trên máy tính cá nhân, bạn cần cài đặt các phần mềm sau:
1. **.NET 8 SDK**: Bắt buộc phải có để biên dịch mã nguồn C# (Tải tại [dotnet.microsoft.com](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)).
2. **SQL Server**: Phiên bản SQL Server Developer/Express Edition. Hoặc dùng LocalDB.
3. **Visual Studio 2022** (Khuyên dùng) hoặc **Visual Studio Code**.

---

## 🚀 Hướng dẫn Cài đặt & Chạy dự án (Setup Guide)

### Bước 1: Cấu hình chuỗi kết nối Database (Connection String)
Khi copy dự án sang máy mới, môi trường SQL Server của mỗi người sẽ khác nhau. Bạn cần mở file cấu hình để sửa lại:
1. Mở file `SIMS.Web/appsettings.json`.
2. Tìm đến phần `"ConnectionStrings": { "DefaultConnection": "..." }`.
3. Thay đổi thông tin đăng nhập SQL Server cho khớp với máy của bạn.
   - *Ví dụ:* Nếu dùng tài khoản sa: `Server=.;Database=SIMSDb;User Id=sa;Password=Mật_khẩu_của_bạn;TrustServerCertificate=True;`
   - *Ví dụ:* Nếu dùng Windows Authentication (LocalDB): `Server=(localdb)\\mssqllocaldb;Database=SIMSDb;Trusted_Connection=True;MultipleActiveResultSets=true`

### Bước 2: Build & Chạy dự án (Tạo Database tự động)
SIMS áp dụng EF Core migrations và tạo các vai trò còn thiếu khi khởi động. Chỉ khi chạy ở môi trường **Development** với cơ sở dữ liệu trống, SIMS mới tạo bộ dữ liệu mẫu. Khởi động lại ứng dụng sẽ giữ nguyên các đăng ký đã hủy và điểm đã nhập. Khi không thể khởi tạo cơ sở dữ liệu, ứng dụng dừng và ghi nguyên nhân vào nhật ký.

**Cách chạy bằng Visual Studio 2022:**
1. Mở file `SIMS.sln`.
2. Click chuột phải vào project **SIMS.Web** trong Solution Explorer -> Chọn **Set as Startup Project**.
3. Bấm nút **Start (mũi tên xanh - Phím F5)** để chạy.
4. Lần chạy đầu với cấu hình Development và cơ sở dữ liệu trống sẽ tạo 10 sinh viên mẫu.

**Cách chạy bằng Terminal/CMD:**
```bash
dotnet build SIMS.sln
dotnet test SIMS.sln --no-build
dotnet run --project SIMS.Web --launch-profile http
```
Sau đó mở trình duyệt và truy cập vào `http://localhost:5187` (hoặc cổng mà console thông báo). Có thể dùng profile `https` khi đã cài chứng chỉ phát triển.

Để chạy thử trong PowerShell với LocalDB riêng, đặt biến sau trong phiên hiện tại trước khi chạy ứng dụng. Chọn tên cơ sở dữ liệu mới khi cần bộ dữ liệu mẫu độc lập.

```powershell
$env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\MSSQLLocalDB;Database=SIMS_Dev;Trusted_Connection=True;TrustServerCertificate=True'
```

### Cấu hình môi trường vận hành

- Dùng cơ sở dữ liệu riêng và đặt môi trường `Production`. Khi chưa có người dùng, cung cấp hai biến môi trường `InitialAdmin__Email` và `InitialAdmin__Password` qua hệ thống quản lý bí mật để tạo quản trị viên đầu tiên. Gỡ hai biến sau khi khởi tạo. Việc đặt lại hai biến không thay đổi tài khoản đã có.
- SIMS không tự xóa hoặc đổi mật khẩu tài khoản mẫu trong cơ sở dữ liệu cũ. Hãy rà soát các tài khoản này trước khi đưa vào sử dụng.
- Người dùng đăng nhập có thể chọn **Đổi mật khẩu** và nhập mật khẩu hiện tại. Chỉ ở Development trên máy cục bộ, trang quên mật khẩu mới hiển thị liên kết thử nghiệm. Dự án chưa tích hợp dịch vụ gửi email khôi phục.
- Nút Google chỉ hiện khi đã cung cấp `Authentication__Google__ClientId` và `Authentication__Google__ClientSecret`. Email phải khớp với tài khoản SIMS đang hoạt động.

---

## 🔑 Thông tin các Tài khoản mẫu (Test Accounts)

Các tài khoản dưới đây chỉ dùng với bộ dữ liệu mẫu Development.

| Vai trò (Role) | Email Đăng nhập | Mật khẩu | Chức năng chính |
| :--- | :--- | :--- | :--- |
| **Administrator** | `admin@sims.com` | `Admin@123` | Quản lý User, Sinh viên, Khóa học (CRUD) |
| **Faculty (Giảng viên)** | `faculty@sims.com` | `Faculty@123` | Xem lớp phụ trách, Nhập điểm sinh viên |
| **Student (Sinh viên)** | `student@sims.com` | `Student@123` | Student Portal, Đăng ký môn, Xem điểm (CPA) |

*(Ngoài ra còn có các tài khoản sinh viên khác như `se11111@sims.com`, `ba55555@sims.com`,... với chung mật khẩu `Student@123` để bạn test).*

### Quy tắc đang áp dụng

- Khi tạo sinh viên, quản trị viên nhập mật khẩu ban đầu. Email có dạng `<mã sinh viên viết thường>@sims.com`. Hệ thống chặn xóa hồ sơ đã có lịch sử học tập hoặc dùng chung tài khoản.
- Điểm học phần nằm trong khoảng 0–10. Điểm từ 5 trở lên được tính là đạt môn tiên quyết. Sinh viên chỉ có thể hủy đăng ký ở học kỳ đang mở khi môn chưa có điểm. Điểm 0 là điểm đã nhập.
- GPA của từng học kỳ và CPA toàn khóa là trung bình cộng của các điểm đã nhập theo thang 10. Các lượt học có trọng số bằng nhau. Học phần chưa có điểm không tham gia tính trung bình.

---

## 📂 Cấu trúc mã nguồn (Clean Architecture)
Khi làm việc với dự án, bạn cần hiểu cấu trúc thư mục để sửa code đúng chỗ:
- **`SIMS.Domain`**: Chứa các Models/Entities lõi (Sinh viên, Lớp học, Điểm...) và các Interfaces. Không phụ thuộc vào thư viện ngoài.
- **`SIMS.Application`**: Chứa các DTOs (Data Transfer Objects) và Services (Business Logic) như `StudentService`, `FacultyService`.
- **`SIMS.Infrastructure`**: (Nếu có) Chứa các cấu hình gửi Email, kết nối hệ thống ngoài.
- **`SIMS.Persistence`**: Chứa `ApplicationDbContext`, cấu hình Entity Framework (Migrations) và cụ thể hóa Repository Pattern (GenericRepository, UnitOfWork).
- **`SIMS.Web`**: Là UI layer (ASP.NET Core MVC), chứa Controllers, Views (Razor), wwwroot (css, js) và cấu hình Program.cs.
