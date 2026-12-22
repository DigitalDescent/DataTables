using Panda3D.DataTables.Abstractions;
using Panda3D.DataTables.Attributes;
using System.Reflection;
using System.Text;

namespace Panda3D.DataTables;

/// <summary>
/// Represents a configured <see cref="IDataTable{T}"/> for a specific record type.
/// </summary>
/// <typeparam name="T">Record type sourced</typeparam>
/// <param name="source">Table source used to load the table</param>
/// <param name="path">Path of the table being loaded</param>
internal sealed class DataTable<T>(IDataTableSource source, string path) : IDataTable<T> where T : class, new()
{
    private readonly Lazy<(T[] Entries, Dictionary<uint, T> ById)> _data = new(() => Load(source.Read(path)));

    /// <inheritdoc cref="IDataTable{T}.Entries"/>
    public T[] Entries => _data.Value.Entries;

    /// <inheritdoc cref="IDataTable{T}.GetEntry(ulong)"/>
    public T? GetEntry(ulong id) => id <= uint.MaxValue && _data.Value.ById.TryGetValue((uint)id, out T? entry) ? entry : null;

    /// <summary>
    /// Loads table entries and indexes them by ID.
    /// </summary>
    /// <param name="bytes">The encoded table data.</param>
    /// <returns>An array of entries and a dictionary that maps each entry's ID to the entry.</returns>
    /// <exception cref="InvalidDataException">The table has no ID column or contains a duplicate ID.</exception>
    private static (T[] Entries, Dictionary<uint, T> ById) Load(byte[] bytes)
    {
        var table = new TableData(bytes);
        var columns = table.Columns;
        FieldInfo[] fields = typeof(T).GetFields(BindingFlags.Instance | BindingFlags.Public);
        var bindings = BindFields(fields, columns);
        if (columns.Length == 0 || !string.Equals(columns[0].Name, "ID", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"Table for {typeof(T).Name} has no ID column.");
        }

        var entries = new T[table.Count];
        var entriesById = new Dictionary<uint, T>(table.Count);
        for (int row = 0; row < entries.Length; row++)
        {
            var entry = new T();
            foreach (var binding in bindings)
            {
                if (binding.Field.FieldType.IsArray)
                {
                    Type elementType = binding.Field.FieldType.GetElementType()!;
                    Array values = Array.CreateInstance(elementType, binding.Columns.Length);
                    for (int index = 0; index < binding.Columns.Length; index++)
                    {
                        values.SetValue(ReadValue(table, row, binding.Columns[index], elementType), index);
                    }

                    binding.Field.SetValue(entry, values);
                }
                else
                {
                    binding.Field.SetValue(entry, ReadValue(table, row, binding.Columns[0], binding.Field.FieldType));
                }
            }

            uint id = table.GetUInt32(row, columns[0]);
            if (!entriesById.TryAdd(id, entry))
            {
                throw new InvalidDataException($"Duplicate ID {id} in table for {typeof(T).Name}.");
            }

            entries[row] = entry;
        }

        return (entries, entriesById);
    }

    /// <summary>
    /// Binds fields to matching table columns.
    /// </summary>
    /// <param name="fields">The fields to bind.</param>
    /// <param name="columns">The table columns to bind.</param>
    /// <returns>The field and column bindings.</returns>
    /// <exception cref="InvalidDataException">An array declaration, field count, column match, or unmapped column is invalid.</exception>
    private static List<(FieldInfo Field, TableColumn[] Columns)> BindFields(FieldInfo[] fields, TableColumn[] columns)
    {
        var bindings = new List<(FieldInfo, TableColumn[])>(fields.Length);
        int index = 0;
        foreach (FieldInfo field in fields)
        {
            DataTableFieldArrayAttribute? array = field.GetCustomAttribute<DataTableFieldArrayAttribute>();
            if (field.FieldType.IsArray != (array is not null))
            {
                throw new InvalidDataException($"Invalid array declaration for {typeof(T).Name}.{field.Name}.");
            }

            int count = array is null ? 1 : checked((int)array.Length);
            if (count == 0 || count > columns.Length - index)
            {
                throw new InvalidDataException($"Invalid field count for {typeof(T).Name}.{field.Name}.");
            }

            string expected = field.GetCustomAttribute<DataTableColumnAttribute>()?.Name ?? field.Name;
            Type type = field.FieldType.IsArray ? field.FieldType.GetElementType()! : field.FieldType;
            var selected = new TableColumn[count];
            for (int element = 0; element < count; element++)
            {
                TableColumn column = columns[index++];
                if (!ColumnMatches(expected, column.Name, array is null ? null : element) || !TypeMatches(type, column.Type))
                {
                    throw new InvalidDataException(
                        $"Table column {column.Name} ({column.Type}) does not match {typeof(T).Name}.{field.Name} ({type.Name}).");
                }

                selected[element] = column;
            }

            bindings.Add((field, selected));
        }

        if (index != columns.Length)
        {
            throw new InvalidDataException($"Table for {typeof(T).Name} has {columns.Length - index} unmapped columns.");
        }

        return bindings;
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
                {
                    result.Append(char.ToUpperInvariant(character));
                }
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
    /// Determines whether a .NET type matches a native data table type.
    /// </summary>
    /// <param name="type">The .NET type to compare.</param>
    /// <param name="nativeType">The native data table type identifier.</param>
    /// <returns><see langword="true"/> if the .NET type matches the native type; otherwise, <see langword="false"/>.</returns>
    private static bool TypeMatches(Type type, uint nativeType) =>
        nativeType switch
        {
            3 => type == typeof(uint) || type.IsEnum,
            4 => type == typeof(float),
            11 => type == typeof(bool) || type == typeof(uint),
            20 => type == typeof(ulong),
            130 => type == typeof(string),
            _ => false,
        };

    /// <summary>
    /// Reads and converts a table value for a specified row and column.
    /// </summary>
    /// <param name="table">The table containing the value.</param>
    /// <param name="row">The zero-based index of the row.</param>
    /// <param name="column">The column that identifies the value and its native type.</param>
    /// <param name="type">The requested CLR type of the value.</param>
    /// <returns>The converted table value.</returns>
    /// <exception cref="InvalidDataException">The column type is unsupported.</exception>
    private static object ReadValue(TableData table, int row, TableColumn column, Type type)
    {
        if (type.IsEnum)
            return Enum.ToObject(type, table.GetUInt32(row, column));

        return column.Type switch
        {
            3 => table.GetUInt32(row, column),
            4 => table.GetFloat(row, column),
            11 when type == typeof(bool) => table.GetUInt32(row, column) != 0,
            11 => table.GetUInt32(row, column),
            20 => table.GetUInt64(row, column),
            130 => table.GetString(row, column),
            _ => throw new InvalidDataException($"Unsupported table column type {column.Type}."),
        };
    }
}
