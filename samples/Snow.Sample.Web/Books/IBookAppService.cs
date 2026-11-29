using Snow.Application.Dtos;

namespace Snow.Sample.Web.Books;

/// <summary>
/// 书籍应用服务契约。
/// <para>命名遵循约定注册规则: 实现类 <c>BookAppService</c> 会自动把 <c>IBookAppService</c> 作为服务类型暴露
/// (接口名去掉开头的 I 之后必须是实现类名的后缀)。</para>
/// </summary>
public interface IBookAppService
{
    /// <summary>
    /// 按主键取一本书, 不存在抛 <c>EntityNotFoundException</c>(由异常处理层映射成 404)
    /// </summary>
    /// <param name="id">主键</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>书籍</returns>
    Task<BookDto> GetAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// 分页查询
    /// </summary>
    /// <param name="input">分页与过滤条件</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>分页结果</returns>
    Task<PagedResultDto<BookDto>> GetListAsync(GetBooksInput input, CancellationToken cancellationToken = default);

    /// <summary>
    /// 新建
    /// </summary>
    /// <param name="input">入参</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>新建后的书籍</returns>
    Task<BookDto> CreateAsync(CreateBookDto input, CancellationToken cancellationToken = default);

    /// <summary>
    /// 修改
    /// </summary>
    /// <param name="id">主键</param>
    /// <param name="input">入参</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>修改后的书籍</returns>
    Task<BookDto> UpdateAsync(long id, UpdateBookDto input, CancellationToken cancellationToken = default);

    /// <summary>
    /// 删除(实体实现了软删除契约, 实际是把 IsDeleted 置 true 的更新)
    /// </summary>
    /// <param name="id">主键</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>表示删除过程的任务</returns>
    Task DeleteAsync(long id, CancellationToken cancellationToken = default);
}
