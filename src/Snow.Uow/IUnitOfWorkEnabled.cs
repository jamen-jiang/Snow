namespace Snow.Uow;

/// <summary>
/// 空标记接口(对应 ABP 的 <c>IUnitOfWorkEnabled</c>): 实现它的类型, 每个公开方法都自动包一个工作单元,
/// 不用逐个方法标 <see cref="UnitOfWorkAttribute"/>
/// </summary>
public interface IUnitOfWorkEnabled
{
}
