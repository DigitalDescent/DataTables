using DigitalDescent.DataTables.Abstractions;

namespace DigitalDescent.DataTables.Formats.Dtbl;

/// <summary>
/// DTBL file implemetnation of the <see cref="IDataTableReader"/> interface.
/// </summary>
internal sealed class DtblDataTableReader : IDataTableReader
{
    /// <inheritdoc cref="IDataTableReader.Read(byte[])"/>
    public IReadOnlyDictionary<string, Array> Read(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        var table = new DtblTableData(bytes);
        if (table.Columns.Length == 0 && table.Count != 0)
            throw new InvalidDataException("A column dictionary cannot represent rows without columns.");

        var fields = new Dictionary<string, Array>(table.Columns.Length, StringComparer.OrdinalIgnoreCase);
        foreach (TableColumn column in table.Columns)
        {
            Array values = column.Type switch
            {
                3 or 11 => new uint[table.Count],
                4 => new float[table.Count],
                20 => new ulong[table.Count],
                130 => new string[table.Count],
                _ => throw new NotSupportedException($"Unsupported DTBL column type {column.Type}."),
            };
            for (int row = 0; row < table.Count; row++)
            {
                object value = column.Type switch
                {
                    3 or 11 => table.GetUInt32(row, column),
                    4 => table.GetFloat(row, column),
                    20 => table.GetUInt64(row, column),
                    130 => table.GetString(row, column),
                    _ => throw new NotSupportedException($"Unsupported DTBL column type {column.Type}."),
                };
                values.SetValue(value, row);
            }

            fields.Add(column.Name, values);
        }

        return fields;
    }
}
