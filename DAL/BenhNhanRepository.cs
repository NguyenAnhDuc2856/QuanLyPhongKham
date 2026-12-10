using Dapper;
using DAL.Interfaces;
using Model;
using Model.Entities;

namespace DAL;

public class BenhNhanRepository : IBenhNhanRepository
{
    private readonly IDbConnectionFactory _factory;
    public BenhNhanRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<BenhNhan?> GetByIdAsync(int id)
    {
        using var conn = _factory.Create();
        return await conn.QueryFirstOrDefaultAsync<BenhNhan>(
            "SELECT * FROM benh_nhan WHERE ma_benh_nhan = @id AND da_xoa = 0", new { id });
    }

    public async Task<BenhNhan?> GetByUserIdAsync(int maNguoiDung)
    {
        using var conn = _factory.Create();
        return await conn.QueryFirstOrDefaultAsync<BenhNhan>(
            "SELECT * FROM benh_nhan WHERE ma_nguoi_dung = @maNguoiDung AND da_xoa = 0", new { maNguoiDung });
    }

    public async Task<(List<BenhNhan> Items, int Total)> SearchAsync(PagingQuery q)
    {
        var where = "WHERE da_xoa = 0";
        if (!string.IsNullOrWhiteSpace(q.Keyword))
            where += @" AND (ho_ten LIKE @keyword OR ma_ho_so LIKE @keyword OR so_dien_thoai LIKE @keyword
                        OR so_cccd LIKE @keyword OR email LIKE @keyword)";

        var column = q.SortBy?.ToLowerInvariant() switch
        {
            "hoten" => "ho_ten",
            "ngaysinh" => "ngay_sinh",
            _ => "ngay_tao"
        };
        var direction = q.Desc ? "DESC" : "ASC";
        var param = new { keyword = $"%{q.Keyword?.Trim()}%", skip = q.Skip, take = q.Take };

        using var conn = _factory.Create();
        var total = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(1) FROM benh_nhan {where}", param);
        var items = await conn.QueryAsync<BenhNhan>(
            $@"SELECT * FROM benh_nhan {where}
               ORDER BY {column} {direction}, ma_benh_nhan
               OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY", param);

        return (items.ToList(), total);
    }
}
