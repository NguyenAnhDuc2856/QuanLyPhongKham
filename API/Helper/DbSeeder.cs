using BLL.Helper;
using Dapper;
using DAL;
using DAL.Interfaces;
using Model;
using Model.Entities;

namespace API.Helper;

/// <summary>Tạo vai trò, tài khoản admin (và tài khoản demo cho môi trường Development) nếu chưa có.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider sp, IConfiguration cfg, ILogger logger)
    {
        var factory = sp.GetRequiredService<IDbConnectionFactory>();
        var users = sp.GetRequiredService<IUserRepository>();

        var tenVaiTro = new Dictionary<string, string>
        {
            [Role.Admin] = "Quản trị viên", [Role.LeTan] = "Lễ tân", [Role.BacSi] = "Bác sĩ",
            [Role.DuocSi] = "Dược sĩ", [Role.BenhNhan] = "Bệnh nhân"
        };
        using var conn = factory.Create();
        foreach (var (ma, ten) in tenVaiTro)
            await conn.ExecuteAsync(
                @"IF NOT EXISTS (SELECT 1 FROM vai_tro WHERE ma_vai_tro = @ma)
                      INSERT INTO vai_tro (ma_vai_tro, ten_vai_tro) VALUES (@ma, @ten)", new { ma, ten });

        await AddUserAsync(users, cfg["Seed:AdminUsername"] ?? "admin", "Quản trị hệ thống",
            cfg["Seed:AdminEmail"] ?? "admin@phongkham.local", cfg["Seed:AdminPassword"] ?? "Admin@12345", Role.Admin);

        if (!cfg.GetValue<bool>("Seed:CreateDemoUsers")) return;

        var pw = cfg["Seed:DemoPassword"] ?? "Demo@12345";
        await AddUserAsync(users, "letan01", "Nguyễn Thị Lễ Tân", "letan01@phongkham.local", pw, Role.LeTan);
        await AddUserAsync(users, "bacsi01", "BS. Trần Văn Bác", "bacsi01@phongkham.local", pw, Role.BacSi,
            bacSi: new BacSi { ChuyenKhoa = "Nội tổng quát", SoChungChiHanhNghe = "CCHN-0001", PhiKham = 200000 });
        await AddUserAsync(users, "duocsi01", "DS. Lê Thị Dược", "duocsi01@phongkham.local", pw, Role.DuocSi,
            duocSi: new DuocSi { SoChungChiHanhNghe = "CCHN-D001" });
        await AddUserAsync(users, "benhnhan01", "Phạm Văn Bệnh", "benhnhan01@phongkham.local", pw, Role.BenhNhan);

        // 1 hồ sơ mẫu để thử xem / tìm kiếm bệnh nhân
        await conn.ExecuteAsync(
            @"INSERT INTO benh_nhan (ma_nguoi_dung, ma_ho_so, ho_ten, ngay_sinh, gioi_tinh, so_dien_thoai)
              SELECT u.ma_nguoi_dung, N'BN000001', u.ho_ten, '19950520', N'Nam', N'0900000001'
              FROM nguoi_dung u
              WHERE u.ten_dang_nhap = 'benhnhan01'
                AND NOT EXISTS (SELECT 1 FROM benh_nhan b WHERE b.ma_nguoi_dung = u.ma_nguoi_dung OR b.ma_ho_so = N'BN000001')");

        logger.LogInformation("Đã seed dữ liệu demo.");
    }

    private static async Task AddUserAsync(IUserRepository users, string username, string hoTen, string email,
        string password, string role, BacSi? bacSi = null, DuocSi? duocSi = null)
    {
        if (await users.UsernameExistsAsync(username)) return;

        var u = new NguoiDung
        {
            TenDangNhap = username, HoTen = hoTen, Email = email,
            MatKhauBam = PasswordHelper.Hash(password),
            BacSi = bacSi, DuocSi = duocSi
        };
        u.VaiTros.Add(new NguoiDungVaiTro { MaVaiTro = role });
        await users.AddAsync(u);
    }
}
