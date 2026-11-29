using System.Threading.Tasks;
using StackExchange.Redis;

namespace Snow.Caching.StackExchangeRedis;

/// <summary>
/// Redis 批量读取辅助扩展(对应 ABP 的 AbpRedisExtensions)。
/// </summary>
public static class SnowRedisExtensions
{
    public static RedisValue[][] HashMemberGetMany(
        this IDatabase cache,
        RedisKey[] keys,
        RedisValue[] fields)
    {
        var results = new RedisValue[keys.Length][];

        for (var i = 0; i < keys.Length; i++)
        {
            results[i] = cache.HashGet(keys[i], fields);
        }

        return results;
    }

    public async static Task<RedisValue[][]> HashMemberGetManyAsync(
        this IDatabase cache,
        RedisKey[] keys,
        RedisValue[] fields)
    {
        var tasks = new Task<RedisValue[]>[keys.Length];

        for (var i = 0; i < keys.Length; i++)
        {
            tasks[i] = cache.HashGetAsync(keys[i], fields);
        }

        return await Task.WhenAll(tasks);
    }
}
