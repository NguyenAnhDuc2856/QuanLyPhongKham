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

## Phân hệ lịch hẹn (3.1 – 3.5)
**Trước khi chạy:** chạy `SQL/02_lich_hen.sql` (bảng lịch sử + trigger).

| API | Quyền |
|---|---|
| GET /api/bac-si/{id}/lich-lam-viec, lich-nghi, khung-gio?ngay= | đã đăng nhập |
| POST/PUT/DELETE lich-lam-viec, lich-nghi | ADMIN |
| GET /api/lich-hen, /{id}, /{id}/lich-su, /{id}/nhac-lich | ADMIN, LE_TAN: tất cả; BAC_SI, BENH_NHAN: của mình |
| POST /api/lich-hen, PUT /{id}/doi-lich, POST /{id}/huy | ADMIN, LE_TAN, BENH_NHAN (của mình) |
| POST /{id}/xac-nhan, check-in, vang-mat, nhac-lich/chay | ADMIN, LE_TAN |

Vòng đời: `CHO_XAC_NHAN → DA_XAC_NHAN → DA_DEN → DANG_KHAM → HOAN_THANH`; hủy từ CHO/DA_XAC_NHAN;
vắng mặt từ DA_XAC_NHAN; đổi lịch đưa về CHO_XAC_NHAN.

- Giờ hẹn là giờ Việt Nam, không kèm `Z`. `thuTrongTuan`: 1 = Thứ Hai ... 7 = Chủ nhật.
- `LichHen:KiemTraThoiDiem` đang **tắt ở Development** để test check-in/vắng mặt với lịch tương lai.
- Email/SMS được giả lập (xem log); người nhận chứa `fail` sẽ lỗi, thử 3 lần rồi `THAT_BAI`.
- Postman: chạy thư mục **1** (đăng nhập) rồi thư mục **7**, theo thứ tự.

## Phân hệ hồ sơ & khám bệnh (4.1 – 4.5)
Chạy `SQL/03_kham_benh.sql` sau file 02 (bắt buộc, kể cả để API bệnh nhân hoạt động).

Luồng: check-in → `POST /api/luot-kham` (DANG_KHAM) → chỉ định / kết quả → `hoan-thanh` (khóa, HOAN_THANH) → `mo-lai` (có lý do).

| Vai trò | Nội dung chuyên môn |
|---|---|
| BAC_SI | xem tất cả; chỉ bác sĩ phụ trách được sửa lượt khám, chỉ định |
| BENH_NHAN | của mình, chỉ lượt đã hoàn thành |
| DUOC_SI | chẩn đoán, mã ICD, hướng điều trị, dị ứng, bệnh mạn tính |
| LE_TAN, ADMIN | chỉ thông tin hành chính; ADMIN được mở lại lượt khám |

Postman: chạy thư mục **1** rồi thư mục **8**.
