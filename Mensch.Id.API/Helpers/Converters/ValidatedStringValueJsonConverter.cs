using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mensch.Id.API.Helpers.Converters;

public class ValidatedStringValueJsonConverter<T> : JsonConverter<T> where T : struct, IValidatedStringValue<T>
{
    public override T Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            throw new JsonException($"{typeof(T).Name} must not be null");
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException($"Expected string for {typeof(T).Name}, but got {reader.TokenType}");
        var value = reader.GetString();
        try
        {
            return T.Parse(value);
        }
        catch (ArgumentException exception)
        {
            throw new JsonException(exception.Message, exception);
        }
    }

    public override void Write(
        Utf8JsonWriter writer,
        T value,
        JsonSerializerOptions options)
    {
        if (value.Value == null)
        {
            writer.WriteNullValue();
            return;
        }
        writer.WriteStringValue(value.Value);
    }
}
