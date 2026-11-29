using Microsoft.EntityFrameworkCore;
using Snow.EntityFrameworkCore;

namespace Snow.Sample.Web.Books;

/// <summary>
/// 示例 DbContext。
/// <para>1) 继承 <see cref="SnowDbContext"/>: 审计字段、软删除过滤、领域事件派发、并发异常翻译全部自动生效;</para>
/// <para>2) <see cref="ConnectionStringNameAttribute"/> 指定读哪个连接串 —— 这里显式指向 <c>ConnectionStrings:Default</c>
/// (示例里是 SQL Server); 不标的话按类名去掉 DbContext 后缀推成 <c>ConnectionStrings:Book</c>, 找不到再回落到 Default;</para>
/// <para>3) 每个 <c>DbSet&lt;T&gt;</c> 公共属性都会被框架登记成一对 <c>IRepository&lt;T&gt;</c> → <c>EfCoreRepository&lt;BookDbContext, T&gt;</c>,
/// 所以业务代码不写仓储实现也能直接注入 <c>IRepository&lt;Book&gt;</c>;</para>
/// <para>4) 表名、长度、索引这些约定写在 <see cref="ConfigureByConvention"/> 里, 与框架的审计/软删除约定叠加。</para>
/// </summary>
[ConnectionStringName("Default")]
public sealed class BookDbContext : SnowDbContext
{
    /// <summary>
    /// 构造器: 选项由框架的 <c>DbContextOptionsFactory</c> 产出后注入, 不要在业务代码里 new 上下文
    /// </summary>
    /// <param name="options">EF Core 选项</param>
    public BookDbContext(DbContextOptions<BookDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// 书籍表
    /// </summary>
    public DbSet<Book> Books { get; set; } = null!;

    /// <inheritdoc />
    protected override void ConfigureByConvention(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        _ = modelBuilder.Entity<Book>(builder =>
        {
            _ = builder.ToTable("Books");
            _ = builder.Property(book => book.Name).HasMaxLength(128).IsRequired();
            _ = builder.Property(book => book.Author).HasMaxLength(64).IsRequired();
            // 单价用 decimal: SQL Server 默认是 decimal(18, 2), 显式写出来避免依赖提供程序默认值。
            _ = builder.Property(book => book.Price).HasPrecision(18, 2);
            _ = builder.HasIndex(book => book.Name);
        });
    }
}
