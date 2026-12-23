# Phòng khám – Web API (.NET 9, mô hình phân lớp)

```
PhongKham.sln
├── API    : Controllers, Program.cs (JWT, Swagger, Serilog), Middleware lỗi, CurrentUser, DbSeeder
├── BLL    : Interfaces/IXBusiness + XBusiness (nghiệp vụ, audit log, JWT), Exceptions
├── DAL    : Dapper + SQL thuần: Interfaces/IXRepository + XRepository, Helper/SqlConnectionFactory
└── Model  : Entities/, DTO (XxxModel), ResponseModel, Role, Settings
```
Luồng: `Controller → IXBusiness → IXRepository → Dapper (SQL) → SQL Server`.

DAL dùng **Dapper**, không dùng Entity Framework (theo yêu cầu giảng viên). Cột `snake_case` tự map sang property PascalCase (`DefaultTypeMap.MatchNamesWithUnderscores`); phân trang bằng `OFFSET/FETCH`; sắp xếp chỉ nhận cột trong danh sách cho phép; chống ghi đè hồ sơ bệnh nhân bằng `WHERE row_version = @Expected`.

## Chạy
1. Chạy file SQL tạo CSDL `PhongKham` (đã có).
2. Sửa `API/appsettings.json` → `ConnectionStrings:PhongKham`, đổi `Jwt:Key` (≥ 32 ký tự).
3. Set `API` làm Startup Project → F5 (Swagger: `/swagger`, health: `/health`).
4. Lần chạy đầu tự tạo `admin / Admin@12345`; môi trường Development tạo thêm
   `letan01`, `bacsi01`, `duocsi01`, `benhnhan01` (mật khẩu `Demo@12345`).
5. Postman: import `Postman/PhongKham.postman_collection.json`, chỉnh `base_url`, chạy thư mục 1 → 6.

## Phân quyền
| Chức năng | ADMIN | LE_TAN | BAC_SI | DUOC_SI | BENH_NHAN |
|---|:-:|:-:|:-:|:-:|:-:|
| /api/users (CRUD tài khoản) | ✔ | | | | |
| /api/benh-nhan  GET (danh sách) | ✔ | ✔ | ✔ | ✔ | |
| /api/benh-nhan/{id} GET | ✔ | ✔ | ✔ | ✔ | chỉ hồ sơ của mình |
| /api/benh-nhan POST | ✔ | ✔ | | | |
| /api/benh-nhan PUT | ✔ | ✔ | ✔ | | |
| /api/benh-nhan DELETE (xóa mềm) | ✔ | | | | |
| /api/bac-si GET | ✔ | ✔ | ✔ | ✔ | ✔ |
| /api/bac-si PUT | ✔ | | | | |
| /api/audit-logs | ✔ | | | | |
