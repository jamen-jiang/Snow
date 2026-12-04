using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Snow.Uow;

/// <summary>
/// 工作单元服务集合扩展(对应 ABP 的 <c>UnitOfWorkCollectionExtensions</c>)。
/// </summary>
public static class UnitOfWorkCollectionExtensions
{
    /// <summary>
    /// 把工作单元管理器替换成永远不开事务的实现
    /// </summary>
    /// <param name="services">服务集合</param>
    /// <returns>服务集合</returns>
    public static IServiceCollection AddAlwaysDisableUnitOfWorkTransaction(this IServiceCollection services)
    {
        return services.Replace(ServiceDescriptor.Singleton<IUnitOfWorkManager, AlwaysDisableTransactionsUnitOfWorkManager>());
    }
}
