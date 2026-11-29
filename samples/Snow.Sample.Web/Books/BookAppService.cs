using Microsoft.EntityFrameworkCore;
using Snow.Application.Dtos;
using Snow.DependencyInjection;
using Snow.Domain.Repositories;
using Snow.Uow;

namespace Snow.Sample.Web.Books;

/// <summary>
/// 书籍应用服务。
/// <para>1) <see cref="ScopedServiceAttribute"/>: 走约定注册, 按名字规则自动暴露 <see cref="IBookAppService"/> 与自身;</para>
/// <para>2) <see cref="UnitOfWorkAttribute"/>: 每个公开方法自动跑在一个工作单元里 —— 正常返回提交, 抛异常回滚。
/// 上下文由 <c>UnitOfWorkDbContextProvider</c> 挂到工作单元, 提交时统一保存;</para>
/// <para>3) 仓储 <see cref="IRepository{TEntity}"/> 由框架按 <c>BookDbContext</c> 上的 <c>DbSet&lt;Book&gt;</c> 自动登记,
/// 不需要自己写实现, 也不需要 <c>new</c> 上下文。</para>
/// </summary>
[ScopedService]
[UnitOfWork]
public sealed class BookAppService : IBookAppService
{
    private readonly IRepository<Book> _bookRepository;

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="bookRepository">书籍仓储</param>
    public BookAppService(IRepository<Book> bookRepository)
    {
        _bookRepository = bookRepository ?? throw new ArgumentNullException(nameof(bookRepository));
    }

    /// <inheritdoc />
    public async Task<BookDto> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        // GetAsync 查不到会抛 EntityNotFoundException, 由异常处理层翻译成 404, 业务代码不用自己判空
        Book book = await _bookRepository.GetAsync(id, includeDetails: true, cancellationToken);

        return Map(book);
    }

    /// <inheritdoc />
    public async Task<PagedResultDto<BookDto>> GetListAsync(GetBooksInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        IQueryable<Book> query = await _bookRepository.GetQueryableAsync();

        // WhereIf: 条件不成立时原样返回, 避免为每个可选过滤写一个分支
        query = query
            .WhereIf(!input.Name.IsNullOrWhiteSpace(), book => book.Name.Contains(input.Name!))
            .WhereIf(!input.Author.IsNullOrWhiteSpace(), book => book.Author == input.Author);

        // 总数要在分页之前取
        long totalCount = await query.LongCountAsync(cancellationToken);

        // PageBy 接收分页请求(页码从 1 开始), 内部换算成 Skip/Take
        List<Book> books = await query
            .OrderBy(book => book.Id)
            .PageBy(input)
            .ToListAsync(cancellationToken);

        return new PagedResultDto<BookDto>(totalCount, books.Select(Map).ToList());
    }

    /// <inheritdoc />
    public async Task<BookDto> CreateAsync(CreateBookDto input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        Book book = new(input.Name, input.Author, input.Price, input.Stock);

        // autoSave: true —— 立刻保存, 这样返回的 DTO 里才有数据库生成的主键;
        // 事务边界仍由外层工作单元控制, 这里不会提前提交事务。
        Book inserted = await _bookRepository.InsertAsync(book, autoSave: true, cancellationToken);

        return Map(inserted);
    }

    /// <inheritdoc />
    public async Task<BookDto> UpdateAsync(long id, UpdateBookDto input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        Book book = await _bookRepository.GetAsync(id, includeDetails: true, cancellationToken);
        book.Change(input.Name, input.Author, input.Price, input.Stock);

        await _bookRepository.UpdateAsync(book, autoSave: true, cancellationToken);

        return Map(book);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        // Book 实现了 ISoftDelete: 这里删, 框架在保存时把 Deleted 改成 Modified 并置 IsDeleted = true,
        // 之后所有查询都会被全局过滤器自动排除已删除数据。
        await _bookRepository.DeleteAsync(id, autoSave: true, cancellationToken);
    }

    /// <summary>
    /// 实体 → DTO。示例用最直白的手写映射, 真实项目可换成对象映射模块。
    /// </summary>
    /// <param name="book">实体</param>
    /// <returns>DTO</returns>
    private static BookDto Map(Book book)
    {
        return new BookDto
        {
            Id = book.Id,
            Name = book.Name,
            Author = book.Author,
            Price = book.Price,
            Stock = book.Stock,
            CreatorId = book.CreatorId,
            Creator = book.Creator,
            CreationTime = book.CreationTime,
            LastModifierId = book.LastModifierId,
            LastModifier = book.LastModifier,
            LastModificationTime = book.LastModificationTime,
        };
    }
}
