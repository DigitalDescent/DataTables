using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DigitalDescent.DataTables.Formats.Newtonsoft;

/// <summary>
/// Defines the shared, typed column document used by JSON and BSON.
/// </summary>
internal static class JsonColumnDocument
{
    internal static JObject Write(IReadOnlyDictionary<string, Array> fields)
    {
        ArgumentNullException.ThrowIfNull(fields);
        var columns = new JArray();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int? count = null;
        foreach (var field in fields)
        {
            ValidateName(field.Key, names);
            if (field.Value is null || !field.Value.GetType().IsSZArray)
                throw new InvalidDataException($"Column {field.Key} must be a non-null, zero-based, one-dimensional array.");
            ValidateCount(field.Value.Length, ref count);
            string type = field.Value switch
            {
                uint[] => "uint32",
                float[] => "single",
                bool[] => "boolean",
                ulong[] => "uint64",
                string[] => "string",
                _ => throw new NotSupportedException($"Unsupported column array type {field.Value.GetType().Name}."),
            };
            var values = new JArray();
            foreach (object? value in field.Value)
            {
                values.Add(value switch
                {
                    uint number => new JValue(number),
                    float number => new JValue(number.ToString("R", CultureInfo.InvariantCulture)),
                    bool flag => new JValue(flag),
                    ulong number => new JValue(number.ToString(CultureInfo.InvariantCulture)),
                    string text => new JValue(text),
                    null when type == "string" => JValue.CreateNull(),
                    _ => throw new InvalidDataException($"Invalid value in column {field.Key}."),
                });
            }

            columns.Add(new JObject { ["name"] = field.Key, ["type"] = type, ["values"] = values });
        }

        return new JObject { ["columns"] = columns };
    }

    internal static IReadOnlyDictionary<string, Array> Read(JsonReader reader)
    {
        var document = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
        if (reader.Read())
            throw new InvalidDataException("Unexpected content after the column document.");
        if (document.Count != 1 || document["columns"] is not JArray columns)
            throw new InvalidDataException("Expected a document containing a columns array.");

        var fields = new Dictionary<string, Array>(StringComparer.OrdinalIgnoreCase);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int? count = null;
        foreach (JToken token in columns)
        {
            if (token is not JObject column || column.Count != 3 ||
                column["name"]?.Type != JTokenType.String || column["type"]?.Type != JTokenType.String ||
                column["values"] is not JArray values)
                throw new InvalidDataException("Expected column name, type, and values properties.");
            string name = column["name"]!.Value<string>()!;
            ValidateName(name, names);
            ValidateCount(values.Count, ref count);
            Array data = column["type"]!.Value<string>() switch
            {
                "uint32" => values.Select(ReadUInt32).ToArray(),
                "single" => values.Select(ReadSingle).ToArray(),
                "boolean" => values.Select(ReadBoolean).ToArray(),
                "uint64" => values.Select(ReadUInt64).ToArray(),
                "string" => values.Select(ReadString).ToArray(),
                string type => throw new NotSupportedException($"Unsupported column type {type}."),
                _ => throw new InvalidDataException("Missing column type."),
            };
            fields.Add(name, data);
        }

        return fields;
    }

    private static void ValidateName(string name, HashSet<string> names)
    {
        if (string.IsNullOrEmpty(name) || name.Contains('\0') || !names.Add(name))
            throw new InvalidDataException($"Invalid or duplicate table column {name}.");
    }

    private static void ValidateCount(int length, ref int? count)
    {
        count ??= length;
        if (length != count)
            throw new InvalidDataException("Table columns must have equal row counts.");
    }

    private static uint ReadUInt32(JToken value)
    {
        if (value.Type == JTokenType.Integer && uint.TryParse(value.ToString(Formatting.None),
            NumberStyles.None, CultureInfo.InvariantCulture, out uint number))
            return number;
        throw new InvalidDataException("Expected an unsigned 32-bit integer column value.");
    }

    private static ulong ReadUInt64(JToken value)
    {
        if (value.Type == JTokenType.String && ulong.TryParse(value.Value<string>(),
            NumberStyles.None, CultureInfo.InvariantCulture, out ulong number))
            return number;
        throw new InvalidDataException("Expected an unsigned 64-bit integer column value encoded as a string.");
    }

    private static float ReadSingle(JToken value)
    {
        if (value.Type == JTokenType.String && float.TryParse(value.Value<string>(),
            NumberStyles.Float, CultureInfo.InvariantCulture, out float number))
        {
            if (!float.IsInfinity(number) || value.Value<string>() is "Infinity" or "-Infinity")
                return number;
        }

        throw new InvalidDataException("Expected a single-precision column value encoded as an invariant string.");
    }

    private static bool ReadBoolean(JToken value) => value.Type == JTokenType.Boolean
        ? value.Value<bool>() : throw new InvalidDataException("Expected a Boolean column value.");

    private static string? ReadString(JToken value) => value.Type switch
    {
        JTokenType.String => value.Value<string>(),
        JTokenType.Null => null,
        _ => throw new InvalidDataException("Expected a string or null column value."),
    };
}
