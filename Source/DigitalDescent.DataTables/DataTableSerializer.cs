using DigitalDescent.DataTables.Abstractions.Attributes;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace DigitalDescent.DataTables;

/// <summary>
/// Maps public model fields to format-independent column dictionaries.
/// </summary>
/// <typeparam name="T">The record type.</typeparam>
internal static class DataTableSerializer<T> where T : class, new()
{
    /// <summary>
    /// Reads table columns into an array of model instances.
    /// </summary>
    /// <param name="columns">The column names and their values.</param>
    /// <returns>An array containing one model instance per table row.</returns>
    /// <exception cref="InvalidDataException">A column name or array is invalid, column lengths differ, or a column cannot be mapped to a model field.</exception>
    internal static T[] Read(IReadOnlyDictionary<string, Array> columns)
    {
        ArgumentNullException.ThrowIfNull(columns);
        int? rowCount = null;
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var column in columns)
        {
            if (string.IsNullOrEmpty(column.Key) || !names.Add(column.Key))
                throw new InvalidDataException($"Invalid or duplicate table column {column.Key}.");

            if (column.Value is null || !column.Value.GetType().IsSZArray)
                throw new InvalidDataException($"Column {column.Key} must be a non-null, zero-based, one-dimensional array.");

            rowCount ??= column.Value.Length;
            if (column.Value.Length != rowCount)
                throw new InvalidDataException($"Column {column.Key} has a different row count.");
        }

