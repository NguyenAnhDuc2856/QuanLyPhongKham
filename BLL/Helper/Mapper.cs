using Model;
using Model.Entities;

namespace BLL.Helper;

internal static class Mapper
{
    public static UserModel ToModel(this NguoiDung u) => new()
    {
        MaNguoiDung = u.MaNguoiDung,
        TenDangNhap = u.TenDangNhap,
        HoTen = u.HoTen,
        Email = u.Email,
        SoDienThoai = u.SoDienThoai,
        DangHoatDong = u.DangHoatDong,
        VaiTros = u.VaiTros.Select(v => v.MaVaiTro).OrderBy(x => x).ToList(),
        MaBacSi = u.BacSi?.MaBacSi,
        MaDuocSi = u.DuocSi?.MaDuocSi,
        NgayTao = u.NgayTao
    };

    public static BenhNhanModel ToModel(this BenhNhan b) => new()
    {
        MaBenhNhan = b.MaBenhNhan,
        MaNguoiDung = b.MaNguoiDung,
        MaHoSo = b.MaHoSo,
        HoTen = b.HoTen,
        NgaySinh = b.NgaySinh,
        GioiTinh = b.GioiTinh,
        SoDienThoai = b.SoDienThoai,
        Email = b.Email,
        DiaChi = b.DiaChi,
        SoCccd = b.SoCccd,
        SoTheBaoHiem = b.SoTheBaoHiem,
        NhomMau = b.NhomMau,
        TienSuBenh = b.TienSuBenh,
        DiUng = b.DiUng,
        BenhManTinh = b.BenhManTinh,
        NgayTao = b.NgayTao,
        NgayCapNhat = b.NgayCapNhat,
        RowVersion = Convert.ToBase64String(b.RowVersion)
    };

    public static BacSiModel ToModel(this BacSi b) => new()
    {
        MaBacSi = b.MaBacSi,
        MaNguoiDung = b.MaNguoiDung,
        HoTen = b.NguoiDung?.HoTen ?? "",
        Email = b.NguoiDung?.Email ?? "",
        SoDienThoai = b.NguoiDung?.SoDienThoai,
        ChuyenKhoa = b.ChuyenKhoa,
        SoChungChiHanhNghe = b.SoChungChiHanhNghe,
        PhiKham = b.PhiKham,
        DangHoatDong = b.DangHoatDong
    };

    public static AuditLogModel ToModel(this NhatKyHoatDong n) => new()
    {
        MaNhatKy = n.MaNhatKy,
        MaNguoiDung = n.MaNguoiDung,
        HanhDong = n.HanhDong,
        DoiTuong = n.DoiTuong,
        MaDoiTuong = n.MaDoiTuong,
        MaBenhNhan = n.MaBenhNhan,
        DuLieuTruoc = n.DuLieuTruoc,
        DuLieuSau = n.DuLieuSau,
        DiaChiIp = n.DiaChiIp,
        MaTheoDoi = n.MaTheoDoi,
        XayRaLuc = n.XayRaLuc
    };
}
