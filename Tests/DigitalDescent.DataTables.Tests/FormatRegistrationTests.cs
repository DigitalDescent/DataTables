using DigitalDescent.DataTables.Abstractions;
using DigitalDescent.DataTables.Extensions;
using DigitalDescent.DataTables.Formats.Dtbl;
using DigitalDescent.DataTables.Formats.Newtonsoft;
using Microsoft.Extensions.DependencyInjection;

namespace DigitalDescent.DataTables.Tests;

[TestFixture]
public sealed class FormatRegistrationTests
{
    [TestCase("dtbl", "json")]
    [TestCase("dtbl", "bson")]
    [TestCase("json", "dtbl")]
    [TestCase("json", "bson")]
    [TestCase("bson", "dtbl")]
    [TestCase("bson", "json")]
    public void ConvertThroughPublicDiInterfacesWithoutConcreteImplementations(string inputFormat, string outputFormat)
    {
        var services = new ServiceCollection();
        RegisterFormat(services, inputFormat);
        RegisterFormat(services, outputFormat);
        services.AddDataTables();
        services.AddSingleton<ConversionConsumer>();
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
        using var inputProvider = WriterProvider(inputFormat);
        using var outputProvider = ReaderProvider(outputFormat);
        var fields = new Dictionary<string, Array>
        {
            ["ID"] = new uint[] { 7, uint.MaxValue },
            ["Label"] = new[] { "example", "" },
            ["Large"] = new[] { ulong.MaxValue, 0ul },
        };
        byte[] input = inputProvider.GetRequiredKeyedService<IDataTableWriter>(inputFormat).Write(fields);

        byte[] output = provider.GetRequiredService<ConversionConsumer>().Convert(input, $"input.{inputFormat}", $"output.{outputFormat}");
        var result = outputProvider.GetRequiredKeyedService<IDataTableReader>(outputFormat).Read(output);
        var converter = provider.GetRequiredService<IDataTableConverter>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Keys, Is.EqualTo(fields.Keys));
            foreach (var field in fields)
                Assert.That(result[field.Key], Is.EqualTo(field.Value), field.Key);
            Assert.That(provider.GetRequiredKeyedService<IDataTableReader>(inputFormat).GetType().IsPublic, Is.False);
            Assert.That(provider.GetRequiredKeyedService<IDataTableWriter>(outputFormat).GetType().IsPublic, Is.False);
            Assert.That(provider.GetRequiredService<IDataTableConverter>(), Is.SameAs(converter));
        }
    }

    [Test]
    public void RegisteredTableUsesSelectedReaderAndCanWriteWithSelectedWriter()
    {
        using var inputProvider = WriterProvider("dtbl");
        byte[] input = inputProvider.GetRequiredKeyedService<IDataTableWriter>("dtbl").Write(
            new Dictionary<string, Array> { ["ID"] = new uint[] { 7 }, ["Label"] = new[] { "example" } });
        var source = new TestSource(input);
        var services = new ServiceCollection();
        services.AddSingleton<IDataTableSource>(source);
        services.AddDataTables().AddDtblSupport().AddJsonSupport().AddTable<Record>("table.dtbl");
        using var provider = services.BuildServiceProvider();

        var table = provider.GetRequiredService<IDataTable<Record>>();
        Assert.That(source.Reads, Is.Zero);
        byte[] output = table.Write("output.json");
        using var outputProvider = ReaderProvider("json");
        var columns = outputProvider.GetRequiredKeyedService<IDataTableReader>("json").Read(output);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(source.Reads, Is.EqualTo(1));
            Assert.That(table.GetEntry(7)?.Label, Is.EqualTo("example"));
            Assert.That(columns["Label"], Is.EqualTo(new[] { "example" }));
        }
    }

    [Test]
    public void ConverterReportsMissingFormatRegistration()
    {
        var services = new ServiceCollection();
        services.AddDataTables().AddJsonSupport();
        using var provider = services.BuildServiceProvider();

        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IDataTableConverter>().Convert([], "input.json", "output.unknown"));
    }

    [Test]
    public void ConverterRejectsNullInput()
    {
        var services = new ServiceCollection();
        services.AddDataTables().AddJsonSupport().AddBsonSupport();
        using var provider = services.BuildServiceProvider();

        Assert.Throws<ArgumentNullException>(() => provider.GetRequiredService<IDataTableConverter>().Convert(null!, "input.json", "output.bson"));
    }

    private static ServiceProvider ReaderProvider(string format)
    {
        var services = new ServiceCollection();
        RegisterFormat(services, format);
        return services.BuildServiceProvider();
    }

    private static ServiceProvider WriterProvider(string format)
    {
        var services = new ServiceCollection();
        RegisterFormat(services, format);
        return services.BuildServiceProvider();
    }

    private static DataTableBuilder RegisterFormat(IServiceCollection services, string format) => format switch
    {
        "dtbl" => services.AddDataTables().AddDtblSupport(),
        "json" => services.AddDataTables().AddJsonSupport(),
        "bson" => services.AddDataTables().AddBsonSupport(),
        _ => throw new ArgumentOutOfRangeException(nameof(format)),
    };

    public sealed class ConversionConsumer(IDataTableConverter converter)
    {
        public byte[] Convert(byte[] bytes, string inputPath, string outputPath) => converter.Convert(bytes, inputPath, outputPath);
    }

    public sealed class Record
    {
        public uint ID = 0;
        public string Label = "";
    }

    private sealed class TestSource(byte[] bytes) : IDataTableSource
    {
        public int Reads { get; private set; }
        public byte[] Read(string path) { Reads++; return bytes; }
    }
}
