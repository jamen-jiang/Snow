using System.Text;
using Snow.DependencyInjection;
using Snow.Json;

namespace Snow.Caching;

/// <summary>
/// 基于 Snow.Json 的 UTF-8 JSON 缓存值序列化器
/// </summary>
[TransientService]
public class Utf8JsonDistributedCacheSerializer : IDistributedCacheSerializer
{
    /// <summary>
    /// JSON 序列化器
    /// </summary>
    protected ISnowJsonSerializer JsonSerializer { get; }

    /// <summary>
    /// 构造器
    /// </summary>
    public Utf8JsonDistributedCacheSerializer(ISnowJsonSerializer jsonSerializer)
    {
        ArgumentNullException.ThrowIfNull(jsonSerializer);

        JsonSerializer = jsonSerializer;
    }

    /// <inheritdoc />
    public byte[] Serialize<T>(T obj)
    {
        return JsonSerializer.SerializeToUtf8Bytes(obj, typeof(T));
    }

    /// <inheritdoc />
    public T Deserialize<T>(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);

        return JsonSerializer.Deserialize<T>(Encoding.UTF8.GetString(bytes))!;
    }
}
