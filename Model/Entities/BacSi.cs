namespace Model.Entities;

public class BacSi
{
    public int MaBacSi { get; set; }
    public int MaNguoiDung { get; set; }
    public string ChuyenKhoa { get; set; } = "";
    public string? SoChungChiHanhNghe { get; set; }
    public decimal PhiKham { get; set; }
    public bool DangHoatDong { get; set; } = true;

    public NguoiDung? NguoiDung { get; set; }
}

public class DuocSi
{
    public int MaDuocSi { get; set; }
    public int MaNguoiDung { get; set; }
    public string? SoChungChiHanhNghe { get; set; }
    public bool DangHoatDong { get; set; } = true;

    public NguoiDung? NguoiDung { get; set; }
}
