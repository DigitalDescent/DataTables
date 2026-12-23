using System.Globalization;
using System.Text;
using DigitalDescent.DataTables.Abstractions;
using DigitalDescent.DataTables.Extensions;
using DigitalDescent.DataTables.Formats.Dtbl;
using DigitalDescent.DataTables.Formats.Newtonsoft;
using Microsoft.Extensions.DependencyInjection;

namespace DigitalDescent.DataTables.Tests;

[TestFixture]
public sealed class DataTableBuilderTests
{
    [Test]
    public void AllBuiltInPairsAreSelectedFromFileExtensions()
    {
        var services = new ServiceCollection();
        services.AddDataTables().AddJsonSupport().AddDtblSupport().AddBsonSupport();
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
        var converter = provider.GetRequiredService<IDataTableConverter>();
        string[] extensions = ["json", "dtbl", "bson"];
        var fields = new Dictionary<string, Array> { ["ID"] = new[] { ulong.MaxValue } };
        foreach (string input in extensions)
        {
            byte[] bytes = provider.GetRequiredKeyedService<IDataTableWriter>(input).Write(fields);
            foreach (string output in extensions)
            {
                byte[] converted = converter.Convert(bytes, $"input.{input.ToUpperInvariant()}", $"output.{output.ToUpperInvariant()}");
                Assert.That(provider.GetRequiredKeyedService<IDataTableReader>(output).Read(converted)["ID"],
                    Is.EqualTo(new[] { ulong.MaxValue }));
            }
        }
        Assert.That(provider.GetService<IDataTableReader>(), Is.Null);
        Assert.That(provider.GetService<IDataTableWriter>(), Is.Null);
    }

    [Test]
    public void CustomExtensionsAreNormalizedAndDependenciesResolved()
    {
        var dependency = new CustomDependency();
        var services = new ServiceCollection();
        services.AddSingleton(dependency);
        services.AddDataTables().AddFormat<CustomReader, CustomWriter>(".CuStOm").AddJsonSupport();
        using var provider = services.BuildServiceProvider();
        var converter = provider.GetRequiredService<IDataTableConverter>();
        byte[] json = converter.Convert(Encoding.UTF8.GetBytes("42"), "input.CUSTOM", "output.JSON");
        byte[] custom = converter.Convert(json, "input.json", "output.custom");
        Assert.That(Encoding.UTF8.GetString(custom), Is.EqualTo("42"));
        Assert.That(dependency.Reads, Is.EqualTo(1));
        Assert.That(dependency.Writes, Is.EqualTo(1));
    }

    [Test]
    public void SourceBackedConversionUsesTheInputPath()
    {
        var services = new ServiceCollection();
        services.AddSingleton<SourceData>();
        services.AddSingleton<CustomDependency>();
        services.AddDataTables().AddFormat<CustomReader, CustomWriter>("custom").AddJsonSupport().AddSource<BuilderSource>();
        using var provider = services.BuildServiceProvider();
        var source = provider.GetRequiredService<SourceData>();
        source.Bytes = Encoding.UTF8.GetBytes("17");
        byte[] json = provider.GetRequiredService<IDataTableConverter>().Convert(@"tables\input.custom", @"tables\output.json");
        Assert.That(provider.GetRequiredKeyedService<IDataTableReader>("json").Read(json)["ID"], Is.EqualTo(new uint[] { 17 }));
        Assert.That(source.LastPath, Is.EqualTo(@"tables\input.custom"));
    }

    [Test]
    public void BuilderSelectsTableReaderAndWriterFromPaths()
    {
        var services = new ServiceCollection();
        services.AddSingleton<SourceData>();
        services.AddDataTables().AddJsonSupport().AddDtblSupport().AddSource<BuilderSource>().AddTable<Record>("application.JSON");
        using var provider = services.BuildServiceProvider();
        var data = provider.GetRequiredService<SourceData>();
        data.Bytes = provider.GetRequiredKeyedService<IDataTableWriter>("json").Write(
            new Dictionary<string, Array> { ["ID"] = new uint[] { 7 } });
        var table = provider.GetRequiredService<IDataTable<Record>>();
        Assert.That(data.Reads, Is.Zero);
        Assert.That(table.GetEntry(7)?.ID, Is.EqualTo(7));
        table.Entries[0].ID = 8;
        byte[] output = table.Write("output.DTBL");
        Assert.That(provider.GetRequiredKeyedService<IDataTableReader>("dtbl").Read(output)["ID"], Is.EqualTo(new uint[] { 8 }));
        Assert.That(data.Reads, Is.EqualTo(1));
        Assert.Throws<InvalidOperationException>(() => table.Write("output.unknown"));
    }

    [Test]
    public void UnsupportedExtensionsFailWithoutReadingTheSource()
    {
        var services = new ServiceCollection();
        services.AddSingleton<SourceData>();
        services.AddDataTables().AddJsonSupport().AddSource<BuilderSource>();
        using var provider = services.BuildServiceProvider();
        var converter = provider.GetRequiredService<IDataTableConverter>();
        Assert.Throws<InvalidOperationException>(() => converter.Convert("input.unknown", "output.json"));
        Assert.Throws<InvalidOperationException>(() => converter.Convert("input.json", "output.unknown"));
        Assert.That(provider.GetRequiredService<SourceData>().Reads, Is.Zero);
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase(null)]
    [TestCase(".")]
    [TestCase("file.json")]
    public void InvalidRegistrationExtensionsAreRejected(string? extension)
    {
        var builder = new ServiceCollection().AddDataTables();
        Assert.That(() => builder.AddFormat<CustomReader, CustomWriter>(extension!), Throws.InstanceOf<ArgumentException>());
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase(null)]
    [TestCase("no-extension")]
    public void PathsWithoutExtensionsAreRejected(string? path)
    {
        var services = new ServiceCollection();
        services.AddDataTables().AddJsonSupport();
        using var provider = services.BuildServiceProvider();
        var converter = provider.GetRequiredService<IDataTableConverter>();
        Assert.That(() => converter.Convert([], path!, "output.json"), Throws.InstanceOf<ArgumentException>());
        Assert.That(() => converter.Convert([], "input.json", path!), Throws.InstanceOf<ArgumentException>());
    }

    public sealed class CustomDependency
    {
        public int Reads { get; set; }
        public int Writes { get; set; }
    }

    public sealed class CustomReader(CustomDependency dependency) : IDataTableReader
    {
        public IReadOnlyDictionary<string, Array> Read(byte[] bytes)
        {
            dependency.Reads++;
            return new Dictionary<string, Array>
            {
                ["ID"] = new[] { uint.Parse(Encoding.UTF8.GetString(bytes), CultureInfo.InvariantCulture) },
            };
        }
    }

    public sealed class CustomWriter(CustomDependency dependency) : IDataTableWriter
    {
        public byte[] Write(IReadOnlyDictionary<string, Array> fields)
        {
            dependency.Writes++;
            return Encoding.UTF8.GetBytes(((uint[])fields["ID"])[0].ToString(CultureInfo.InvariantCulture));
        }
    }

    public sealed class SourceData
    {
        public byte[] Bytes { get; set; } = [];
        public int Reads { get; set; }
        public string? LastPath { get; set; }
    }
    public sealed class BuilderSource(SourceData data) : IDataTableSource
    {
        public byte[] Read(string path) { data.Reads++; data.LastPath = path; return data.Bytes; }
    }
    public sealed class Record { public uint ID = 0; }
}
