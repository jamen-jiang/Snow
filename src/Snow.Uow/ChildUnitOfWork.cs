using Snow.DependencyInjection;

namespace Snow.Uow;

/// <summary>
/// 子工作单元(对应 ABP 的 <c>ChildUnitOfWork</c>): 已经处在一个工作单元里再次 Begin 时拿到的就是这个对象。
/// <para>它把所有操作转发给父工作单元, 自己绝不提交、也绝不回滚父: 提交权只属于最外层。</para>
/// </summary>
internal class ChildUnitOfWork : IUnitOfWork, IDatabaseApiContainer, IServiceProviderAccessor, ITransactionApiContainer, IDisposable
{
    private readonly IUnitOfWork _parent;
    private bool _isDisposed;

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="parent">父工作单元</param>
    public ChildUnitOfWork(IUnitOfWork parent)
    {
        _parent = Check.NotNull(parent, nameof(parent));
        _parent.IncrementActiveChildUnitOfWorkCount();
    }

    /// <inheritdoc />
    public Guid Id => _parent.Id;

    /// <inheritdoc />
    public IUnitOfWorkOptions Options => _parent.Options;

    /// <inheritdoc />
    public IUnitOfWork? Outer => _parent.Outer;

    /// <inheritdoc />
    public bool IsReserved => _parent.IsReserved;

    /// <inheritdoc />
    public bool IsDisposed => _parent.IsDisposed;

    /// <inheritdoc />
    public bool IsCompleted => _parent.IsCompleted;

    /// <inheritdoc />
    public string? ReservationName => _parent.ReservationName;

    /// <inheritdoc />
    public IServiceProvider ServiceProvider => ((IServiceProviderAccessor)_parent).ServiceProvider;

    /// <inheritdoc />
    public Dictionary<string, object> Items => _parent.Items;

    /// <inheritdoc />
    public event EventHandler<UnitOfWorkFailedEventArgs>? Failed
    {
        add => _parent.Failed += value;
        remove => _parent.Failed -= value;
    }

    /// <inheritdoc />
    public event EventHandler<UnitOfWorkEventArgs>? Disposed
    {
        add => _parent.Disposed += value;
        remove => _parent.Disposed -= value;
    }

    /// <inheritdoc />
    public void SetOuter(IUnitOfWork? outer)
    {
        _parent.SetOuter(outer);
    }

    /// <inheritdoc />
    public void Initialize(UnitOfWorkOptions options)
    {
        _parent.Initialize(options);
    }

    /// <inheritdoc />
    public void Reserve(string reservationName)
    {
        _parent.Reserve(reservationName);
    }

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _parent.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// 子工作单元不提交: 提交权在外层, 这里什么也不做
    /// </summary>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>已完成的任务</returns>
    public Task CompleteAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        return _parent.RollbackAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void OnCompleted(Func<Task> handler)
    {
        _parent.OnCompleted(handler);
    }

    /// <inheritdoc />
    public void AddOrReplaceLocalEvent(UnitOfWorkEventRecord eventRecord,
        Predicate<UnitOfWorkEventRecord>? replacementSelector = null)
    {
        _parent.AddOrReplaceLocalEvent(eventRecord, replacementSelector);
    }

    /// <inheritdoc />
    public void AddOrReplaceDistributedEvent(UnitOfWorkEventRecord eventRecord,
        Predicate<UnitOfWorkEventRecord>? replacementSelector = null)
    {
        _parent.AddOrReplaceDistributedEvent(eventRecord, replacementSelector);
    }

    /// <inheritdoc />
    public IDatabaseApi? FindDatabaseApi(string key)
    {
        return _parent.FindDatabaseApi(key);
    }

    /// <inheritdoc />
    public void AddDatabaseApi(string key, IDatabaseApi api)
    {
        _parent.AddDatabaseApi(key, api);
    }

    /// <inheritdoc />
    public IDatabaseApi GetOrAddDatabaseApi(string key, Func<IDatabaseApi> factory)
    {
        return _parent.GetOrAddDatabaseApi(key, factory);
    }

    /// <inheritdoc />
    public ITransactionApi? FindTransactionApi(string key)
    {
        return _parent.FindTransactionApi(key);
    }

    /// <inheritdoc />
    public void AddTransactionApi(string key, ITransactionApi api)
    {
        _parent.AddTransactionApi(key, api);
    }

    /// <inheritdoc />
    public ITransactionApi GetOrAddTransactionApi(string key, Func<ITransactionApi> factory)
    {
        return _parent.GetOrAddTransactionApi(key, factory);
    }

    /// <summary>
    /// 释放子对象不影响父工作单元
    /// </summary>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _parent.DecrementActiveChildUnitOfWorkCount();
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return $"[UnitOfWork {Id}]";
    }
}
