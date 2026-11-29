using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Snow.Json.SystemTextJson.JsonConverters;

/// <summary>
/// 字符串转 Guid 转换器(对应 ABP 的 <c>AbpStringToGuidConverter</c>)。
/// </summary>
public class SnowStringToGuidConverter : JsonConverter<Guid>
{
    /// <inheritdoc />
    public override Guid Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            string? guidString = reader.GetString();
            string[] formats = { "N", "D", "B", "P", "X" };
            foreach (string format in formats)
            {
                if (Guid.TryParseExact(guidString, format, out Guid guid))
                {
                    return guid;
                }
            }
        }

        return reader.GetGuid();
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, Guid value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value);
    }
}
