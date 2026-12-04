using System.Data;

namespace Snow.Uow;

/// <summary>
/// 工作单元选项的只读契约(对应 ABP 的 <c>IAbpUnitOfWorkOptions</c>): 只读方通过它取本次工作单元的选项, 不关心实现类型。
/// </summary>
public interface IUnitOfWorkOptions
{
    /// <summary>
    /// 是否开启数据库事务
    /// </summary>
    bool IsTransactional { get; }

    /// <summary>
    /// 事务隔离级别
    /// </summary>
    IsolationLevel? IsolationLevel { get; }

    /// <summary>
    /// 命令超时(毫秒)
    /// </summary>
    int? Timeout { get; }
}
