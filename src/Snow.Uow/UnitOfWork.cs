using System.Collections.Immutable;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Snow.DependencyInjection;
using Snow.Exceptions;

namespace Snow.Uow;

/// <summary>
/// 默认工作单元实现(对应 ABP 的 <c>UnitOfWork</c>): 数据库/事务 API 登记表 + 提交后回调 + 待派发事件队列。
/// <para>由容器按瞬态创建: 每个工作单元活在自己的 DI 作用域里, 作用域内的 Scoped 服务随它一起创建、一起销毁。</para>
/// </summary>
[TransientService]
public class UnitOfWork : IUnitOfWork, IDatabaseApiContainer, IServiceProviderAccessor, ITransactionApiContainer, IDisposable
{
    /// <summary>
    /// 拦截器认领预留工作单元时使用的固定预留名(对应 ABP 的 <c>UnitOfWork.UnitOfWorkReservationName</c>)。
    /// </summary>
    public const string UnitOfWorkReservationName = "_SnowActionUnitOfWork";

    private readonly Dictionary<string, IDatabaseApi> _databaseApis = new();
    private readonly Dictionary<string, ITransactionApi> _transactionApis = new();
    private readonly UnitOfWorkDefaultOptions _defaultOptions;

    private Exception? _exception;
    private bool _isCompleting;
    private bool _isRolledback;

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="serviceProvider">本工作单元的作用域服务提供者</param>
    /// <param name="unitOfWorkEventPublisher">事件派发器</param>
    /// <param name="options">全局默认选项</param>
    public UnitOfWork(IServiceProvider serviceProvider,
        IUnitOfWorkEventPublisher unitOfWorkEventPublisher,
        IOptions<UnitOfWorkDefaultOptions> options)
    {
        ServiceProvider = serviceProvider;
        UnitOfWorkEventPublisher = unitOfWorkEventPublisher;
        _defaultOptions = options.Value;
    }

    /// <inheritdoc />
    public Guid Id { get; } = Guid.NewGuid();

    /// <inheritdoc />
    public IUnitOfWorkOptions Options { get; private set; } = default!;

    /// <inheritdoc />
    public IUnitOfWork? Outer { get; private set; }

    /// <inheritdoc />
    public bool IsReserved { get; set; }

    /// <inheritdoc />
    public bool IsDisposed { get; private set; }

    /// <inheritdoc />
    public bool IsCompleted { get; private set; }

    /// <inheritdoc />
    public string? ReservationName { get; set; }

    /// <summary>
    /// 提交后回调
    /// </summary>
    protected List<Func<Task>> CompletedHandlers { get; } = new();

    /// <summary>
    /// 待处理的分布式事件与替换条件
    /// </summary>
    protected List<KeyValuePair<UnitOfWorkEventRecord, Predicate<UnitOfWorkEventRecord>?>> DistributedEventWithPredicates { get; } = new();

    /// <summary>
    /// 待派发的分布式事件
    /// </summary>
    protected List<UnitOfWorkEventRecord> DistributedEvents { get; } = new();

    /// <summary>
    /// 待处理的本地事件与替换条件
    /// </summary>
    protected List<KeyValuePair<UnitOfWorkEventRecord, Predicate<UnitOfWorkEventRecord>?>> LocalEventWithPredicates { get; } = new();

    /// <summary>
    /// 待派发的本地事件
    /// </summary>
    protected List<UnitOfWorkEventRecord> LocalEvents { get; } = new();

    /// <inheritdoc />
    public IServiceProvider ServiceProvider { get; }

    /// <summary>
    /// 事件派发器
    /// </summary>
    protected IUnitOfWorkEventPublisher UnitOfWorkEventPublisher { get; }

    /// <inheritdoc />
    public Dictionary<string, object> Items { get; } = new();

    /// <inheritdoc />
    public event EventHandler<UnitOfWorkFailedEventArgs>? Failed;

    /// <inheritdoc />
    public event EventHandler<UnitOfWorkEventArgs>? Disposed;

    /// <inheritdoc />
    public virtual void Initialize(UnitOfWorkOptions options)
    {
        Check.NotNull(options, nameof(options));

        if (Options != null)
        {
            throw new SnowException("This unit of work has already been initialized.");
        }

        Options = _defaultOptions.Normalize(options.Clone());
        IsReserved = false;
    }

    /// <inheritdoc />
    public virtual void Reserve(string reservationName)
    {
        Check.NotNullOrWhiteSpace(reservationName, nameof(reservationName), int.MaxValue, 0);

        ReservationName = reservationName;
        IsReserved = true;
    }

    /// <inheritdoc />
    public virtual void SetOuter(IUnitOfWork? outer)
    {
        Outer = outer;
    }

    /// <inheritdoc />
    public virtual async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (_isRolledback)
        {
            return;
        }

