namespace Model;

/// <summary>Tham số tìm kiếm / sắp xếp / phân trang dùng chung.</summary>
public class PagingQuery
{
    public string? Keyword { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SortBy { get; set; }
    public bool Desc { get; set; }

    public int Take => Math.Clamp(PageSize, 1, 100);
    public int Skip => (Math.Max(Page, 1) - 1) * Take;
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}
