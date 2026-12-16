using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace G3MM4.Inference
{
    /// <summary>
    /// Converters that give <see cref="LenientJson"/> JsonUtility's tolerance of mistyped values:
    /// a member whose JSON token does not fit its C# type (a string for a float, a number for a
    /// string, <c>null</c> for a float) gets the type's default instead of failing the parse. On
    /// the phone's prompt + retry path a throw would cost a full extra generation.
    /// </summary>
    internal static class LenientJsonConverters
    {
        public static IEnumerable<JsonConverter> All()
        {
            yield return new Tolerant<float>(r => r.TryGetDouble(out double d) ? (true, (float)d) : (false, 0f));
            yield return new Tolerant<double>(r => r.TryGetDouble(out double d) ? (true, d) : (false, 0d));
            yield return new Tolerant<int>(r => ReadIntegral(ref r, int.MinValue, int.MaxValue, out long v) ? (true, (int)v) : (false, 0));
            yield return new Tolerant<long>(r => ReadIntegral(ref r, long.MinValue, long.MaxValue, out long v) ? (true, v) : (false, 0L));
            yield return new TolerantBool();
            yield return new TolerantString();
            yield return new TolerantStringArray();
        }

        // A whole number written as 3.0 still reads as 3; a fraction or an out-of-range value does not.
        private static bool ReadIntegral(ref Utf8JsonReader reader, long min, long max, out long value)
        {
            value = 0;
            if (reader.TryGetInt64(out value)) return value >= min && value <= max;
            if (!reader.TryGetDouble(out double d) || d != Math.Floor(d) || d < min || d > max) return false;
            value = (long)d;
            return true;
        }

        private delegate (bool Ok, T Value) NumberReader<T>(Utf8JsonReader reader);

        private sealed class Tolerant<T> : JsonConverter<T> where T : struct
        {
            private readonly NumberReader<T> _read;
            public Tolerant(NumberReader<T> read) => _read = read;

            public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                if (reader.TokenType == JsonTokenType.Number)
                {
                    var (ok, value) = _read(reader);
                    return ok ? value : default;
                }
                reader.Skip();
                return default;
            }

            public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
                JsonSerializer.Serialize(writer, value);
        }

        private sealed class TolerantBool : JsonConverter<bool>
        {
            public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                if (reader.TokenType == JsonTokenType.True) return true;
                reader.Skip();
                return false;
            }

            public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) =>
                writer.WriteBooleanValue(value);
        }

        private sealed class TolerantString : JsonConverter<string>
        {
            public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                if (reader.TokenType == JsonTokenType.String) return reader.GetString();
                reader.Skip();
                return null;
            }

            public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
                writer.WriteStringValue(value);
        }

        /// <summary>Keeps the string elements of an array; anything else leaves the member null.</summary>
        private sealed class TolerantStringArray : JsonConverter<string[]>
        {
            public override string[] Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                if (reader.TokenType != JsonTokenType.StartArray)
                {
                    reader.Skip();
                    return null;
                }

                var items = new List<string>();
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    if (reader.TokenType == JsonTokenType.String) items.Add(reader.GetString());
                    else reader.Skip();
                }
                return items.ToArray();
            }

            public override void Write(Utf8JsonWriter writer, string[] value, JsonSerializerOptions options) =>
                JsonSerializer.Serialize(writer, value);
        }
    }
}