        foreach (IDatabaseApi activeDatabaseApi in GetAllActiveDatabaseApis())
        {
            if (activeDatabaseApi is ISupportsSavingChanges supportsSavingChanges)
            {
                await supportsSavingChanges.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// 取所有活动数据库 API
    /// </summary>
    /// <returns>数据库 API 快照</returns>
    public virtual IReadOnlyList<IDatabaseApi> GetAllActiveDatabaseApis()
    {
        return _databaseApis.Values.ToImmutableList();
    }

    /// <summary>
    /// 取所有活动事务 API
    /// </summary>
    /// <returns>事务 API 快照</returns>
    public virtual IReadOnlyList<ITransactionApi> GetAllActiveTransactionApis()
    {
        return _transactionApis.Values.ToImmutableList();
    }

    /// <inheritdoc />
    public virtual async Task CompleteAsync(CancellationToken cancellationToken = default)
    {
        if (_isRolledback)
        {
            return;
        }

        PreventMultipleComplete();

        try
        {
            _isCompleting = true;

            await SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            LocalEvents.AddRange(GetEventsRecords(LocalEventWithPredicates));
            LocalEventWithPredicates.Clear();
            DistributedEvents.AddRange(GetEventsRecords(DistributedEventWithPredicates));
            DistributedEventWithPredicates.Clear();

            while (LocalEvents.Any() || DistributedEvents.Any())
            {
                if (LocalEvents.Any())
                {
                    UnitOfWorkEventRecord[] localEvents = LocalEvents.OrderBy(record => record.EventOrder).ToArray();
                    LocalEvents.Clear();

                    await UnitOfWorkEventPublisher.PublishLocalEventsAsync(localEvents).ConfigureAwait(false);
                }

                if (DistributedEvents.Any())
                {
                    UnitOfWorkEventRecord[] distributedEvents = DistributedEvents.OrderBy(record => record.EventOrder).ToArray();
                    DistributedEvents.Clear();

                    await UnitOfWorkEventPublisher.PublishDistributedEventsAsync(distributedEvents).ConfigureAwait(false);
                }

                await SaveChangesAsync(cancellationToken).ConfigureAwait(false);

                LocalEvents.AddRange(GetEventsRecords(LocalEventWithPredicates));
                LocalEventWithPredicates.Clear();
                DistributedEvents.AddRange(GetEventsRecords(DistributedEventWithPredicates));
                DistributedEventWithPredicates.Clear();
            }

            await CommitTransactionsAsync(cancellationToken).ConfigureAwait(false);

            IsCompleted = true;
            await OnCompletedAsync().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            _exception = exception;
            throw;
        }
    }

    /// <inheritdoc />
    public virtual async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        if (!_isRolledback)
        {
            _isRolledback = true;

            await RollbackAllAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public virtual IDatabaseApi? FindDatabaseApi(string key)
    {
        return _databaseApis.GetOrDefault(key);
    }

    /// <inheritdoc />
    public virtual void AddDatabaseApi(string key, IDatabaseApi api)
    {
        Check.NotNullOrWhiteSpace(key, nameof(key), int.MaxValue, 0);
        Check.NotNull(api, nameof(api));

        if (_databaseApis.ContainsKey(key))
        {
            throw new SnowException("This unit of work already contains a database API for the given key.");
        }

        _databaseApis.Add(key, api);
    }

    /// <inheritdoc />
    public virtual IDatabaseApi GetOrAddDatabaseApi(string key, Func<IDatabaseApi> factory)
    {
        Check.NotNullOrWhiteSpace(key, nameof(key), int.MaxValue, 0);
        Check.NotNull(factory, nameof(factory));

        return _databaseApis.GetOrAdd(key, factory);
    }

    /// <inheritdoc />
    public virtual ITransactionApi? FindTransactionApi(string key)
    {
        Check.NotNullOrWhiteSpace(key, nameof(key), int.MaxValue, 0);

        return _transactionApis.GetOrDefault(key);
    }

    /// <inheritdoc />
    public virtual void AddTransactionApi(string key, ITransactionApi api)
    {
        Check.NotNullOrWhiteSpace(key, nameof(key), int.MaxValue, 0);
        Check.NotNull(api, nameof(api));

        if (_transactionApis.ContainsKey(key))
        {
            throw new SnowException("This unit of work already contains a transaction API for the given key.");
        }

        _transactionApis.Add(key, api);
    }

    /// <inheritdoc />
    public virtual ITransactionApi GetOrAddTransactionApi(string key, Func<ITransactionApi> factory)
    {
        Check.NotNullOrWhiteSpace(key, nameof(key), int.MaxValue, 0);
        Check.NotNull(factory, nameof(factory));

        return _transactionApis.GetOrAdd(key, factory);
    }

    /// <inheritdoc />
    public virtual void OnCompleted(Func<Task> handler)
    {
        CompletedHandlers.Add(handler);
    }

    /// <inheritdoc />
    public virtual void AddOrReplaceLocalEvent(UnitOfWorkEventRecord eventRecord,
        Predicate<UnitOfWorkEventRecord>? replacementSelector = null)
    {
        LocalEventWithPredicates.Add(new KeyValuePair<UnitOfWorkEventRecord, Predicate<UnitOfWorkEventRecord>?>(eventRecord, replacementSelector));
    }

    /// <inheritdoc />
    public virtual void AddOrReplaceDistributedEvent(UnitOfWorkEventRecord eventRecord,
        Predicate<UnitOfWorkEventRecord>? replacementSelector = null)
    {
        DistributedEventWithPredicates.Add(new KeyValuePair<UnitOfWorkEventRecord, Predicate<UnitOfWorkEventRecord>?>(eventRecord, replacementSelector));
    }

    /// <summary>
    /// 按替换条件把待处理事件整理成有序列表
    /// </summary>
    /// <param name="eventWithPredicates">事件与替换条件</param>
    /// <returns>整理后的事件</returns>
    protected virtual List<UnitOfWorkEventRecord> GetEventsRecords(
        List<KeyValuePair<UnitOfWorkEventRecord, Predicate<UnitOfWorkEventRecord>?>> eventWithPredicates)
    {
        List<UnitOfWorkEventRecord> events = new();

        foreach (KeyValuePair<UnitOfWorkEventRecord, Predicate<UnitOfWorkEventRecord>?> item in eventWithPredicates)
        {
            UnitOfWorkEventRecord eventRecord = item.Key;
            Predicate<UnitOfWorkEventRecord>? replacementSelector = item.Value;

            if (replacementSelector == null)
            {
                events.Add(eventRecord);
                continue;
            }

            int index = events.FindIndex(replacementSelector);
            if (index < 0)
            {
                events.Add(eventRecord);
                continue;
            }

            eventRecord.SetOrder(events[index].EventOrder);
            events[index] = eventRecord;
        }

        return events;
    }

    /// <summary>
    /// 执行提交后回调
    /// </summary>
    /// <returns>异步任务</returns>
    protected virtual async Task OnCompletedAsync()
    {
        foreach (Func<Task> completedHandler in CompletedHandlers)
        {
            await completedHandler().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// 触发失败事件
    /// </summary>
    protected virtual void OnFailed()
    {
        Failed?.InvokeSafely(this, new UnitOfWorkFailedEventArgs(this, _exception, _isRolledback));
    }

    /// <summary>
    /// 触发释放事件
    /// </summary>
    protected virtual void OnDisposed()
    {
        Disposed?.InvokeSafely(this, new UnitOfWorkEventArgs(this));
    }

    /// <inheritdoc />
    public virtual void Dispose()
    {
        if (IsDisposed)
        {
            return;
        }

        IsDisposed = true;
        DisposeTransactions();

        if (!IsCompleted || _exception != null)
        {
            OnFailed();
        }

        OnDisposed();
    }

    private void DisposeTransactions()
    {
        foreach (ITransactionApi activeTransactionApi in GetAllActiveTransactionApis())
        {
            try
            {
                activeTransactionApi.Dispose();
            }
            catch
            {
                // 销毁失败不往上抛: 释放流程必须走完
            }
        }
    }

    private void PreventMultipleComplete()
    {
        if (IsCompleted || _isCompleting)
        {
            throw new SnowException("Completion has already been requested for this unit of work.");
        }
    }

    /// <summary>
    /// 回滚所有支持回滚的数据库/事务 API(单个失败不打断其余)
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>异步任务</returns>
    protected virtual async Task RollbackAllAsync(CancellationToken cancellationToken)
    {
        foreach (IDatabaseApi activeDatabaseApi in GetAllActiveDatabaseApis())
        {
            if (activeDatabaseApi is ISupportsRollback supportsRollback)
            {
                try
                {
                    await supportsRollback.RollbackAsync(cancellationToken).ConfigureAwait(false);
                }
                catch
                {
                    // 回滚是尽力而为
                }
            }
        }

        foreach (ITransactionApi activeTransactionApi in GetAllActiveTransactionApis())
        {
            if (activeTransactionApi is ISupportsRollback supportsRollback)
            {
                try
                {
                    await supportsRollback.RollbackAsync(cancellationToken).ConfigureAwait(false);
                }
                catch
                {
                    // 回滚是尽力而为
                }
            }
        }
    }

    /// <summary>
    /// 提交所有事务 API
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>异步任务</returns>
    protected virtual async Task CommitTransactionsAsync(CancellationToken cancellationToken)
    {
        foreach (ITransactionApi activeTransactionApi in GetAllActiveTransactionApis())
        {
            await activeTransactionApi.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return $"[UnitOfWork {Id}]";
    }
}
