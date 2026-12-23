using DigitalDescent.DataTables.Abstractions;
using DigitalDescent.DataTables.Abstractions.Attributes;
using DigitalDescent.DataTables.Formats.Dtbl;

namespace DigitalDescent.DataTables.Tests;

[TestFixture]
public sealed class ColumnDictionaryTests
{
    [Test]
    public void DtblRoundTripPreservesColumnNamesTypesAndValues()
    {
        var fields = new Dictionary<string, Array>
        {
            ["Number"] = new uint[] { uint.MaxValue, 0 },
            ["Rate"] = new[] { -12.5f, float.PositiveInfinity },
            ["Flag"] = new[] { true, false },
            ["Large"] = new[] { ulong.MaxValue, 1ul << 40 },
            ["Text"] = new[] { "wide \u03a9 \ud83d\ude80", "" },
        };

        var result = new DtblDataTableReader().Read(new DtblDataTableWriter().Write(fields));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Keys, Is.EqualTo(fields.Keys));
            Assert.That(result["Number"], Is.TypeOf<uint[]>().And.EqualTo(fields["Number"]));
            Assert.That(result["Rate"], Is.TypeOf<float[]>().And.EqualTo(fields["Rate"]));
            Assert.That(result["Flag"], Is.EqualTo(new uint[] { 1, 0 }));
            Assert.That(result["Large"], Is.TypeOf<ulong[]>().And.EqualTo(fields["Large"]));
            Assert.That(result["Text"], Is.TypeOf<string[]>().And.EqualTo(fields["Text"]));
        }
    }

    [Test]
    public void EmptyColumnsRetainTheirSchema()
    {
        var fields = new Dictionary<string, Array>
        {
            ["Number"] = Array.Empty<uint>(),
            ["Text"] = Array.Empty<string>(),
        };

        var result = new DtblDataTableReader().Read(new DtblDataTableWriter().Write(fields));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result["Number"], Is.TypeOf<uint[]>().And.Empty);
            Assert.That(result["Text"], Is.TypeOf<string[]>().And.Empty);
        }
    }

    [Test]
    public void RootTableBindsAliasesArraysAndEnumsWithoutDependingOnColumnOrder()
    {
        var source = new TestSource();
        var reader = new TestReader(new Dictionary<string, Array>
        {
            ["Value_1"] = new uint[] { 20 },
            ["Enabled"] = new uint[] { 2 },
            ["display_name"] = new[] { "example" },
            ["State"] = new uint[] { uint.MaxValue },
            ["ID"] = new uint[] { 7 },
            ["Value_0"] = new uint[] { 10 },
        });
        var table = new DataTable<Record>(source, reader, "input");

        Assert.That(source.Reads, Is.Zero);
        Record? entry = table.GetEntry(7);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(entry, Is.Not.Null);
            Assert.That(entry!.Label, Is.EqualTo("example"));
            Assert.That(entry.Values, Is.EqualTo(new uint[] { 10, 20 }));
            Assert.That(entry.Enabled, Is.True);
            Assert.That(entry.State, Is.EqualTo(State.Negative));
            Assert.That(table.Entries, Has.Length.EqualTo(1));
            Assert.That(table.GetEntry(8), Is.Null);
            Assert.That(source.Reads, Is.EqualTo(1));
            Assert.That(reader.Reads, Is.EqualTo(1));
        }
    }

    [Test]
    public void RootTableWritesCurrentValuesAsPrimitiveColumnsToAnIndependentWriter()
    {
        var record = new Record { ID = 7, Label = "before", Values = [10, 20], State = State.Negative };
        IDataTable<Record> table = new DataTable<Record>([record]);
        _ = table.Entries;
        record.Label = "after";
        var writer = new TestWriter();

        byte[] bytes = table.Write(writer);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(bytes, Is.EqualTo(new byte[] { 42 }));
            Assert.That(writer.Fields, Is.Not.Null);
            Assert.That(writer.Fields!["DisplayName"], Is.EqualTo(new[] { "after" }));
            Assert.That(writer.Fields["Values0"], Is.EqualTo(new uint[] { 10 }));
            Assert.That(writer.Fields["Values1"], Is.EqualTo(new uint[] { 20 }));
            Assert.That(writer.Fields["State"], Is.TypeOf<uint[]>().And.EqualTo(new uint[] { uint.MaxValue }));
            Assert.That(writer.Fields["Enabled"], Is.TypeOf<bool[]>());
        }
    }

    [Test]
    public void TableCanReadOneFormatAndWriteAnother()
    {
        var input = new TestReader(new Dictionary<string, Array>
        {
            ["ID"] = new uint[] { 7 },
            ["DisplayName"] = new[] { "example" },
            ["Values0"] = new uint[] { 10 },
            ["Values1"] = new uint[] { 20 },
            ["Enabled"] = new[] { true },
            ["State"] = new uint[] { uint.MaxValue },
        });
        var table = new DataTable<Record>(new TestSource(), input, "other-format");

        byte[] dtbl = table.Write(new DtblDataTableWriter());
        var reloaded = new DataTable<Record>(new TestSource(dtbl), new DtblDataTableReader(), "dtbl");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(reloaded.GetEntry(7)?.Label, Is.EqualTo("example"));
            Assert.That(reloaded.GetEntry(7)?.Values, Is.EqualTo(new uint[] { 10, 20 }));
            Assert.That(reloaded.GetEntry(7)?.Enabled, Is.True);
            Assert.That(reloaded.GetEntry(7)?.State, Is.EqualTo(State.Negative));
        }
    }

    [Test]
    public void ColumnsCanPassDirectlyFromReaderToWriterWithoutAModel()
    {
        var writer = new DtblDataTableWriter();
        byte[] dtbl = writer.Write(new Dictionary<string, Array> { ["ArbitraryName"] = new uint[] { 3, 5 } });
        var otherWriter = new TestWriter();

        otherWriter.Write(new DtblDataTableReader().Read(dtbl));

        Assert.That(otherWriter.Fields!["ArbitraryName"], Is.EqualTo(new uint[] { 3, 5 }));
    }

    [Test]
    public void RootTableRetainsFullWidthIdentifiers()
    {
        var table = new DataTable<WideRecord>([new WideRecord { ID = ulong.MaxValue }]);

        var reloaded = new DataTable<WideRecord>(new TestSource(table.Write(new DtblDataTableWriter())),
            new DtblDataTableReader(), "dtbl");

        Assert.That(reloaded.GetEntry(ulong.MaxValue)?.ID, Is.EqualTo(ulong.MaxValue));
    }

    [Test]
    public void RootTableRejectsDuplicateIdentifiers()
    {
        var table = new DataTable<WideRecord>([new WideRecord { ID = 7 }, new WideRecord { ID = 7 }]);

        Assert.Throws<InvalidDataException>(() => _ = table.Entries);
    }

    [Test]
    public void RootTableRejectsIncorrectModelArrayLengthsWhenWriting()
    {
        var table = new DataTable<Record>([new Record { ID = 7, Values = [1] }]);

        Assert.Throws<InvalidDataException>(() => table.Write(new DtblDataTableWriter()));
    }

    [TestCaseSource(nameof(InvalidColumns))]
    public void WriterRejectsInvalidColumnDictionaries(IReadOnlyDictionary<string, Array> fields)
    {
        Assert.Throws<InvalidDataException>(() => new DtblDataTableWriter().Write(fields));
    }

    private static IEnumerable<TestCaseData> InvalidColumns()
    {
        yield return new TestCaseData(new Dictionary<string, Array>
        {
            ["A"] = new uint[] { 1 }, ["B"] = Array.Empty<uint>(),
        }).SetName("WriterRejectsUnequalRowCounts");
        yield return new TestCaseData(new Dictionary<string, Array> { ["A"] = null! })
            .SetName("WriterRejectsNullColumnArrays");
        yield return new TestCaseData(new Dictionary<string, Array> { ["A"] = new uint[1, 1] })
            .SetName("WriterRejectsMultidimensionalColumnArrays");
        yield return new TestCaseData(new Dictionary<string, Array> { [""] = Array.Empty<uint>() })
            .SetName("WriterRejectsEmptyColumnNames");
        yield return new TestCaseData(new Dictionary<string, Array>
        {
            ["A"] = Array.Empty<uint>(), ["a"] = Array.Empty<uint>(),
        }).SetName("WriterRejectsCaseInsensitiveDuplicateColumns");
    }

    public enum State { Negative = -1, Positive = 2 }

    public sealed class Record
    {
        public uint ID = 0;
        [DataTableColumn("DisplayName")] public string Label = "";
        [DataTableFieldArray(2)] public uint[] Values = [0, 0];
        public bool Enabled = false;
        public State State = State.Positive;
    }

    public sealed class WideRecord
    {
        public ulong ID = 0;
    }

    private sealed class TestSource(byte[]? bytes = null) : IDataTableSource
    {
        public int Reads { get; private set; }
        public byte[] Read(string path) { Reads++; return bytes ?? []; }
    }

    private sealed class TestReader(IReadOnlyDictionary<string, Array> fields) : IDataTableReader
    {
        public int Reads { get; private set; }
        public IReadOnlyDictionary<string, Array> Read(byte[] bytes) { Reads++; return fields; }
    }

    private sealed class TestWriter : IDataTableWriter
    {
        public IReadOnlyDictionary<string, Array>? Fields { get; private set; }
        public byte[] Write(IReadOnlyDictionary<string, Array> fields) { Fields = fields; return [42]; }
    }
}
