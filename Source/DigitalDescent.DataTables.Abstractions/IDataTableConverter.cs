namespace DigitalDescent.DataTables.Abstractions;

/// <summary>
/// Converts tables using readers and writers selected by file extension.
/// </summary>
public interface IDataTableConverter
{
    /// <summary>
    /// Reads from the registered source and encodes for the destination path's extension.
    /// </summary>
    /// <param name="inputPath">The source path, including its extension.</param>
    /// <param name="outputPath">The destination filename used to select the output format.</param>
    /// <returns>The converted bytes. The caller is responsible for persisting them.</returns>
    byte[] Convert(string inputPath, string outputPath);

    /// <summary>
    /// Converts supplied bytes using the input and output filenames to select formats.
    /// </summary>
    /// <param name="bytes">The input table bytes.</param>
    /// <param name="inputPath">The input filename, including its extension.</param>
    /// <param name="outputPath">The output filename, including its extension.</param>
    /// <returns>The converted bytes. No files are read or written by this overload.</returns>
    byte[] Convert(byte[] bytes, string inputPath, string outputPath);
}
