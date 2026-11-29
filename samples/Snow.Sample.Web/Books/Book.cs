using Snow.Domain.Entities.Auditing;

namespace Snow.Sample.Web.Books;

/// <summary>
/// 示例聚合根: 一本书。
/// <para>继承 <see cref="AuditedAggregateRoot"/> 即同时具备创建审计、更新审计、软删除三套字段,
/// 这些字段由 <c>SnowDbContext</c> 在 <c>SaveChanges</c> 前自动填充, 业务代码不用管。</para>
/// <para>属性一律 <c>private set</c> + 语义方法(Change), 保证状态只能从实体自己的方法改。</para>
/// </summary>
public sealed class Book : AuditedAggregateRoot
{
    /// <summary>
    /// 书名
    /// </summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>
    /// 作者
    /// </summary>
    public string Author { get; private set; } = string.Empty;

    /// <summary>
    /// 单价
    /// </summary>
    public decimal Price { get; private set; }

    /// <summary>
    /// 库存
    /// </summary>
    public int Stock { get; private set; }

    /// <summary>
    /// 供 EF Core 物化使用的无参构造器(不需要 public, EF Core 会用它)
    /// </summary>
    private Book()
    {
    }

    /// <summary>
    /// 创建一本书
    /// </summary>
    /// <param name="name">书名</param>
    /// <param name="author">作者</param>
    /// <param name="price">单价</param>
    /// <param name="stock">库存</param>
    public Book(string name, string author, decimal price, int stock)
    {
        Change(name, author, price, stock);
    }

    /// <summary>
    /// 改书名/作者/单价/库存
    /// </summary>
    /// <param name="name">书名</param>
    /// <param name="author">作者</param>
    /// <param name="price">单价</param>
    /// <param name="stock">库存</param>
    public void Change(string name, string author, decimal price, int stock)
    {
        Name = name;
        Author = author;
        Price = price;
        Stock = stock;
    }
}
