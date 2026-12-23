using DigitalDescent.DataTables.Abstractions;
using DigitalDescent.DataTables.Example;
using DigitalDescent.DataTables.Extensions;
using DigitalDescent.DataTables.Formats.Tbl;
using DigitalDescent.DataTables.Formats.Newtonsoft;
using Microsoft.Extensions.DependencyInjection;

string inputPath = Path.Combine(AppContext.BaseDirectory, "Data", "products.json");
string outputDirectory = Path.Combine(AppContext.BaseDirectory, "Output");
Directory.CreateDirectory(outputDirectory);

using var provider = CreateProvider(inputPath);
var table = provider.GetRequiredService<IDataTable<Product>>();
foreach (Product product in table.Entries)
    Console.WriteLine($"{product.ID}: {product.Name}, price {product.Price:0.00}, available {product.Available}");

Product selected = table.GetEntry(1) ?? throw new InvalidDataException("Sample product 1 is missing.");
selected.Price = 15.5f;
selected.Tags[1] = 99;

string tblPath = Path.Combine(outputDirectory, "products.tbl");
File.WriteAllBytes(tblPath, table.Write(tblPath));

var converter = provider.GetRequiredService<IDataTableConverter>();
string bsonPath = Path.Combine(outputDirectory, "products.bson");
File.WriteAllBytes(bsonPath, converter.Convert(tblPath, bsonPath));

string jsonPath = Path.Combine(outputDirectory, "products.json");
File.WriteAllBytes(jsonPath, converter.Convert(File.ReadAllBytes(bsonPath), bsonPath, jsonPath));

foreach (string path in new[] { tblPath, bsonPath, jsonPath })
{
    using var reloadedProvider = CreateProvider(path);
    var reloaded = reloadedProvider.GetRequiredService<IDataTable<Product>>();
    if (reloaded.Entries.Length != table.Entries.Length)
        throw new InvalidDataException($"Record count changed after converting {path}.");

    foreach (Product expected in table.Entries)
    {
        Product actual = reloaded.GetEntry(expected.ID) ??
            throw new InvalidDataException($"Product {expected.ID} is missing from {path}.");
        if (actual.Name != expected.Name || actual.Price != expected.Price ||
            actual.Available != expected.Available || !actual.Tags.SequenceEqual(expected.Tags))
            throw new InvalidDataException($"Product {expected.ID} changed after converting {path}.");
    }

    Console.WriteLine($"Verified {Path.GetFileName(path)}");
}

Console.WriteLine($"Output: {outputDirectory}");

static ServiceProvider CreateProvider(string tablePath)
{
    var services = new ServiceCollection();
    services.AddDataTables()
        .AddJsonSupport()
        .AddBsonSupport()
        .AddTblSupport()
        .AddSource<FileDataTableSource>()
        .AddTable<Product>(tablePath);

    return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
}
