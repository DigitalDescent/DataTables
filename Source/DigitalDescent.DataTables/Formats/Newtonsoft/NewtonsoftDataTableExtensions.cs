namespace DigitalDescent.DataTables.Formats.Newtonsoft;

/// <summary>
/// Static extension methods for working with Newtonsoft based data table files
/// </summary>
public static class NewtonsoftDataTableExtensions
{
    /// <summary>Registers reading and writing for .json files.</summary>
    /// <param name="builder">The builder to configure.</param>
    /// <returns>The same builder for chaining.</returns>
    public static DataTableBuilder AddJsonSupport(this DataTableBuilder builder) => 
        builder.AddFormat<JsonDataTableReader, JsonDataTableWriter>("json");

    /// <summary>Registers reading and writing for .bson files.</summary>
    /// <param name="builder">The builder to configure.</param>
    /// <returns>The same builder for chaining.</returns>
    public static DataTableBuilder AddBsonSupport(this DataTableBuilder builder) => 
        builder.AddFormat<BsonDataTableReader, BsonDataTableWriter>("bson");
}
