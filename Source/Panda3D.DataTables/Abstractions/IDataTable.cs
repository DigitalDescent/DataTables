namespace Panda3D.DataTables.Abstractions;

/// <summary>
/// A configured table of records sourced from a <see cref="IDataTableSource"/>.
/// </summary>
/// <typeparam name="T">The record type.</typeparam>
public interface IDataTable<T> where T : class
{
    /// <summary>
    /// Gets the records in their native order.
    /// </summary>
    T[] Entries { get; }

    /// <summary>
    /// Finds a record by its native identifier.
    /// </summary>
    /// <param name="id">The record identifier.</param>
    /// <returns>The matching record, or null when absent.</returns>
    T? GetEntry(ulong id);
}
