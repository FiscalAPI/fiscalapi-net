using Newtonsoft.Json;
using System;
using System.Globalization;

namespace Fiscalapi.Common
{
    public class DecimalJsonConverter : JsonConverter<decimal>
    {
        public override decimal ReadJson(JsonReader reader, Type objectType, decimal existingValue,
            bool hasExistingValue, JsonSerializer serializer)
        {
            return Convert.ToDecimal(reader.Value);
        }

        public override void WriteJson(JsonWriter writer, decimal value, JsonSerializer serializer)
        {
            writer.WriteRawValue(ToJsonNumber(value));
        }

        // Un entero va sin decimales: 1.0 se escribe 1.
        internal static string ToJsonNumber(decimal value) =>
            value == Math.Floor(value) ? value.ToString("0") : value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// <see cref="DecimalJsonConverter"/> para un decimal opcional: un null se lee y se escribe como null, nunca como 0.
    /// </summary>
    public class NullableDecimalJsonConverter : JsonConverter<decimal?>
    {
        public override decimal? ReadJson(JsonReader reader, Type objectType, decimal? existingValue,
            bool hasExistingValue, JsonSerializer serializer)
        {
            return reader.Value == null ? (decimal?)null : Convert.ToDecimal(reader.Value);
        }

        public override void WriteJson(JsonWriter writer, decimal? value, JsonSerializer serializer)
        {
            if (value.HasValue)
                writer.WriteRawValue(DecimalJsonConverter.ToJsonNumber(value.Value));
            else
                writer.WriteNull();
        }
    }
}