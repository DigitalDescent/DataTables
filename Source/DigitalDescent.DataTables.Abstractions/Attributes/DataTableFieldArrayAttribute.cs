namespace DigitalDescent.DataTables.Abstractions.Attributes;

/// <summary>
/// Declares the number of native columns represented by an array field.
/// </summary>
/// <param name="length">The array length.</param>
[AttributeUsage(AttributeTargets.Field)]
public class DataTableFieldArrayAttribute(uint length) : Attribute
{
    /// <summary>
    /// Gets the length of the array.
    /// </summary>
    public uint Length { get; } = length;
}
