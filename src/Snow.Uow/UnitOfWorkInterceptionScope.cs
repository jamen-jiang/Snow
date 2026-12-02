using Microsoft.Extensions.DependencyInjection;
using Snow.DynamicProxy;

namespace Snow.Uow;

/// <summary>
/// 一次被拦截调用的工作单元作用域(对应 ABP 的 <c>UnitOfWorkInterceptionScope</c>)
/// <para>持有本方法专属的 DI 作用域: 方法体里解析出来的 Scoped 服务(含 DbContext)都活在这个作用域里,
/// 方法返回时随作用域一起销毁, 不会漏到外层请求上。</para>
/// </summary>
internal sealed class UnitOfWorkInterceptionScope : ISnowInterceptionScope
{
    private readonly IServiceScope _serviceScope;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IUnitOfWork? _unitOfWork;

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="serviceScope">本方法专属的 DI 作用域</param>
    /// <param name="unitOfWorkManager">作用域内的工作单元管理器</param>
    /// <param name="unitOfWork">本次新建的工作单元; 认领了预留工作单元时为 null</param>
    public UnitOfWorkInterceptionScope(IServiceScope serviceScope,
        IUnitOfWorkManager unitOfWorkManager,
        IUnitOfWork? unitOfWork)
    {
        _serviceScope = serviceScope ?? throw new ArgumentNullException(nameof(serviceScope));
        _unitOfWorkManager = unitOfWorkManager ?? throw new ArgumentNullException(nameof(unitOfWorkManager));
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// 方法正常返回: 自己开的工作单元就提交它; 认领了别人的预留就只刷库, 提交权留给预留的所有者
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>异步任务</returns>
    public async Task CompleteAsync(CancellationToken cancellationToken = default)
    {
        if (_unitOfWork is not null)
        {
            await _unitOfWork.CompleteAsync(cancellationToken);

            return;
        }

        if (_unitOfWorkManager.Current is { } current)
        {
            await current.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// 方法抛异常: 这里什么也不做
    /// <para>没有提交就等同于回滚(工作单元释放时会回滚), 提交/回滚的决定权留给作用域的所有者, 与 ABP 一致。</para>
    /// </summary>
    /// <param name="exception">抛出的异常</param>
    /// <returns>已完成的任务</returns>
    public Task FailAsync(Exception exception)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// 释放本方法的工作单元与 DI 作用域
    /// </summary>
    public void Dispose()
    {
        try
        {
            _unitOfWork?.Dispose();
        }
        finally
        {
            _serviceScope.Dispose();
        }
    }
}
