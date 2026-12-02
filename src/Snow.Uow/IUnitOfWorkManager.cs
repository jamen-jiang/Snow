namespace Snow.Uow;

/// <summary>
/// 工作单元管理器: 负责开启工作单元并暴露当前环境工作单元
/// </summary>
public interface IUnitOfWorkManager
{
    /// <summary>
    /// 当前环境工作单元, 没有则为 null
    /// <para>会跳过预留的、已提交的、已释放的工作单元(对齐 ABP 的 <c>GetCurrentByChecking</c>)。</para>
    /// </summary>
    IUnitOfWork? Current { get; }

    /// <summary>
    /// 开启工作单元: 已有环境工作单元且未要求新建时直接复用
    /// </summary>
    /// <param name="options">选项; 缺省项由全局默认值补齐</param>
    /// <param name="requiresNew">为 <see langword="true"/> 时忽略外层, 强制新开一个</param>
    /// <returns>工作单元</returns>
    IUnitOfWork Begin(UnitOfWorkOptions options, bool requiresNew = false);

    /// <summary>
    /// 按名字预留一个工作单元(对齐 ABP): 之后的 <see cref="TryBeginReserved"/> 拿它当外层, 而不是再开一个新的
    /// </summary>
    /// <param name="reservationName">预留名</param>
    /// <param name="requiresNew">为 <see langword="true"/> 时即使已有同名预留也新开一个</param>
    /// <returns>工作单元</returns>
    IUnitOfWork Reserve(string reservationName, bool requiresNew = false);

    /// <summary>
    /// 认领预留的工作单元, 认领不到就抛异常
    /// </summary>
    /// <param name="reservationName">预留名</param>
    /// <param name="options">认领后写入的选项</param>
    void BeginReserved(string reservationName, UnitOfWorkOptions options);

    /// <summary>
    /// 尝试认领预留的工作单元
    /// </summary>
    /// <param name="reservationName">预留名</param>
    /// <param name="options">认领后写入的选项</param>
    /// <returns>认领到返回 <see langword="true"/></returns>
    bool TryBeginReserved(string reservationName, UnitOfWorkOptions options);
}
