namespace Snow.Domain.Repositories;

/// <summary>
/// 调用链级的跟踪开关(对齐 ABP 的 <c>IEntityChangeTrackingProvider</c>):
/// <para>仓储在自己没被设定跟踪状态时读它, 业务代码用 <see cref="Change"/> 临时关掉跟踪做纯读查询。</para>
/// </summary>
public interface IEntityChangeTrackingProvider
{
    /// <summary>
    /// 当前调用链的跟踪状态, null 表示没设过
    /// </summary>
    bool? Enabled { get; }

    /// <summary>
    /// 临时切换跟踪状态, 释放返回值即还原
    /// </summary>
    /// <param name="enabled">是否跟踪, null 表示还原默认</param>
    /// <returns>释放时还原的句柄</returns>
    IDisposable Change(bool? enabled);
}
