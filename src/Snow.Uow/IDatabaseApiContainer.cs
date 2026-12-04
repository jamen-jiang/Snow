using Snow.DependencyInjection;

namespace Snow.Uow;

/// <summary>
/// 数据库 API 容器(对应 ABP 的 <c>IDatabaseApiContainer</c>)。
/// </summary>
public interface IDatabaseApiContainer : IServiceProviderAccessor
{
    /// <summary>
    /// 按 key 查找数据库 API
    /// </summary>
    /// <param name="key">key</param>
    /// <returns>找到返回实例, 否则 <c>null</c></returns>
    IDatabaseApi? FindDatabaseApi(string key);

    /// <summary>
    /// 登记数据库 API
    /// </summary>
    /// <param name="key">key</param>
    /// <param name="api">API 实例</param>
    void AddDatabaseApi(string key, IDatabaseApi api);

    /// <summary>
    /// 按 key 取或登记数据库 API
    /// </summary>
    /// <param name="key">key</param>
    /// <param name="factory">不存在时的工厂</param>
    /// <returns>已有或新建的实例</returns>
    IDatabaseApi GetOrAddDatabaseApi(string key, Func<IDatabaseApi> factory);
}
