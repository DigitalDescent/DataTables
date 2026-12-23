namespace DigitalDescent.DataTables.Formats.Dtbl;

/// <summary>
/// Static extension methods for working with DTBL table files
/// </summary>
public static class DtblDataTableExtensions
{
    /// <summary>Registers reading and writing for .dtbl files.</summary>
    /// <param name="builder">The builder to configure.</param>
    /// <returns>The same builder for chaining.</returns>
    public static DataTableBuilder AddDtblSupport(this DataTableBuilder builder) => builder.AddFormat<DtblDataTableReader, DtblDataTableWriter>("dtbl");
}
