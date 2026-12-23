using DigitalDescent.DataTables.Abstractions.Attributes;

namespace DigitalDescent.DataTables.Example;

public sealed class Product
{
    public uint ID;

    [DataTableColumn("DisplayName")]
    public string Name = "";

    public float Price;
    public bool Available;

    [DataTableFieldArray(2)]
    public uint[] Tags = [0, 0];
}
