using Microsoft.Extensions.DependencyInjection;
using Snow.DependencyInjection;
using Snow.EventBus;

namespace Snow.Uow;

/// <summary>
/// 默认事件派发器(对应 ABP 的 <c>UnitOfWorkEventPublisher</c>): 逐个交给 <see cref="IEventBus"/>, 没有登记事件总线时静默跳过。
/// </summary>
[TransientService]
public class UnitOfWorkEventPublisher : IUnitOfWorkEventPublisher
{
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="serviceProvider">服务提供者</param>
    public UnitOfWorkEventPublisher(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    /// <inheritdoc />
    public Task PublishLocalEventsAsync(IEnumerable<UnitOfWorkEventRecord> localEvents)
    {
        return PublishEventsAsync(localEvents);
    }

    /// <inheritdoc />
    public Task PublishDistributedEventsAsync(IEnumerable<UnitOfWorkEventRecord> distributedEvents)
    {
        return PublishEventsAsync(distributedEvents);
    }

    private async Task PublishEventsAsync(IEnumerable<UnitOfWorkEventRecord> events)
    {
        ArgumentNullException.ThrowIfNull(events);

        IEventBus? eventBus = _serviceProvider.GetService<IEventBus>();
        if (eventBus is null)
        {
            return;
        }

        foreach (UnitOfWorkEventRecord eventRecord in events)
        {
            await eventBus.PublishAsync(eventRecord.EventType, eventRecord.EventData);
        }
    }
}
