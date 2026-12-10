namespace Model;

/// <summary>5 vai trò của hệ thống (trùng với bảng vai_tro).</summary>
public static class Role
{
    public const string Admin = "ADMIN";
    public const string LeTan = "LE_TAN";
    public const string BacSi = "BAC_SI";
    public const string DuocSi = "DUOC_SI";
    public const string BenhNhan = "BENH_NHAN";

    public static readonly string[] All = { Admin, LeTan, BacSi, DuocSi, BenhNhan };
}
