# Model mapping

Table models are reference types with a public parameterless constructor. Their **public instance fields** map to columns; public properties are not used by the serializer. The model must account for every input column, and every model field must have a matching column.

```csharp
using DigitalDescent.DataTables.Abstractions.Attributes;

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
```

## Column names

By default, a field maps to a column with the same name. Matching ignores capitalization and underscores, so `Display_Name` matches `DisplayName`. Use `DataTableColumnAttribute` when the native name is different; the attribute name is also used when writing.

## Fixed-length arrays

Use `DataTableFieldArrayAttribute` to map an array field to multiple columns. Its value is the required number of elements. The columns are written with numeric suffixes starting at zero; for example, `Tags` with length 2 writes `Tags0` and `Tags1`.

The model array must be non-null and have exactly the declared length when writing. Use a one-dimensional, zero-based array.

## Identifiers

`GetEntry(ulong id)` looks up a record by identifier. By default, the model must have exactly one field whose mapped column name is `ID`; its type must be `uint`, `ulong`, or an enum representable as a 32-bit value. An explicit selector supplied to `AddTable` replaces this default and returns a `ulong`.

Duplicate identifiers are invalid because each record must have a unique lookup key.

## Value types

Each registered format has its own supported native column types. The built-in JSON and BSON formats support `uint`, `ulong`, `float`, `bool`, and `string` columns. Enums are represented as 32-bit unsigned integers. See [Formats and conversion](formats-and-conversion.md) for format-specific behavior.
