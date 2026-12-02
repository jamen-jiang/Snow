using System.Data;

namespace Snow.Uow;

/// <summary>
/// 声明式工作单元(对齐 ABP 的 <c>UnitOfWorkAttribute</c>): 标在类、接口或方法上, 被拦截的调用自动运行在一个工作单元里。
/// <para>方法正常返回即提交, 抛异常即回滚; 嵌套调用复用最外层的工作单元, 只有最外层提交。</para>
/// <para>本特性只是元数据, 真正干活的是 <see cref="UnitOfWorkInterceptor"/>, 由 <see cref="UnitOfWorkInterceptorRegistrar"/> 按它的存在挂上去。</para>
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method | AttributeTargets.Interface, AllowMultiple = false)]
public class UnitOfWorkAttribute : Attribute
{
    /// <summary>
    /// 是否开启数据库事务; 为 <c>null</c> 表示没表态, 由全局默认选项裁决(见 <see cref="UnitOfWorkDefaultOptions.CalculateIsTransactional"/>)
    /// </summary>
    public bool? IsTransactional { get; set; }

    /// <summary>
    /// 命令超时(毫秒); 为 <c>null</c> 表示用全局默认值
    /// </summary>
    public int? Timeout { get; set; }

    /// <summary>
    /// 事务隔离级别; 为 <c>null</c> 表示用全局默认值
    /// </summary>
    public IsolationLevel? IsolationLevel { get; set; }

    /// <summary>
    /// 显式关掉工作单元: 方法上标了它就不开
    /// <para>常用于类上统一标了 <c>[UnitOfWork]</c>、只有个别方法(如只读查询)不开的场合。</para>
    /// </summary>
    public bool IsDisabled { get; set; }

    /// <summary>
    /// 构造器: 不表态是否开事务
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
    /// <param name="isolationLevel">事务隔离级别</param>
    public UnitOfWorkAttribute(bool isTransactional, IsolationLevel isolationLevel)
    {
        IsTransactional = isTransactional;
        IsolationLevel = isolationLevel;
    }

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="isTransactional">是否开启事务</param>
    /// <param name="isolationLevel">事务隔离级别</param>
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
        ArgumentNullException.ThrowIfNull(options);

        if (IsTransactional.HasValue)
        {
            options.IsTransactional = IsTransactional.Value;
        }

        if (IsolationLevel.HasValue)
        {
            options.IsolationLevel = IsolationLevel;
        }

        if (Timeout.HasValue)
        {
            options.Timeout = Timeout;
        }
    }
}
