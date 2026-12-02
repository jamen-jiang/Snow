using System.Data;
using Snow.Exceptions;

namespace Snow.Uow;

/// <summary>
/// 工作单元全局默认选项(对应 ABP 的 <c>AbpUnitOfWorkDefaultOptions</c>):
/// 单次选项没写隔离级别/超时的时候用这里的值补齐, 是否开事务也在这里做最终裁决
/// </summary>
public sealed class UnitOfWorkDefaultOptions
{
    /// <summary>
    /// 没有显式声明是否开事务时的取舍方式, 默认 <see cref="UnitOfWorkTransactionBehavior.Auto"/>
    /// </summary>
    public UnitOfWorkTransactionBehavior TransactionBehavior { get; set; } = UnitOfWorkTransactionBehavior.Auto;

    /// <summary>
    /// 默认隔离级别; 为 <c>null</c> 时用数据库默认级别
    /// </summary>
    public IsolationLevel? IsolationLevel { get; set; }

    /// <summary>
    /// 默认命令超时(毫秒); 为 <c>null</c> 时用数据库默认超时
    /// </summary>
    public int? Timeout { get; set; }

    /// <summary>
    /// 用全局默认值补齐单次选项里留空的部分(只补隔离级别与超时, 不动是否开事务)
    /// </summary>
    /// <param name="options">单次选项</param>
    /// <returns>补好之后的同一个实例</returns>
    internal UnitOfWorkOptions Normalize(UnitOfWorkOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.IsolationLevel ??= IsolationLevel;
        options.Timeout ??= Timeout;

        return options;
    }

    /// <summary>
    /// 裁决这次调用到底开不开事务
    /// </summary>
    /// <param name="autoValue">Auto 时的推断结果</param>
    /// <returns>是否开启事务</returns>
    /// <exception cref="SnowException">事务取舍方式不是已知取值</exception>
    public bool CalculateIsTransactional(bool autoValue)
    {
        return TransactionBehavior switch
        {
            UnitOfWorkTransactionBehavior.Enabled => true,
            UnitOfWorkTransactionBehavior.Disabled => false,
            UnitOfWorkTransactionBehavior.Auto => autoValue,
            _ => throw new SnowException("未知的事务取舍方式: " + TransactionBehavior),
        };
    }
}
