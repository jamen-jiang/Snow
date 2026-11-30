using Snow.Modularity;

namespace Snow.DistributedLocking;

/// <summary>
/// 分布式锁模块
/// <para>承载契约、选项、key 归一化、进程内默认实现, 并提供基于 Medallion 的分布式实现。
/// 本模块只依赖 DistributedLock.Core; 具体后端由宿主引用 <c>DistributedLock.&lt;Provider&gt;</c> 包并注册 <c>IDistributedLockProvider</c>。</para>
/// <para><c>SnowDistributedLockOptions</c> 只放 key 前缀, 由使用方自行 <c>Configure</c> 设置, 不绑配置节(与 ABP 一致)。</para>
/// </summary>
public sealed class SnowDistributedLockingModule : SnowModule
{
}
