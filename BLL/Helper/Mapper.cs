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
        NgayTao = b.NgayTao,
        NgayCapNhat = b.NgayCapNhat,
        RowVersion = Convert.ToBase64String(b.RowVersion)
    };
}
