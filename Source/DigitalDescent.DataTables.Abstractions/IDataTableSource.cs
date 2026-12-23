namespace DigitalDescent.DataTables.Abstractions;

/// <summary>
/// Provides access to data table source files.
/// </summary>
public interface IDataTableSource
{
    /// <summary>
    /// Reads the contents of the specified path.
    /// </summary>
    /// <param name="path">The path of the file to read.</param>
    /// <returns>A byte array containing the file contents.</returns>
    byte[] Read(string path);
}
