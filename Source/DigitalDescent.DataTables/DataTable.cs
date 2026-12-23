using DigitalDescent.DataTables.Abstractions;
using DigitalDescent.DataTables.Abstractions.Attributes;
using System.Globalization;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace DigitalDescent.DataTables;

/// <inheritdoc cref="IDataTable{T}"/>
public sealed class DataTable<T> : IDataTable<T> where T : class, new()
{
    private readonly Lazy<(T[] Entries, Dictionary<ulong, T> ById)> _data;
    private readonly IServiceProvider? _provider;

    internal DataTable(IDataTableSource source, IServiceProvider provider, string path, Func<T, ulong>? getId = null)
    {
        string extension = DataTableFileUtils.FromPath(path);
        _provider = provider;
        _data = new(() =>
        {
            var reader = provider.GetRequiredKeyedService<IDataTableReader>(extension);
            return Index(DataTableSerializer<T>.Read(reader.Read(source.Read(path))), getId);
        });
    }

    /// <summary>
    /// Creates a lazily loaded table using the supplied source and reader.
    /// </summary>
    /// <param name="source">The source of the encoded bytes.</param>
    /// <param name="reader">The format reader.</param>
    /// <param name="path">The source path.</param>
    /// <param name="getId">An optional identifier selector; defaults to the field mapped to ID.</param>
    public DataTable(IDataTableSource source, IDataTableReader reader, string path, Func<T, ulong>? getId = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(path);
        _data = new(() => Index(DataTableSerializer<T>.Read(reader.Read(source.Read(path))), getId));
    }

    /// <summary>
    /// Creates a table from records, which are enumerated and indexed on first access.
    /// </summary>
    /// <param name="entries">The records in table order.</param>
    /// <param name="getId">An optional identifier selector; defaults to the field mapped to ID.</param>
    public DataTable(IEnumerable<T> entries, Func<T, ulong>? getId = null)
    {
        ArgumentNullException.ThrowIfNull(entries);
        _data = new(() => Index([.. entries], getId));
    }

    /// <inheritdoc cref="IDataTable{T}.Entries"/>
    public T[] Entries => _data.Value.Entries;

    /// <inheritdoc cref="IDataTable{T}.GetEntry(ulong)"/>
    public T? GetEntry(ulong id) => _data.Value.ById.GetValueOrDefault(id);

    /// <inheritdoc cref="IDataTable{T}.Write(IDataTableWriter)" />
    public byte[] Write(IDataTableWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        return writer.Write(DataTableSerializer<T>.Write(Entries));
    }

    /// <inheritdoc />
    public byte[] Write(string outputPath)
    {
        string extension = DataTableFileUtils.FromPath(outputPath);
        if (_provider is null)
            throw new InvalidOperationException("Path-based writing requires a table registered with DataTableBuilder.");
        return Write(_provider.GetRequiredKeyedService<IDataTableWriter>(extension));
    }

    private static (T[] Entries, Dictionary<ulong, T> ById) Index(T[] entries, Func<T, ulong>? getId)
    {
        ArgumentNullException.ThrowIfNull(entries);
        getId ??= CreateIdSelector();
        var byId = new Dictionary<ulong, T>(entries.Length);
        for (int row = 0; row < entries.Length; row++)
        {
            T entry = entries[row] ?? throw new InvalidDataException($"Null table record at row {row}.");
            ulong id = getId(entry);
            if (!byId.TryAdd(id, entry))
                throw new InvalidDataException($"Duplicate ID {id} in table for {typeof(T).Name}.");
        }

        return (entries, byId);
    }

    private static Func<T, ulong> CreateIdSelector()
    {
        FieldInfo[] fields = [.. typeof(T)
            .GetFields(BindingFlags.Instance | BindingFlags.Public)
            .Where(field => string.Equals(field.GetCustomAttribute<DataTableColumnAttribute>()?.Name ?? field.Name,"ID", StringComparison.OrdinalIgnoreCase))];

        if (fields.Length != 1)
            throw new InvalidDataException($"Table for {typeof(T).Name} must have exactly one ID field or an explicit identifier selector.");

        var field = fields[0];
        if (field.FieldType != typeof(uint) && field.FieldType != typeof(ulong) && !field.FieldType.IsEnum)
            throw new InvalidDataException($"ID field for {typeof(T).Name} must be uint, ulong, or an enum, or use an explicit identifier selector.");

        return field.FieldType.IsEnum
            ? entry => DataTableSerializer<T>.EnumBits(field.GetValue(entry)!)
            : entry => Convert.ToUInt64(field.GetValue(entry), CultureInfo.InvariantCulture);
    }
}
