namespace DigitalDescent.DataTables.Abstractions.Attributes;

/// <summary>
/// Identifies the native column name for a differently named model field.
/// </summary>
/// <param name="name">The native column name, excluding an array index.</param>
[AttributeUsage(AttributeTargets.Field)]
public sealed class DataTableColumnAttribute(string name) : Attribute
{
    /// <summary>
    /// Gets the native column name.
    /// </summary>
    /// <value>The native column name.</value>
    public string Name { get; } = name;
}
