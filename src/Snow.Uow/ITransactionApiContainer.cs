namespace Snow.Uow;

/// <summary>
/// 事务 API 容器(对应 ABP 的 <c>ITransactionApiContainer</c>)。
/// </summary>
public interface ITransactionApiContainer
{
    /// <summary>
    /// 按 key 查找事务 API
    /// </summary>
    /// <param name="key">key</param>
    /// <returns>找到返回实例, 否则 <c>null</c></returns>
    ITransactionApi? FindTransactionApi(string key);

    /// <summary>
    /// 登记事务 API
    /// </summary>
    /// <param name="key">key</param>
    /// <param name="api">API 实例</param>
    void AddTransactionApi(string key, ITransactionApi api);

    /// <summary>
    /// 按 key 取或登记事务 API
    /// </summary>
    /// <param name="key">key</param>
    /// <param name="factory">不存在时的工厂</param>
    /// <returns>已有或新建的实例</returns>
    ITransactionApi GetOrAddTransactionApi(string key, Func<ITransactionApi> factory);
}
