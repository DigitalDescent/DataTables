namespace DigitalDescent.DataTables.Panda3D;

/// <summary>
/// Static extension methods for <see cref="DataTableBuilder"/>
/// </summary>
public static class DataTableBuilderExtensions
{
    /// <summary>
    /// Adds a Panda3D virtual file system source to the data table builder.
    /// </summary>
    /// <param name="builder">The data table builder.</param>
    /// <returns>Builder for chaining calls</returns>
    public static DataTableBuilder AddPanda3DSource(this DataTableBuilder builder) => builder.AddSource<VirtualFileSystemSource>();
}
