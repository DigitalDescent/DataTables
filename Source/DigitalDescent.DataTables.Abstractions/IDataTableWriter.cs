namespace DigitalDescent.DataTables.Abstractions;

/// <summary>
/// Encodes named columns independently of record models and the original input format.
/// </summary>
/// <example>
/// <code>
/// byte[] output = writer.Write(reader.Read(input));
/// </code>
/// </example>
public interface IDataTableWriter
{
    /// <summary>
    /// Writes columns in dictionary enumeration order to the implementation's table format.
    /// </summary>
    /// <remarks>
    /// Each value must be a non-null, zero-based, one-dimensional typed array.
    /// All arrays must have equal lengths. Element types define the schema even for empty tables.
    /// An empty dictionary represents a table with no columns and no rows.
    /// </remarks>
    /// <param name="fields">The columns keyed by name, with one array element per row.</param>
    /// <returns>The encoded table bytes, ready to persist.</returns>
    byte[] Write(IReadOnlyDictionary<string, Array> fields);
}
