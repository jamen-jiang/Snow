using System.ComponentModel.DataAnnotations;
using Snow.Application.Dtos;

namespace Snow.Sample.Web.Books;

/// <summary>
/// 书籍输出 DTO: 带创建/更新审计字段, 与 <see cref="Book"/> 的审计基类对齐
/// </summary>
public class BookDto : AuditedEntityDto
{
    /// <summary>
    /// 书名
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 作者
    /// </summary>
    public string Author { get; set; } = string.Empty;

    /// <summary>
    /// 单价
    /// </summary>
    public decimal Price { get; set; }

    /// <summary>
    /// 库存
    /// </summary>
    public int Stock { get; set; }
}

/// <summary>
/// 新建书籍入参
/// </summary>
public class CreateBookDto
{
    /// <summary>
    /// 书名
    /// </summary>
    [Required]
    [StringLength(128)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 作者
    /// </summary>
    [Required]
    [StringLength(64)]
    public string Author { get; set; } = string.Empty;

    /// <summary>
    /// 单价
    /// </summary>
    [Range(0, 1_000_000)]
    public decimal Price { get; set; }

    /// <summary>
    /// 库存
    /// </summary>
    [Range(0, 1_000_000)]
    public int Stock { get; set; }
}

/// <summary>
/// 修改书籍入参
/// </summary>
public class UpdateBookDto : CreateBookDto
{
}

/// <summary>
/// 列表查询入参: 继承 <see cref="PagedAndSortedResultRequestDto"/> 即获得 PageIndex / PageSize / Sorting
/// </summary>
public class GetBooksInput : PagedAndSortedResultRequestDto
{
    /// <summary>
    /// 书名关键字(模糊匹配), 为空表示不过滤
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// 作者(精确匹配), 为空表示不过滤
    /// </summary>
    public string? Author { get; set; }
}
