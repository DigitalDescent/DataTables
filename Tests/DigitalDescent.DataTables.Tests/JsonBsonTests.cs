using System.Buffers.Binary;
using System.Text;
using DigitalDescent.DataTables.Abstractions;
using DigitalDescent.DataTables.Abstractions.Attributes;
using DigitalDescent.DataTables.Formats.Dtbl;
using DigitalDescent.DataTables.Formats.Newtonsoft;
using Newtonsoft.Json;
using Newtonsoft.Json.Bson;
using Newtonsoft.Json.Linq;

namespace DigitalDescent.DataTables.Tests;

[TestFixture]
public sealed class JsonBsonTests
{
    private static IDataTableReader Reader(bool bson) => bson ? new BsonDataTableReader() : new JsonDataTableReader();
    private static IDataTableWriter Writer(bool bson) => bson ? new BsonDataTableWriter() : new JsonDataTableWriter();

    [TestCase(false)]
    [TestCase(true)]
    public void RoundTripRetainsTypesOrderAndBoundaryValues(bool bson)
    {
        var fields = new Dictionary<string, Array>
        {
            ["UInt"] = new uint[] { 0, uint.MaxValue, 42, 1, 2 },
            ["Single"] = new[] { -0f, float.MaxValue, float.Epsilon, float.PositiveInfinity, float.NaN },
            ["Boolean"] = new[] { true, false, true, false, true },
            ["ULong"] = new ulong[] { 0, ulong.MaxValue, 1ul << 63, 1ul << 53 | 1, 1 },
            ["String"] = new string[] { "wide \u03a9 \ud83d\ude80", "", "2026-12-23T00:00:00Z", "null\0character", null! },
        };

        var result = Reader(bson).Read(Writer(bson).Write(fields));

        Assert.That(result.Keys, Is.EqualTo(fields.Keys));
        foreach (var field in fields)
        {
            Assert.That(result[field.Key].GetType(), Is.EqualTo(field.Value.GetType()), field.Key);
            if (field.Value is float[] floats)
            {
                var actual = (float[])result[field.Key];
                for (int i = 0; i < floats.Length; i++)
                {
                    if (float.IsNaN(floats[i]))
                        Assert.That(actual[i], Is.NaN);
                    else
                        Assert.That(BitConverter.SingleToUInt32Bits(actual[i]), Is.EqualTo(BitConverter.SingleToUInt32Bits(floats[i])));
                }
            }
            else
            {
                Assert.That(result[field.Key], Is.EqualTo(field.Value), field.Key);
            }
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void EmptyColumnsRetainEverySupportedType(bool bson)
    {
        var fields = new Dictionary<string, Array>
        {
            ["UInt"] = Array.Empty<uint>(), ["Single"] = Array.Empty<float>(),
            ["Boolean"] = Array.Empty<bool>(), ["ULong"] = Array.Empty<ulong>(), ["String"] = Array.Empty<string>(),
        };

        var result = Reader(bson).Read(Writer(bson).Write(fields));

        foreach (var field in fields)
        {
            Assert.That(result[field.Key].GetType(), Is.EqualTo(field.Value.GetType()));
            Assert.That(result[field.Key], Is.Empty);
        }
        Assert.That(Reader(bson).Read(Writer(bson).Write(new Dictionary<string, Array>())), Is.Empty);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void RootTableCanConvertThroughJsonBsonAndDtbl(bool bson)
    {
        var table = new DataTable<Record>([new Record
        {
            ID = ulong.MaxValue, Label = "example", Enabled = true, Values = [4, 8], Rate = -12.5f,
        }]);
        byte[] encoded = table.Write(Writer(bson));
        var reloaded = new DataTable<Record>(new Source(encoded), Reader(bson), "input");
        byte[] dtbl = reloaded.Write(new DtblDataTableWriter());
        byte[] converted = Writer(!bson).Write(new DtblDataTableReader().Read(dtbl));
        var final = new DataTable<Record>(new Source(converted), Reader(!bson), "output");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(final.GetEntry(ulong.MaxValue)?.Label, Is.EqualTo("example"));
            Assert.That(final.GetEntry(ulong.MaxValue)?.Values, Is.EqualTo(new uint[] { 4, 8 }));
            Assert.That(final.GetEntry(ulong.MaxValue)?.Enabled, Is.True);
            Assert.That(final.GetEntry(ulong.MaxValue)?.Rate, Is.EqualTo(-12.5f));
        }
    }

    [Test]
    public void JsonOutputIsAnInteroperableTypedColumnDocument()
    {
        var fields = new Dictionary<string, Array> { ["ID"] = new[] { ulong.MaxValue }, ["Name"] = new[] { "example" } };
        byte[] bytes = new JsonDataTableWriter().Write(fields);

        using var document = System.Text.Json.JsonDocument.Parse(bytes);
        var columns = document.RootElement.GetProperty("columns");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(columns[0].GetProperty("name").GetString(), Is.EqualTo("ID"));
            Assert.That(columns[0].GetProperty("type").GetString(), Is.EqualTo("uint64"));
            Assert.That(columns[0].GetProperty("values")[0].GetString(), Is.EqualTo("18446744073709551615"));
            Assert.That(columns[1].GetProperty("values")[0].GetString(), Is.EqualTo("example"));
        }
    }

    [Test]
    public void BsonOutputIsAStandardBsonDocument()
    {
        byte[] bytes = new BsonDataTableWriter().Write(new Dictionary<string, Array> { ["ID"] = new uint[] { 7 } });
        using var stream = new MemoryStream(bytes);
        using var reader = new BsonDataReader(stream);
        JObject document = JObject.Load(reader);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(BinaryPrimitives.ReadInt32LittleEndian(bytes), Is.EqualTo(bytes.Length));
            Assert.That(document["columns"]![0]!["values"]![0]!.Value<uint>(), Is.EqualTo(7));
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ReaderAcceptsAnIndependentlyConstructedDocument(bool bson)
    {
        const string json = "{\"columns\":[{\"name\":\"ID\",\"type\":\"uint32\",\"values\":[4294967295]},{\"name\":\"Rate\",\"type\":\"single\",\"values\":[\"-Infinity\"]}]}";
        var fields = Reader(bson).Read(EncodeDocument(json, bson));

        Assert.That(fields["ID"], Is.EqualTo(new uint[] { uint.MaxValue }));
        Assert.That(fields["Rate"], Is.EqualTo(new[] { float.NegativeInfinity }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void WriterRejectsInvalidColumnShapesAndTypes(bool bson)
    {
        var writer = Writer(bson);
        Assert.Throws<ArgumentNullException>(() => writer.Write(null!));
        Assert.Throws<InvalidDataException>(() => writer.Write(new Dictionary<string, Array> { ["A"] = null! }));
        Assert.Throws<InvalidDataException>(() => writer.Write(new Dictionary<string, Array> { ["A"] = new uint[1, 1] }));
        Assert.Throws<InvalidDataException>(() => writer.Write(new Dictionary<string, Array>
        {
            ["A"] = new uint[] { 1 }, ["B"] = Array.Empty<uint>(),
        }));
        Assert.Throws<InvalidDataException>(() => writer.Write(new Dictionary<string, Array>
        {
            ["A"] = Array.Empty<uint>(), ["a"] = Array.Empty<uint>(),
        }));
        Assert.Throws<InvalidDataException>(() => writer.Write(new Dictionary<string, Array> { [""] = Array.Empty<uint>() }));
        Assert.Throws<NotSupportedException>(() => writer.Write(new Dictionary<string, Array> { ["A"] = Array.Empty<object>() }));
    }

    [TestCaseSource(nameof(InvalidDocuments))]
    public void ReaderRejectsInvalidDocuments(string json, bool bson)
    {
        Assert.Throws<InvalidDataException>(() => Reader(bson).Read(EncodeDocument(json, bson)));
    }

    private static IEnumerable<TestCaseData> InvalidDocuments()
    {
        string[] documents =
        [
            "{}",
            "{\"columns\":{}}",
            "{\"columns\":[{}]}",
            "{\"columns\":[{\"name\":\"A\",\"type\":\"uint32\",\"values\":[-1]}]}",
            "{\"columns\":[{\"name\":\"A\",\"type\":\"uint32\",\"values\":[4294967296]}]}",
            "{\"columns\":[{\"name\":\"A\",\"type\":\"uint32\",\"values\":[\"1\"]}]}",
            "{\"columns\":[{\"name\":\"A\",\"type\":\"uint64\",\"values\":[\"18446744073709551616\"]}]}",
            "{\"columns\":[{\"name\":\"A\",\"type\":\"boolean\",\"values\":[1]}]}",
            "{\"columns\":[{\"name\":\"A\",\"type\":\"string\",\"values\":[1]}]}",
            "{\"columns\":[{\"name\":\"A\",\"type\":\"single\",\"values\":[\"1e1000\"]}]}",
            "{\"columns\":[{\"name\":\"A\",\"type\":\"single\",\"values\":[\"invalid\"]}]}",
            "{\"columns\":[{\"name\":\"\",\"type\":\"uint32\",\"values\":[]}]}",
            "{\"columns\":[{\"name\":\"A\",\"type\":\"uint32\",\"values\":[]},{\"name\":\"a\",\"type\":\"uint32\",\"values\":[]}]}",
            "{\"columns\":[{\"name\":\"A\",\"type\":\"uint32\",\"values\":[1]},{\"name\":\"B\",\"type\":\"uint32\",\"values\":[]}]}",
        ];
        for (int i = 0; i < documents.Length; i++)
        {
            yield return new TestCaseData(documents[i], false).SetName($"JsonRejectsInvalidDocument{i}");
            yield return new TestCaseData(documents[i], true).SetName($"BsonRejectsInvalidDocument{i}");
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ReaderRejectsUnknownColumnTypes(bool bson)
    {
        byte[] bytes = EncodeDocument("{\"columns\":[{\"name\":\"A\",\"type\":\"System.Object\",\"values\":[]}]}", bson);
        Assert.Throws<NotSupportedException>(() => Reader(bson).Read(bytes));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ReaderRejectsNullTruncatedAndTrailingInput(bool bson)
    {
        Assert.Throws<ArgumentNullException>(() => Reader(bson).Read(null!));
        byte[] bytes = Writer(bson).Write(new Dictionary<string, Array> { ["A"] = new uint[] { 7 } });
        Assert.That(() => Reader(bson).Read(bytes[..^2]), Throws.Exception);
        Assert.That(() => Reader(bson).Read([.. bytes, .. bytes]), Throws.Exception);
    }

    [Test]
    public void JsonRejectsDuplicatePropertiesAndInvalidUtf8()
    {
        var reader = new JsonDataTableReader();
        Assert.Throws<JsonReaderException>(() => reader.Read(Encoding.UTF8.GetBytes("{\"columns\":[],\"columns\":[]}")));
        Assert.Throws<DecoderFallbackException>(() => reader.Read([0xff]));
    }

    private static byte[] EncodeDocument(string json, bool bson)
    {
        if (!bson)
            return Encoding.UTF8.GetBytes(json);
        using var stream = new MemoryStream();
        using var writer = new BsonDataWriter(stream) { CloseOutput = false };
        JObject.Parse(json).WriteTo(writer);
        writer.Flush();
        return stream.ToArray();
    }

    public sealed class Record
    {
        public ulong ID = 0;
        [DataTableColumn("DisplayName")] public string Label = "";
        [DataTableFieldArray(2)] public uint[] Values = [0, 0];
        public bool Enabled = false;
        public float Rate = 0;
    }

    private sealed class Source(byte[] bytes) : IDataTableSource
    {
        public byte[] Read(string path) => bytes;
    }
}
