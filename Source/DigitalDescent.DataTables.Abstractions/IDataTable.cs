namespace DigitalDescent.DataTables.Abstractions;

/// <summary>
/// A format-independent table of ordered records indexed by identifier.
/// </summary>
/// <typeparam name="T">The record type.</typeparam>
public interface IDataTable<T> where T : class
{
    /// <summary>
    /// Gets the records in table order.
    /// </summary>
    T[] Entries { get; }

    /// <summary>
    /// Encodes the current records using the selected output format.
    /// </summary>
    /// <param name="writer">The output format writer, independent of the input reader.</param>
    /// <returns>The encoded table bytes.</returns>
    byte[] Write(IDataTableWriter writer);

    /// <summary>
    /// Encodes a DI-registered table using the destination filename's extension.
    /// </summary>
    /// <param name="outputPath">The destination filename, including its extension.</param>
    /// <returns>The encoded bytes. The caller is responsible for persisting them.</returns>
    byte[] Write(string outputPath);

    /// <summary>
    /// Finds a record by its native identifier.
    /// </summary>
    /// <param name="id">The record identifier.</param>
    /// <returns>The matching record, or null when absent.</returns>
    T? GetEntry(ulong id);
}
