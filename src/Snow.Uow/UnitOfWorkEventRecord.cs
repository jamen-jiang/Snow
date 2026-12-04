namespace Snow.Uow;

/// <summary>
/// 工作单元事件记录(对应 ABP 的 <c>UnitOfWorkEventRecord</c>)。
/// </summary>
public class UnitOfWorkEventRecord
{
    /// <summary>
    /// 事件实例
    /// </summary>
    public object EventData { get; }

    /// <summary>
    /// 事件类型
    /// </summary>
    public Type EventType { get; }

    /// <summary>
    /// 全局递增序号
    /// </summary>
    public long EventOrder { get; protected set; }

    /// <summary>
    /// 是否走 Outbox
    /// </summary>
    public bool UseOutbox { get; }

    /// <summary>
    /// 额外属性
    /// </summary>
    public Dictionary<string, object> Properties { get; } = new();

    /// <summary>
    /// 构造器
    /// </summary>
    /// <param name="eventType">事件类型</param>
    /// <param name="eventData">事件实例</param>
    /// <param name="eventOrder">全局递增序号</param>
    /// <param name="useOutbox">是否走 Outbox</param>
    public UnitOfWorkEventRecord(Type eventType, object eventData, long eventOrder, bool useOutbox = true)
    {
        EventType = eventType;
        EventData = eventData;
        EventOrder = eventOrder;
        UseOutbox = useOutbox;
    }

    /// <summary>
    /// 设置事件序号
    /// </summary>
    /// <param name="order">序号</param>
    public void SetOrder(long order)
    {
        EventOrder = order;
    }
}
