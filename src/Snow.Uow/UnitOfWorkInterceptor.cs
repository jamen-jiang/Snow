using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Snow.DependencyInjection;
using Snow.DynamicProxy;

namespace Snow.Uow;

/// <summary>
/// 工作单元拦截器(对应 ABP 的 <c>UnitOfWorkInterceptor</c>): 被 <see cref="UnitOfWorkAttribute"/> 或
/// <see cref="IUnitOfWorkEnabled"/> 命中的方法自动运行在一个工作单元里。
/// <para>每次调用都新建一个 DI 作用域, 工作单元在该作用域内创建; 方法正常返回即提交, 抛异常即回滚。</para>
/// <para>先尝试认领预留的工作单元(<see cref="SnowUnitOfWork.UnitOfWorkReservationName"/>): 认领到就只刷库不提交,
/// 避免「外层已经开了工作单元、里层又开一个」导致两层事务。</para>
/// </summary>
[TransientService]
public sealed class UnitOfWorkInterceptor : SnowScopeInterceptor
{
    private readonly IServiceScopeFactory _serviceScopeFactory;

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="serviceScopeFactory">作用域工厂: 每个被拦截的调用各建一个作用域</param>
    public UnitOfWorkInterceptor(IServiceScopeFactory serviceScopeFactory)
    {
        _serviceScopeFactory = serviceScopeFactory ?? throw new ArgumentNullException(nameof(serviceScopeFactory));
    }

    /// <summary>
    /// 只拦截真正需要工作单元的方法; 其余的直通
    /// </summary>
    /// <param name="invocation">方法调用</param>
    /// <returns>需要开工作单元时返回 <see langword="true"/></returns>
    protected override bool ShouldIntercept(ISnowMethodInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);

        return UnitOfWorkHelper.IsUnitOfWorkMethod(invocation.Method, out _);
    }

    /// <summary>
    /// 为本次调用开一个工作单元作用域
    /// </summary>
    /// <param name="invocation">方法调用</param>
    /// <returns>作用域</returns>
    protected override ISnowInterceptionScope BeginScope(ISnowMethodInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);

        // ShouldIntercept 已经判过一遍, 这里再取一次是为了拿到特性上的选项
        _ = UnitOfWorkHelper.IsUnitOfWorkMethod(invocation.Method, out UnitOfWorkAttribute? attribute);

        IServiceScope serviceScope = _serviceScopeFactory.CreateScope();

        try
        {
            UnitOfWorkOptions options = CreateOptions(serviceScope.ServiceProvider, invocation, attribute);
            IUnitOfWorkManager unitOfWorkManager = serviceScope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();

            // 认领到预留的就不新建: 那个工作单元归预留的所有者提交
            IUnitOfWork? unitOfWork = unitOfWorkManager.TryBeginReserved(SnowUnitOfWork.UnitOfWorkReservationName, options)
                ? null
                : unitOfWorkManager.Begin(options);

            return new UnitOfWorkInterceptionScope(serviceScope, unitOfWorkManager, unitOfWork);
        }
        catch
        {
            serviceScope.Dispose();
            throw;
        }
    }

    /// <summary>
    /// 组装选项: 特性上写了的优先, 没写的由全局默认选项裁决是否开事务
    /// </summary>
    /// <param name="serviceProvider">本次调用的作用域服务提供者</param>
    /// <param name="invocation">方法调用</param>
    /// <param name="attribute">生效的特性; 由标记接口触发时为 null</param>
    /// <returns>选项</returns>
    private static UnitOfWorkOptions CreateOptions(IServiceProvider serviceProvider,
        ISnowMethodInvocation invocation,
        UnitOfWorkAttribute? attribute)
    {
        UnitOfWorkOptions options = new();
        attribute?.SetOptions(options);

        // 特性没表态时: 有事务取舍提供方就听它的, 否则按方法名猜(Get 开头的只读方法不开事务)
        if (attribute?.IsTransactional is null)
        {
            UnitOfWorkDefaultOptions defaultOptions = serviceProvider
                .GetRequiredService<IOptions<UnitOfWorkDefaultOptions>>()
                .Value;

            bool autoValue = serviceProvider.GetRequiredService<IUnitOfWorkTransactionBehaviourProvider>().IsTransactional
                ?? !invocation.Method.Name.StartsWith("Get", StringComparison.InvariantCultureIgnoreCase);

            options.IsTransactional = defaultOptions.CalculateIsTransactional(autoValue);
        }

        return options;
    }
}
