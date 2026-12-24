# Example application

The repository includes a console application that exercises JSON, BSON, and TBL with a file-backed source and a typed `Product` model.

From the repository root, run:

```powershell
dotnet run --project .\Examples\DigitalDescent.DataTables.Example\DigitalDescent.DataTables.Example.csproj
```

The example loads the bundled `products.json`, looks up and edits a product, writes a TBL file, converts between TBL, BSON, and JSON, then reloads each output and verifies the records. Generated files are written to an `Output` directory beside the executable and do not overwrite the bundled input.

The model demonstrates `DataTableColumnAttribute` for a renamed column and `DataTableFieldArrayAttribute` for a fixed-length array. The example also shows that `Write` and `Convert` return bytes and that callers are responsible for persisting them.

Source files: [example project](https://github.com/DigitalDescent/DataTables/tree/main/Examples/DigitalDescent.DataTables.Example), [model](https://github.com/DigitalDescent/DataTables/blob/main/Examples/DigitalDescent.DataTables.Example/Product.cs), and [program](https://github.com/DigitalDescent/DataTables/blob/main/Examples/DigitalDescent.DataTables.Example/Program.cs).
