using BLL.Helper;
using Dapper;
using DAL.Helper;
using DAL.Interfaces;
using Model;
using Model.Entities;

namespace API.Helper;

/// <summary>Tạo tài khoản admin (và tài khoản demo cho môi trường Development) nếu chưa có.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider sp, IConfiguration cfg, ILogger logger)
    {
        var factory = sp.GetRequiredService<IDbConnectionFactory>();
        var users = sp.GetRequiredService<IUserRepository>();
        var benhNhans = sp.GetRequiredService<IBenhNhanRepository>();

        try { await using var probe = await factory.OpenAsync(); }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không kết nối được CSDL - bỏ qua seed.");
            return;
        }

        // Bảng vai_tro (script SQL đã chèn sẵn; đây chỉ bổ sung nếu thiếu)
        var tenVaiTro = new Dictionary<string, string>
        {
            [Role.Admin] = "Quản trị viên", [Role.LeTan] = "Lễ tân", [Role.BacSi] = "Bác sĩ",
            [Role.DuocSi] = "Dược sĩ", [Role.BenhNhan] = "Bệnh nhân"
        };
        await using (var conn = await factory.OpenAsync())
            foreach (var (ma, ten) in tenVaiTro)
                await conn.ExecuteAsync(
                    "IF NOT EXISTS (SELECT 1 FROM dbo.vai_tro WHERE ma_vai_tro = @ma) INSERT INTO dbo.vai_tro (ma_vai_tro, ten_vai_tro) VALUES (@ma, @ten)",
                    new { ma, ten });

        var adminName = cfg["Seed:AdminUsername"] ?? "admin";
        if (!await users.UsernameExistsAsync(adminName))
        {
            await Create(users, adminName, "Quản trị hệ thống", cfg["Seed:AdminEmail"] ?? "admin@phongkham.local",
                cfg["Seed:AdminPassword"] ?? "Admin@12345", Role.Admin);
            logger.LogInformation("Đã tạo tài khoản admin '{User}'.", adminName);
        }

        if (!cfg.GetValue<bool>("Seed:CreateDemoUsers")) return;
        var pw = cfg["Seed:DemoPassword"] ?? "Demo@12345";

        if (!await users.UsernameExistsAsync("letan01"))
            await Create(users, "letan01", "Nguyễn Thị Lễ Tân", "letan01@phongkham.local", pw, Role.LeTan);

        if (!await users.UsernameExistsAsync("bacsi01"))
            await Create(users, "bacsi01", "BS. Trần Văn Bác", "bacsi01@phongkham.local", pw, Role.BacSi,
                u => u.BacSi = new BacSi { ChuyenKhoa = "Nội tổng quát", SoChungChiHanhNghe = "CCHN-0001", PhiKham = 200000 });

        if (!await users.UsernameExistsAsync("duocsi01"))
            await Create(users, "duocsi01", "DS. Lê Thị Dược", "duocsi01@phongkham.local", pw, Role.DuocSi,
                u => u.DuocSi = new DuocSi { SoChungChiHanhNghe = "CCHN-D001" });

        if (!await users.UsernameExistsAsync("benhnhan01"))
        {
            var u = await Create(users, "benhnhan01", "Phạm Văn Bệnh", "benhnhan01@phongkham.local", pw, Role.BenhNhan);
            await benhNhans.AddAsync(new BenhNhan
            {
                MaNguoiDung = u.MaNguoiDung, HoTen = u.HoTen, NgaySinh = new DateOnly(1995, 5, 20),
                GioiTinh = "Nam", SoDienThoai = "0900000001"
            });
        }
        logger.LogInformation("Đã seed tài khoản demo (mật khẩu: {Pw}).", pw);
    }

    private static async Task<NguoiDung> Create(IUserRepository users, string username, string hoTen, string email,
        string password, string role, Action<NguoiDung>? configure = null)
    {
        var u = new NguoiDung { TenDangNhap = username, HoTen = hoTen, Email = email, MatKhauBam = PasswordHelper.Hash(password) };
        u.VaiTros.Add(new NguoiDungVaiTro { MaVaiTro = role });
        configure?.Invoke(u);
        await users.AddAsync(u);
        return u;
    }
}
