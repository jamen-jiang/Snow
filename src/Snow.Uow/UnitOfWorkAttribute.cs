using System.Data;

namespace Snow.Uow;

/// <summary>
/// 声明式工作单元(对应 ABP 的 <c>UnitOfWorkAttribute</c>): 标在类、接口或方法上, 被拦截的调用自动运行在一个工作单元里。
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method | AttributeTargets.Interface)]
public class UnitOfWorkAttribute : Attribute
{
    /// <summary>
    /// 是否开启数据库事务; 为 <c>null</c> 表示没表态, 由全局默认选项裁决。
    /// </summary>
    public bool? IsTransactional { get; set; }

    /// <summary>
    /// 命令超时(毫秒); 为 <c>null</c> 表示用全局默认值。
    /// </summary>
    public int? Timeout { get; set; }

    /// <summary>
    /// 事务隔离级别; 为 <c>null</c> 表示用全局默认值。
    /// </summary>
    public IsolationLevel? IsolationLevel { get; set; }

    /// <summary>
    /// 显式关掉工作单元
    /// </summary>
    public bool IsDisabled { get; set; }

    /// <summary>
    /// 构造器
    /// </summary>
    public UnitOfWorkAttribute()
    {
    }

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="isTransactional">是否开启事务</param>
    public UnitOfWorkAttribute(bool isTransactional)
    {
        IsTransactional = isTransactional;
    }

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="isTransactional">是否开启事务</param>
    /// <param name="isolationLevel">隔离级别</param>
    public UnitOfWorkAttribute(bool isTransactional, IsolationLevel isolationLevel)
    {
        IsTransactional = isTransactional;
        IsolationLevel = isolationLevel;
    }

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="isTransactional">是否开启事务</param>
    /// <param name="isolationLevel">隔离级别</param>
    /// <param name="timeout">命令超时(毫秒)</param>
    public UnitOfWorkAttribute(bool isTransactional, IsolationLevel isolationLevel, int timeout)
    {
        IsTransactional = isTransactional;
        IsolationLevel = isolationLevel;
        Timeout = timeout;
    }

    /// <summary>
    /// 把特性上写了的项覆盖到选项上: 没写的项保持原样
    /// </summary>
    /// <param name="options">待覆盖的选项</param>
    public virtual void SetOptions(UnitOfWorkOptions options)
    {
        if (IsTransactional.HasValue)
        {
            options.IsTransactional = IsTransactional.Value;
        }

        if (Timeout.HasValue)
        {
            options.Timeout = Timeout;
        }

        if (IsolationLevel.HasValue)
        {
            options.IsolationLevel = IsolationLevel;
        }
    }
}
