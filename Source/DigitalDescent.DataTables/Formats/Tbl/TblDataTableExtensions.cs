using DigitalDescent.DataTables.Abstractions;

namespace DigitalDescent.DataTables.Formats.Tbl;

/// <summary>
/// Static extension methods for working with TBL table files
/// </summary>
public static class TblDataTableExtensions
{
    /// <summary>
    /// Registers <see cref="IDataTableReader"/> and <see cref="IDataTableWriter"/> support for tbl files.
    /// </summary>
    /// <param name="builder">The builder to configure.</param>
    /// <returns>The same builder for chaining.</returns>
    public static DataTableBuilder AddTblSupport(this DataTableBuilder builder) => builder.AddFormat<TtblDataTableReader, TblDataTableWriter>("tbl");
}
