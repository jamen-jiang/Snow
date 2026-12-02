using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Snow.DependencyInjection;
using Snow.Uow;

namespace Snow.EntityFrameworkCore;

/// <summary>
/// DbContext 提供器(与 ABP 的 <c>UnitOfWorkDbContextProvider</c> 同名同形):
/// <para>1) 每个活动的工作单元各持一个上下文, 互不串味(嵌套新开工作单元时会另建一个上下文与事务);</para>
/// <para>2) 没有工作单元时退回容器登记的作用域内单例, 只读场景不额外建实例;</para>
/// <para>3) 上下文以 <see cref="EfCoreDatabaseApi{TDbContext}"/> 登记到工作单元, 由工作单元统一保存与提交, 工作单元结束时释放本提供器自己创建的上下文。</para>
/// <para>4) 工作单元要求事务时按 <see cref="UnitOfWorkOptions.IsolationLevel"/> 开事务, 数据库不支持事务就降级为无事务并记一条警告(与 ABP 一致)。</para>
/// </summary>
/// <typeparam name="TDbContext">上下文类型</typeparam>
[ScopedService]
public class UnitOfWorkDbContextProvider<TDbContext> : IDbContextProvider<TDbContext>
    where TDbContext : class, ISnowDbContext
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IUnitOfWorkManager? _unitOfWorkManager;

    private TDbContext? _ambientDbContext;

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="serviceProvider">当前作用域的服务提供者</param>
    public UnitOfWorkDbContextProvider(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _unitOfWorkManager = serviceProvider.GetService<IUnitOfWorkManager>();
    }

    /// <inheritdoc />
    public Task<TDbContext> GetDbContextAsync()
    {
        IUnitOfWork? unitOfWork = _unitOfWorkManager?.Current;

        if (unitOfWork is null)
        {
            _ambientDbContext ??= _serviceProvider.GetRequiredService<TDbContext>();

            return Task.FromResult(_ambientDbContext);
        }

        // 同一工作单元里同一个上下文类型只建一个: 按类型查, 命中就复用
        if (unitOfWork.FindApi<EfCoreDatabaseApi<TDbContext>>() is { } databaseApi)
        {
            return Task.FromResult(databaseApi.DbContext);
        }

        // 上下文从工作单元自己的 DI 作用域里建: 与工作单元同生共死, 作用域内的服务也一起复用
        TDbContext dbContext = CreateDbContext(unitOfWork);
        AttachToUnitOfWork(dbContext, unitOfWork);

        return Task.FromResult(dbContext);
    }

    /// <summary>
    /// 直接按选项工厂新建上下文(不经过容器), 由本提供器负责释放
    /// </summary>
    /// <param name="unitOfWork">上下文所属的工作单元</param>
    /// <returns>上下文实例</returns>
    private TDbContext CreateDbContext(IUnitOfWork unitOfWork)
    {
        IServiceProvider serviceProvider = unitOfWork.ServiceProvider;

        object options = DbContextOptionsFactory.Create(serviceProvider, typeof(TDbContext));
        object instance = ActivatorUtilities.CreateInstance(serviceProvider, typeof(TDbContext), options);

        if (instance is SnowDbContext snowDbContext)
        {
            snowDbContext.Initialize(serviceProvider);
        }

        TDbContext dbContext = (TDbContext)instance;

        ApplyCommandTimeout(dbContext.DbContext, unitOfWork.Options.Timeout);

        return dbContext;
    }

    /// <summary>
    /// 把工作单元上的超时落到命令超时上(对齐 ABP: 是 <c>DbCommand.CommandTimeout</c>, 不是事务超时)
    /// <para>只在关系型数据库、且上下文自身还没设过超时时生效, 不覆盖调用方的显式配置。</para>
    /// </summary>
    /// <param name="context">上下文</param>
    /// <param name="timeout">超时(毫秒)</param>
    private static void ApplyCommandTimeout(DbContext context, int? timeout)
    {
        if (timeout is null || !context.Database.IsRelational() || context.Database.GetCommandTimeout().HasValue)
        {
            return;
        }

        context.Database.SetCommandTimeout(TimeSpan.FromMilliseconds(timeout.Value));
    }

    /// <summary>
    /// 把上下文挂到工作单元: 登记数据库 API、开启事务并登记事务 API、登记释放
    /// <para>释放回调最先注册, 这样回滚时它最后执行(事务先回滚, 再释放上下文)。</para>
    /// </summary>
    /// <param name="dbContext">上下文</param>
    /// <param name="unitOfWork">工作单元</param>
    private void AttachToUnitOfWork(TDbContext dbContext, IUnitOfWork unitOfWork)
    {
        DbContext context = dbContext.DbContext;

        // 按类型登记: 同一个上下文类型重复调用也只会有一份
        unitOfWork.GetOrAddApi(() => new EfCoreDatabaseApi<TDbContext>(dbContext));

        if (unitOfWork.Options.IsTransactional)
        {
            BeginTransaction(context, unitOfWork);
        }

        unitOfWork.OnCompleted(ReleaseAsync);
        unitOfWork.OnRollback(async _ => await ReleaseAsync());

        return;

        async Task ReleaseAsync()
        {
            // 先销毁事务再释放上下文
            if (unitOfWork.FindApi<EfCoreTransactionApi<TDbContext>>() is { } transactionApi)
            {
                transactionApi.Dispose();
            }

            await context.DisposeAsync();
        }
    }

    /// <summary>
    /// 开启事务并登记: 有隔离级别就按它开; 数据库不支持事务时降级为无事务并记警告
    /// <para>降级而不是抛出, 是因为 ABP 也这么做: 少数提供程序(如部分内存/嵌入式库)不支持事务,
    /// 让整个请求直接失败比继续跑下去更糟。</para>
    /// </summary>
    /// <param name="context">上下文</param>
    /// <param name="unitOfWork">工作单元</param>
    private static void BeginTransaction(DbContext context, IUnitOfWork unitOfWork)
    {
        try
        {
            unitOfWork.GetOrAddApi(() => new EfCoreTransactionApi<TDbContext>(
                unitOfWork.Options.IsolationLevel.HasValue
                    ? context.Database.BeginTransaction(unitOfWork.Options.IsolationLevel.Value)
                    : context.Database.BeginTransaction(),
                context));
        }
        catch (Exception exception) when (exception is InvalidOperationException or NotSupportedException)
        {
            ILogger logger = unitOfWork.ServiceProvider.GetService<ILoggerFactory>()?.CreateLogger(typeof(UnitOfWorkDbContextProvider<TDbContext>))
                ?? NullLogger.Instance;

            logger.LogWarning(exception,
                "当前数据库不支持事务, 本次工作单元将以无事务方式继续, 出错时数据可能处于不一致状态。");
        }
    }
}
