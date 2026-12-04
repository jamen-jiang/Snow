using Snow.DependencyInjection;

namespace Snow.Uow;

/// <summary>
/// 工作单元(对应 ABP 的 <c>IUnitOfWork</c>): 一次业务操作的边界。
/// <para>提供数据库/事务 API 的登记与取用、提交后回调、待派发的本地/分布式事件队列, 以及工作单元级的共享项与预留标记。</para>
/// </summary>
public interface IUnitOfWork : IDatabaseApiContainer, IServiceProviderAccessor, ITransactionApiContainer, IDisposable
{
    /// <summary>
    /// 工作单元标识
    /// </summary>
    Guid Id { get; }

    /// <summary>
    /// 工作单元级共享项
    /// </summary>
    Dictionary<string, object> Items { get; }

    /// <summary>
    /// 选项
    /// </summary>
    IUnitOfWorkOptions Options { get; }

    /// <summary>
    /// 外层工作单元; 最外层为 null
    /// </summary>
    IUnitOfWork? Outer { get; }

    /// <summary>
    /// 是否为某个调用方预留
    /// </summary>
    bool IsReserved { get; }

    /// <summary>
    /// 是否已释放
    /// </summary>
    bool IsDisposed { get; }

    /// <summary>
    /// 是否已成功提交
    /// </summary>
    bool IsCompleted { get; }

    /// <summary>
    /// 预留名; 没有预留时为 null
    /// </summary>
    string? ReservationName { get; }

    /// <summary>
    /// 失败事件
    /// </summary>
    event EventHandler<UnitOfWorkFailedEventArgs>? Failed;

    /// <summary>
    /// 释放完成事件
    /// </summary>
    event EventHandler<UnitOfWorkEventArgs>? Disposed;

    /// <summary>
    /// 设置外层工作单元
    /// </summary>
    /// <param name="outer">外层工作单元</param>
    void SetOuter(IUnitOfWork? outer);

    /// <summary>
    /// 初始化选项
    /// </summary>
    /// <param name="options">选项</param>
    void Initialize(UnitOfWorkOptions options);

    /// <summary>
    /// 按名字预留本工作单元
    /// </summary>
    /// <param name="reservationName">预留名</param>
    void Reserve(string reservationName);

    /// <summary>
    /// 保存所有支持保存的数据库 API(只刷数据, 不提交事务)
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>异步任务</returns>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 提交: 刷库、派发本地/分布式事件、提交事务、执行提交后回调
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>异步任务</returns>
    Task CompleteAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 回滚
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>异步任务</returns>
    Task RollbackAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 注册提交成功后的回调
    /// </summary>
    /// <param name="handler">回调</param>
    void OnCompleted(Func<Task> handler);

    /// <summary>
    /// 登记本地事件, 提交时按 EventOrder 派发
    /// </summary>
    /// <param name="eventRecord">事件记录</param>
    /// <param name="replacementSelector">命中该条件的旧记录先被替换掉</param>
    void AddOrReplaceLocalEvent(UnitOfWorkEventRecord eventRecord, Predicate<UnitOfWorkEventRecord>? replacementSelector = null);

    /// <summary>
    /// 登记分布式事件, 提交时按 EventOrder 派发
    /// </summary>
    /// <param name="eventRecord">事件记录</param>
    /// <param name="replacementSelector">命中该条件的旧记录先被替换掉</param>
    void AddOrReplaceDistributedEvent(UnitOfWorkEventRecord eventRecord, Predicate<UnitOfWorkEventRecord>? replacementSelector = null);
}
