namespace DigitalDescent.DataTables.Abstractions;

/// <summary>
/// Decodes table bytes independently of their storage source.
/// </summary>
public interface IDataTableReader
{
    /// <summary>
    /// Reads named columns without binding them to a record model.
    /// </summary>
    /// <remarks>
    /// Each value is a zero-based, one-dimensional typed array with one element per row.
    /// All arrays must have equal lengths. Empty arrays retain their column types.
    /// An empty dictionary represents a table with no columns and no rows.
    /// </remarks>
    /// <param name="bytes">The encoded table data.</param>
    /// <returns>The columns in encoded order, keyed by their names.</returns>
    IReadOnlyDictionary<string, Array> Read(byte[] bytes);
}
