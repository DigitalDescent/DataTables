using System.Buffers.Binary;
using System.Text;

namespace DigitalDescent.DataTables.Formats.Dtbl;

/// <summary>
/// Validates and reads DTBL version 0 binary data.
/// </summary>
internal sealed class DtblTableData
{
    internal const int HeaderSize = 96;
    internal const int ColumnSize = 24;
    private readonly byte[] _bytes;
    private readonly long _recordsOffset;
    private readonly int _recordSize;

    /// <summary>
    /// Initializes a new instance of the <see cref="DtblTableData"/> class.
    /// </summary>
    /// <param name="bytes">The encoded DTBL data.</param>
    public DtblTableData(byte[] bytes)
    {
        _bytes = bytes;
        if (UInt32(0) != 0x4454424c || UInt32(4) != 0)
            throw new NotSupportedException("Expected DTBL version 0.");

        _recordSize = checked((int)UInt64(24));
        int fieldCount = checked((int)UInt64(32));
        long fieldsOffset = checked(HeaderSize + (long)UInt64(40));
        Count = checked((int)UInt64(48));
        _recordsOffset = checked(HeaderSize + (long)UInt64(64));

        Slice(_recordsOffset, checked(Count * _recordSize));
        Slice(fieldsOffset, checked(fieldCount * ColumnSize));

        long namesOffset = checked(fieldsOffset + (fieldCount * (long)ColumnSize) + (fieldCount % 2 == 1 ? 8 : 0));
        Columns = new TableColumn[fieldCount];
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int recordOffset = 0;

        for (int field = 0; field < fieldCount; field++)
        {
            long offset = fieldsOffset + (field * (long)ColumnSize);
            int nameLength = checked((int)UInt32(offset));
            string name = WideString(checked(namesOffset + (long)UInt64(offset + 8)), nameLength);
            if (!names.Add(name))
                throw new InvalidDataException($"Duplicate table column {name}.");

            uint type = UInt32(offset + 16);
            int size = type switch
            {
                3 or 4 or 11 => 4,
                20 or 130 => 8,
                _ => throw new NotSupportedException($"Unsupported DTBL column type {type}."),
            };

            if (size == 8)
                recordOffset = checked((recordOffset + 7) & ~7);

            if (recordOffset > _recordSize - size)
                throw new InvalidDataException("Table column extends past its record.");

            Columns[field] = new TableColumn(name, type, recordOffset);
            recordOffset += size;
        }
    }

    /// <summary>
    /// Gets the number of records.
    /// </summary>
    /// <value>The native record count.</value>
    public int Count { get; }

    /// <summary>
    /// Gets the columns in native record order.
    /// </summary>
    /// <value>The validated native columns.</value>
    public TableColumn[] Columns { get; }

    /// <summary>
    /// Reads an integer or Boolean column.
    /// </summary>
    /// <param name="row">The zero-based record index.</param>
    /// <param name="column">The validated column.</param>
    /// <returns>The raw 32-bit value.</returns>
    public uint GetUInt32(int row, TableColumn column) => UInt32(FieldOffset(row, column));

    /// <summary>
    /// Reads a floating-point column.
    /// </summary>
    /// <param name="row">The zero-based record index.</param>
    /// <param name="column">The validated column.</param>
    /// <returns>The decoded value.</returns>
    public float GetFloat(int row, TableColumn column) => BitConverter.UInt32BitsToSingle(GetUInt32(row, column));

    /// <summary>
    /// Reads a 64-bit integer column.
    /// </summary>
    /// <param name="row">The zero-based record index.</param>
    /// <param name="column">The validated column.</param>
    /// <returns>The decoded value.</returns>
    public ulong GetUInt64(int row, TableColumn column) => UInt64(FieldOffset(row, column));

    /// <summary>
    /// Reads a UTF-16 string column.
    /// </summary>
    /// <param name="row">The zero-based record index.</param>
    /// <param name="column">The validated column.</param>
    /// <returns>The decoded string.</returns>
    public string GetString(int row, TableColumn column)
    {
        long offset = checked(_recordsOffset + (long)UInt64(FieldOffset(row, column)));
        return WideString(offset, 4096);
    }

    /// <summary>
    /// Computes a column's absolute byte offset.
    /// </summary>
    /// <param name="row">The zero-based record index.</param>
    /// <param name="column">The validated column.</param>
    /// <returns>The absolute byte offset.</returns>
    private long FieldOffset(int row, TableColumn column)
    {
        if ((uint)row >= Count)
            throw new InvalidDataException($"Invalid table row {row}.");
        return _recordsOffset + (row * (long)_recordSize) + column.RecordOffset;
    }

    /// <summary>
    /// Reads an unsigned 32-bit value.
    /// </summary>
    /// <param name="offset">The absolute byte offset.</param>
    /// <returns>The decoded value.</returns>
    private uint UInt32(long offset) => BinaryPrimitives.ReadUInt32LittleEndian(Slice(offset, 4));

    /// <summary>
    /// Reads an unsigned 64-bit value.
    /// </summary>
    /// <param name="offset">The absolute byte offset.</param>
    /// <returns>The decoded value.</returns>
    private ulong UInt64(long offset) => BinaryPrimitives.ReadUInt64LittleEndian(Slice(offset, 8));

    /// <summary>
    /// Reads a bounded, null-terminated UTF-16 string.
    /// </summary>
    /// <param name="offset">The absolute byte offset.</param>
    /// <param name="maximumCharacters">The maximum number of characters to scan.</param>
    /// <returns>The decoded string.</returns>
    private string WideString(long offset, int maximumCharacters)
    {
        for (int index = 0; index < maximumCharacters; index++)
        {
            if (BinaryPrimitives.ReadUInt16LittleEndian(Slice(offset + (index * 2L), 2)) == 0)
                return Encoding.Unicode.GetString(Slice(offset, checked(index * 2)));
        }

        throw new InvalidDataException("Unterminated or excessive UTF-16 string.");
    }

    /// <summary>
    /// Returns a bounds-checked region of the input.
    /// </summary>
    /// <param name="offset">The absolute byte offset.</param>
    /// <param name="length">The number of bytes.</param>
    /// <returns>The requested input region.</returns>
    private ReadOnlySpan<byte> Slice(long offset, int length)
    {
        if (offset < 0 || length < 0 || offset > _bytes.LongLength - length)
            throw new InvalidDataException($"Binary range at 0x{offset:X} exceeds file bounds.");
        return _bytes.AsSpan((int)offset, length);
    }
}

/// <summary>
/// Identifies a native column and its record-relative offset.
/// </summary>
/// <param name="Name">The native column name.</param>
/// <param name="Type">The native value type.</param>
/// <param name="RecordOffset">The byte offset inside each record.</param>
internal sealed record TableColumn(string Name, uint Type, int RecordOffset);
