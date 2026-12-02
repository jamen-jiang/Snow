using System.Data;

namespace Snow.Uow;

/// <summary>
/// 工作单元选项(对应 ABP 的 <c>AbpUnitOfWorkOptions</c>): 决定本次工作单元是否开启事务、用哪个隔离级别、命令超时多少
/// <para>这里只描述"这一次"的取值; 全局默认值在 <see cref="UnitOfWorkDefaultOptions"/> 里, 由 <see cref="SnowUnitOfWork.Initialize"/> 补齐。</para>
/// </summary>
public sealed class UnitOfWorkOptions
{
    /// <summary>
    /// 是否开启数据库事务
    /// <para>默认 <see langword="false"/> 与 ABP 一致: 真正取什么值由 <see cref="UnitOfWorkAttribute"/> 与
    /// <see cref="UnitOfWorkDefaultOptions.CalculateIsTransactional"/> 决定, 不是这里拍板。</para>
    /// </summary>
    public bool IsTransactional { get; set; }

    /// <summary>
    /// 事务隔离级别; 为 <c>null</c> 时用数据库默认级别
    /// </summary>
    public IsolationLevel? IsolationLevel { get; set; }

    /// <summary>
    /// 命令超时(毫秒); 为 <c>null</c> 时用数据库默认超时
    /// </summary>
    public int? Timeout { get; set; }

    /// <summary>
    /// 构造器
    /// </summary>
    public UnitOfWorkOptions()
    {
    }

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="isTransactional">是否开启事务</param>
    /// <param name="isolationLevel">隔离级别; 为 <c>null</c> 时用数据库默认级别</param>
    /// <param name="timeout">命令超时(毫秒); 为 <c>null</c> 时用数据库默认超时</param>
    public UnitOfWorkOptions(bool isTransactional = false, IsolationLevel? isolationLevel = null, int? timeout = null)
    {
        IsTransactional = isTransactional;
        IsolationLevel = isolationLevel;
        Timeout = timeout;
    }

    /// <summary>
    /// 复制一份: 默认值补齐会改写选项对象, 复制后再改才不会污染调用方传进来的实例
    /// </summary>
    /// <returns>新选项</returns>
    public UnitOfWorkOptions Clone()
    {
        return new UnitOfWorkOptions
        {
            IsTransactional = IsTransactional,
            IsolationLevel = IsolationLevel,
            Timeout = Timeout,
        };
    }
}
