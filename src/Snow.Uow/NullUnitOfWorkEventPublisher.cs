using Snow.DependencyInjection;

namespace Snow.Uow;

/// <summary>
/// 空事件派发器(对应 ABP 的 <c>NullUnitOfWorkEventPublisher</c>): 什么也不做。
/// </summary>
[DisableConventionalRegistration]
public class NullUnitOfWorkEventPublisher : IUnitOfWorkEventPublisher
{
    /// <inheritdoc />
    public Task PublishLocalEventsAsync(IEnumerable<UnitOfWorkEventRecord> localEvents)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task PublishDistributedEventsAsync(IEnumerable<UnitOfWorkEventRecord> distributedEvents)
    {
        return Task.CompletedTask;
    }
}
