using DigitalDescent.DataTables.Abstractions;
using System.Text;

namespace DigitalDescent.DataTables.Formats.Dtbl;

/// <summary>
/// DTB file implemenation of the <see cref="IDataTableWriter"/> interface.
/// </summary>
internal sealed class DtblDataTableWriter : IDataTableWriter
{
    /// <inheritdoc cref="IDataTableWriter.Write(IReadOnlyDictionary{string, Array})"/>
    public byte[] Write(IReadOnlyDictionary<string, Array> fields)
    {
        ArgumentNullException.ThrowIfNull(fields);
        var columns = new List<TableColumn>(fields.Count);
        var values = new List<Array>(fields.Count);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        int recordSize = 0;
        int? rowCount = null;

        foreach (var field in fields)
        {
            if (string.IsNullOrEmpty(field.Key) || field.Key.Contains('\0') || !names.Add(field.Key))
                throw new InvalidDataException($"Invalid or duplicate table column {field.Key}.");

            if (field.Value is null || !field.Value.GetType().IsSZArray)
                throw new InvalidDataException($"Column {field.Key} must be a non-null, zero-based, one-dimensional array.");

            rowCount ??= field.Value.Length;
            if (field.Value.Length != rowCount)
                throw new InvalidDataException($"Column {field.Key} has a different row count.");

            uint nativeType = GetNativeType(field.Value.GetType().GetElementType()!);
            int size = nativeType is 20 or 130 ? 8 : 4;
            if (size == 8)
                recordSize = Align(recordSize);

            columns.Add(new TableColumn(field.Key, nativeType, recordSize));
            values.Add(field.Value);
            recordSize = checked(recordSize + size);
        }

        int count = rowCount ?? 0;
        recordSize = Align(recordSize);

        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.Unicode, leaveOpen: true);
        int namesOffset = checked(DtblTableData.HeaderSize + (columns.Count * DtblTableData.ColumnSize) + (columns.Count % 2 == 1 ? 8 : 0));

        stream.SetLength(namesOffset);
        stream.Position = namesOffset;
        for (int index = 0; index < columns.Count; index++)
        {
            TableColumn column = columns[index];
            long nameOffset = stream.Position;

            WriteString(writer, column.Name);
            long end = stream.Position;

            stream.Position = DtblTableData.HeaderSize + (index * (long)DtblTableData.ColumnSize);
            writer.Write(checked((uint)column.Name.Length + 1));
            writer.Write(0u);
            writer.Write(checked((ulong)(nameOffset - namesOffset)));
            writer.Write(column.Type);
            writer.Write(0u);
            stream.Position = end;
        }

        int recordsOffset = Align(checked((int)stream.Length));
        int recordsSize = checked(count * recordSize);
        long stringsOffset = checked(recordsOffset + recordsSize);
        stream.SetLength(stringsOffset);

        for (int row = 0; row < count; row++)
        {
            for (int index = 0; index < columns.Count; index++)
            {
                TableColumn column = columns[index];
                object cell = values[index].GetValue(row) ?? throw new InvalidDataException($"Null value for column {column.Name} at row {row}.");
                stream.Position = recordsOffset + (row * (long)recordSize) + column.RecordOffset;
                WriteValue(writer, column.Type, cell, recordsOffset, ref stringsOffset);
            }
        }

        stream.Position = 0;
        writer.Write(0x4454424cu);
        writer.Write(0u);
        stream.Position = 24;
        writer.Write((ulong)recordSize);
        writer.Write((ulong)columns.Count);
        writer.Write(0ul);
        writer.Write((ulong)count);
        writer.Write(checked((ulong)(stringsOffset - recordsOffset)));
        writer.Write((ulong)(recordsOffset - DtblTableData.HeaderSize));

        return stream.ToArray();
    }

    private static int Align(int value) => checked(value + 7) & ~7;

    private static uint GetNativeType(Type type)
    {
        if (type == typeof(uint))
            return 3;
        if (type == typeof(float))
            return 4;
        if (type == typeof(bool))
            return 11;
        if (type == typeof(ulong))
            return 20;
        if (type == typeof(string))
            return 130;
        throw new NotSupportedException($"Unsupported DTBL field type {type.Name}.");
    }

    private static void WriteValue(BinaryWriter writer, uint type, object value, int recordsOffset, ref long stringsOffset)
    {
        switch (type)
        {
            case 3:
                writer.Write((uint)value);
                break;
            case 4:
                writer.Write((float)value);
                break;
            case 11:
                writer.Write((bool)value ? 1u : 0u);
                break;
            case 20:
                writer.Write((ulong)value);
                break;
            case 130:
                string text = (string)value;
                if (text.Length >= 4096 || text.Contains('\0'))
                    throw new InvalidDataException("DTBL strings must contain at most 4095 UTF-16 code units and no null characters.");
                writer.Write(checked((ulong)(stringsOffset - recordsOffset)));
                writer.BaseStream.Position = stringsOffset;
                WriteString(writer, text);
                stringsOffset = writer.BaseStream.Position;
                break;
            default:
                throw new NotSupportedException($"Unsupported DTBL column type {type}.");
        }
    }

    private static void WriteString(BinaryWriter writer, string value)
    {
        writer.Write(Encoding.Unicode.GetBytes(value));
        writer.Write((ushort)0);
    }
}