        var bindings = new List<(FieldInfo Field, Type Type, Array[] Columns)>();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var model in ModelFields())
        {
            var selected = new Array[model.Count];
            for (int element = 0; element < model.Count; element++)
            {
                var matches = columns
                    .Where(column => ColumnMatches(model.Name, column.Key, model.Field.FieldType.IsArray ? element : null))
                    .ToArray();

                if (matches.Length != 1 || !used.Add(matches[0].Key) || !TypeMatches(model.Type, matches[0].Value.GetType().GetElementType()!))
                    throw new InvalidDataException($"Missing, ambiguous, or incompatible column for {typeof(T).Name}.{model.Field.Name}.");

                selected[element] = matches[0].Value;
            }

            bindings.Add((model.Field, model.Type, selected));
        }

        if (used.Count != columns.Count)
            throw new InvalidDataException($"Table for {typeof(T).Name} has {columns.Count - used.Count} unmapped columns.");

        var entries = new T[rowCount ?? 0];
        for (int row = 0; row < entries.Length; row++)
        {
            var entry = new T();
            foreach (var binding in bindings)
            {
                if (binding.Field.FieldType.IsArray)
                {
                    Array values = Array.CreateInstance(binding.Type, binding.Columns.Length);
                    for (int element = 0; element < binding.Columns.Length; element++)
                        values.SetValue(ReadValue(binding.Columns[element].GetValue(row), binding.Type), element);

                    binding.Field.SetValue(entry, values);
                }
                else
                {
                    binding.Field.SetValue(entry, ReadValue(binding.Columns[0].GetValue(row), binding.Type));
                }
            }

            entries[row] = entry;
        }

        return entries;
    }

    internal static IReadOnlyDictionary<string, Array> Write(T[] entries)
    {
        var columns = new Dictionary<string, Array>(StringComparer.OrdinalIgnoreCase);
        foreach (var model in ModelFields())
        {
            Type type = model.Type.IsEnum ? typeof(uint) : model.Type;
            var values = new Array[model.Count];
            for (int element = 0; element < model.Count; element++)
            {
                string name = model.Field.FieldType.IsArray ? model.Name + element.ToString(CultureInfo.InvariantCulture) : model.Name;
                values[element] = Array.CreateInstance(type, entries.Length);
                if (!columns.TryAdd(name, values[element]))
                    throw new InvalidDataException($"Duplicate table column {name}.");
            }

            for (int row = 0; row < entries.Length; row++)
            {
                T entry = entries[row] ?? throw new InvalidDataException($"Null table record at row {row}.");
                object? value = model.Field.GetValue(entry);
                Array? array = null;
                if (model.Field.FieldType.IsArray)
                {
                    array = value as Array;
                    if (array is null || array.Length != model.Count)
                        throw new InvalidDataException($"Invalid array length for {typeof(T).Name}.{model.Field.Name} at row {row}.");
                }

                for (int element = 0; element < model.Count; element++)
                {
                    object? cell = array is null ? value : array.GetValue(element);
                    values[element].SetValue(model.Type.IsEnum ? EnumBits(cell!) : cell, row);
                }
            }
        }

        if (columns.Count == 0 && entries.Length != 0)
            throw new InvalidDataException("A column dictionary cannot represent rows without columns.");

        return columns;
    }

    /// <summary>
    /// Enumerates the public instance fields on the model type and resolves their table column metadata.
    /// </summary>
    /// <returns>An enumerable of field metadata containing the field, column name, element type, and field count.</returns>
    /// <exception cref="InvalidDataException">A field declaration, field count, or column name is invalid.</exception>
    private static IEnumerable<(FieldInfo Field, string Name, Type Type, int Count)> ModelFields()
    {
        foreach (FieldInfo field in typeof(T).GetFields(BindingFlags.Instance | BindingFlags.Public))
        {
            DataTableFieldArrayAttribute? array = field.GetCustomAttribute<DataTableFieldArrayAttribute>();
            if (field.IsInitOnly || field.FieldType.IsArray != (array is not null) || (field.FieldType.IsArray && !field.FieldType.IsSZArray))
                throw new InvalidDataException($"Invalid field declaration for {typeof(T).Name}.{field.Name}.");

            int count = array is null ? 1 : checked((int)array.Length);
            if (count == 0)
                throw new InvalidDataException($"Invalid field count for {typeof(T).Name}.{field.Name}.");

            string name = field.GetCustomAttribute<DataTableColumnAttribute>()?.Name ?? field.Name;
            if (string.IsNullOrEmpty(name) || name.Contains('\0'))
                throw new InvalidDataException($"Invalid column name for {typeof(T).Name}.{field.Name}.");

            Type type = field.FieldType.IsArray ? field.FieldType.GetElementType()! : field.FieldType;
            yield return (field, name, type, count);
        }
    }

    /// <summary>
    /// Converts an enumeration value to its 32-bit representation.
    /// </summary>
    /// <param name="value">The enumeration value to convert.</param>
    /// <returns>The 32-bit unsigned representation of the enumeration value.</returns>
    /// <exception cref="InvalidDataException">The enumeration value cannot be represented by a 32-bit column.</exception>
    internal static uint EnumBits(object value)
    {
        Type underlying = Enum.GetUnderlyingType(value.GetType());
        uint bits = underlying == typeof(ulong)
            ? checked((uint)Convert.ToUInt64(value, CultureInfo.InvariantCulture))
            : unchecked((uint)Convert.ToInt64(value, CultureInfo.InvariantCulture));

        if (!value.Equals(Enum.ToObject(value.GetType(), bits)))
            throw new InvalidDataException($"Enum value {value} cannot be represented by a 32-bit column.");
        return bits;
    }

    /// <summary>
    /// Determines whether an expected column name matches an actual column name.
    /// </summary>
    /// <remarks>Matching ignores underscores and is case-insensitive.</remarks>
    /// <param name="expected">The model column name to match.</param>
    /// <param name="actual">The actual column name to compare.</param>
    /// <param name="element">The expected numeric element index, or null for an exact match.</param>
    /// <returns>true when the names match, including a valid indexed or pluralized name; otherwise false.</returns>
    private static bool ColumnMatches(string expected, string actual, int? element)
    {
        static string Normalize(string value)
        {
            var result = new StringBuilder(value.Length);
            foreach (char character in value)
            {
                if (character != '_')
                    result.Append(char.ToUpperInvariant(character));
            }

            return result.ToString();
        }

        string modelName = Normalize(expected);
        string columnName = Normalize(actual);
        if (element is null)
            return modelName == columnName;

        return MatchesIndexed(modelName) ||
            (modelName.EndsWith('S') && MatchesIndexed(modelName[..^1])) ||
            (modelName.EndsWith("ES", StringComparison.Ordinal) && MatchesIndexed(modelName[..^2]));

        bool MatchesIndexed(string name)
        {
            int digits = columnName.Length - name.Length;
            if (digits <= 0)
                return false;
            for (int split = 0; split <= name.Length; split++)
            {
                if (columnName.AsSpan(0, split).SequenceEqual(name.AsSpan(0, split)) &&
                    columnName.AsSpan(split + digits).SequenceEqual(name.AsSpan(split)) &&
                    int.TryParse(columnName.AsSpan(split, digits), out int index) && index == element)
                    return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Determines whether a model type is compatible with a column type.
    /// </summary>
    /// <remarks>An enum can match <see cref="uint"/>. Boolean values and unsigned integers can also match one
    /// another.</remarks>
    /// <param name="modelType">The type represented by the model property.</param>
    /// <param name="columnType">The type represented by the data table column.</param>
    /// <returns><see langword="true"/> when the types match or are supported as enum, boolean, or unsigned integer equivalents;
    /// otherwise, <see langword="false"/>.</returns>
    private static bool TypeMatches(Type modelType, Type columnType) =>
        modelType == columnType ||
        (modelType.IsEnum && columnType == typeof(uint)) ||
        (modelType == typeof(bool) && columnType == typeof(uint)) ||
        (modelType == typeof(uint) && columnType == typeof(bool));

    /// <summary>
    /// Converts a table value to the requested type.
    /// </summary>
    /// <param name="value">The table value to convert.</param>
    /// <param name="type">The target type.</param>
    /// <returns>The converted value, or <see langword="null"/> when the value is null and the target type is nullable.</returns>
    /// <exception cref="InvalidDataException">The value is null and the target type is a value type.</exception>
    private static object? ReadValue(object? value, Type type)
    {
        if (value is null)
        {
            if (type.IsValueType)
                throw new InvalidDataException($"Null table value for {type.Name}.");

            return null;
        }

        if (type.IsEnum && value is uint bits)
            return Enum.ToObject(type, bits);

        if (type == typeof(bool) && value is uint number)
            return number != 0;

        if (type == typeof(uint) && value is bool flag)
            return flag ? 1u : 0u;

        return value;
    }
}
