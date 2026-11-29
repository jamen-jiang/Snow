using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Snow.Application.Dtos;

namespace Snow.Sample.Web.Books;

/// <summary>
/// 书籍控制器。
/// <para>1) 不需要写 <c>MapControllers()</c>: MVC 模块已把 <c>MapControllers()</c> 登记进
/// <c>SnowEndpointRouterOptions.EndpointConfigureActions</c>, 由宿主最后的 <c>UseSnowEndpoints()</c> 统一展开;</para>
/// <para>2) 模型校验由框架的 <c>SnowValidationActionFilter</c> 统一做(DataAnnotations + FluentValidation),
/// 校验失败直接返回统一错误信封, 控制器里不用写 <c>ModelState.IsValid</c> 判断;</para>
/// <para>3) 认证模块把全局回退策略设成「必须已登录」, 示例为了能直接 curl 加了 <see cref="AllowAnonymousAttribute"/>,
/// 真实项目删掉这一行即可受全局策略保护。</para>
/// </summary>
[ApiController]
[Route("api/books")]
[AllowAnonymous]
public sealed class BookController : ControllerBase
{
    private readonly IBookAppService _bookAppService;

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="bookAppService">书籍应用服务</param>
    public BookController(IBookAppService bookAppService)
    {
        _bookAppService = bookAppService ?? throw new ArgumentNullException(nameof(bookAppService));
    }

    /// <summary>
    /// 按主键查询
    /// </summary>
    /// <param name="id">主键</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>书籍</returns>
    [HttpGet("{id:long}")]
    public Task<BookDto> GetAsync(long id, CancellationToken cancellationToken)
    {
        return _bookAppService.GetAsync(id, cancellationToken);
    }

    /// <summary>
    /// 分页查询
    /// </summary>
    /// <param name="input">分页与过滤条件(从查询串绑定)</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>分页结果</returns>
    [HttpGet]
    public Task<PagedResultDto<BookDto>> GetListAsync([FromQuery] GetBooksInput input, CancellationToken cancellationToken)
    {
        return _bookAppService.GetListAsync(input, cancellationToken);
    }

    /// <summary>
    /// 新建
    /// </summary>
    /// <param name="input">入参</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>新建后的书籍</returns>
    [HttpPost]
    public async Task<ActionResult<BookDto>> CreateAsync([FromBody] CreateBookDto input, CancellationToken cancellationToken)
    {
        BookDto created = await _bookAppService.CreateAsync(input, cancellationToken);

        // 用显式 URI 而不是 CreatedAtAction: 后者要靠动作名反查路由, 名字重复或裁剪过的宿主上会抛异常
        return Created($"/api/books/{created.Id}", created);
    }

    /// <summary>
    /// 修改
    /// </summary>
    /// <param name="id">主键</param>
    /// <param name="input">入参</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>修改后的书籍</returns>
    [HttpPut("{id:long}")]
    public Task<BookDto> UpdateAsync(long id, [FromBody] UpdateBookDto input, CancellationToken cancellationToken)
    {
        return _bookAppService.UpdateAsync(id, input, cancellationToken);
    }

    /// <summary>
    /// 删除(软删除)
    /// </summary>
    /// <param name="id">主键</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>无内容</returns>
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeleteAsync(long id, CancellationToken cancellationToken)
    {
        await _bookAppService.DeleteAsync(id, cancellationToken);

        return NoContent();
    }
}
