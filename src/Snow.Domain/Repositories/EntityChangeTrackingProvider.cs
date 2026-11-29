using System.Threading;
using Snow.DependencyInjection;

namespace Snow.Domain.Repositories;

/// <summary>
/// 调用链级的跟踪开关(对齐 ABP 的 <c>EntityChangeTrackingProvider</c>):
/// <para>状态存在 <see cref="AsyncLocal{T}"/> 里, 同一次异步调用链共享, 跨请求隔离。</para>
/// </summary>
[SingletonService]
public class EntityChangeTrackingProvider : IEntityChangeTrackingProvider
{
    private readonly AsyncLocal<bool?> _enabled = new();

    /// <inheritdoc />
    public bool? Enabled => _enabled.Value;

    /// <inheritdoc />
    public IDisposable Change(bool? enabled)
    {
        bool? previous = _enabled.Value;
        _enabled.Value = enabled;

        return new DisposeAction(() => _enabled.Value = previous);
    }
}
