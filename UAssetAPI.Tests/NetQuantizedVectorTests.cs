using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;
using UAssetAPI.Unversioned;

namespace UAssetAPI.Tests
{
    [TestClass]
    public class NetQuantizedVectorTests
    {
        private static UAsset MakeAsset(string type, bool unversioned)
        {
            var fields = new ConcurrentDictionary<int, UsmapProperty>();
            for (int i = 0; i < 3; i++)
                fields[i] = new UsmapProperty(new[] { "X", "Y", "Z" }[i], i, 0, 1,
                    new UsmapPropertyData(UsmapPropertyType.DoubleProperty));
            var mappings = new Usmap { Schemas = new Dictionary<string, UsmapSchema>() };
            mappings.Schemas[type] = new UsmapSchema(type, null, 3, fields, false, null);
            var asset = new UAsset(EngineVersion.VER_UE5_8, mappings)
            {
                PackageFlags = unversioned ? EPackageFlags.PKG_UnversionedProperties : EPackageFlags.PKG_None,
                FolderName = new FString("/Game/Test/NetVector")
            };
            asset.ClearNameIndexList();
            return asset;
        }

        private static StructPropertyData Property(UAsset asset, string type) =>
            new StructPropertyData(new FName(asset, "TraceStart"), new FName(asset, type));

        [DataTestMethod]
        [DataRow("Vector_NetQuantize", false)]
        [DataRow("Vector_NetQuantizeNormal", false)]
        [DataRow("Vector_NetQuantize10", false)]
        [DataRow("Vector_NetQuantize100", false)]
        [DataRow("Vector_NetQuantize", true)]
        [DataRow("Vector_NetQuantizeNormal", true)]
        [DataRow("Vector_NetQuantize10", true)]
        [DataRow("Vector_NetQuantize100", true)]
        public void ReflectedCoordinatesPreserveFollowingFieldAndSupportEditing(string type, bool unversioned)
        {
            var asset = MakeAsset(type, unversioned);
            byte[] input;
            using (var stream = new MemoryStream())
            {
                using var writer = new AssetBinaryWriter(stream, Encoding.UTF8, true, asset);
                if (unversioned)
                {
                    // Independent fixture: skip 0, keep 3, last fragment; three doubles.
                    writer.Write((ushort)0x0700);
                    writer.Write(1139.5054152192201);
                    writer.Write(-28.819978513521647);
                    writer.Write(436.2184676902382);
                }
                else
                {
                    var expected = Property(asset, type);
                    expected.Value = new List<PropertyData>
                    {
                        new DoublePropertyData(new FName(asset, "X")) { Value = 1139.5054152192201 },
                        new DoublePropertyData(new FName(asset, "Y")) { Value = -28.819978513521647 },
                        new DoublePropertyData(new FName(asset, "Z")) { Value = 436.2184676902382 }
                    };
                    foreach (var field in expected.Value)
                        field.PropertyTypeName = new FPropertyTypeName(new List<FPropertyTypeNameNode>
                        {
                            new FPropertyTypeNameNode { Name = new FName(asset, "DoubleProperty"), InnerCount = 0 }
                        });
                    expected.Write(writer, false, PropertySerializationContext.StructFallback);
                }
                writer.Write(new FString("Following field must remain aligned"));
                input = stream.ToArray();
            }

            var parsed = Property(asset, type);
            using (var reader = new AssetBinaryReader(new MemoryStream(input), asset))
            {
                parsed.Read(reader, false, 1);
                Assert.AreEqual(3, parsed.Value.Count);
                Assert.AreEqual(1139.5054152192201, ((DoublePropertyData)parsed["X"]).Value);
                Assert.AreEqual(-28.819978513521647, ((DoublePropertyData)parsed["Y"]).Value);
                Assert.AreEqual(436.2184676902382, ((DoublePropertyData)parsed["Z"]).Value);
                Assert.AreEqual("Following field must remain aligned", reader.ReadFString().ToString());
                Assert.AreEqual(reader.BaseStream.Length, reader.BaseStream.Position);
            }
            using (var stream = new MemoryStream())
            {
                using var writer = new AssetBinaryWriter(stream, Encoding.UTF8, true, asset);
                parsed.Write(writer, false);
                writer.Write(new FString("Following field must remain aligned"));
                CollectionAssert.AreEqual(input, stream.ToArray());
            }
            ((DoublePropertyData)parsed["X"]).Value = 42.125;
            using (var stream = new MemoryStream())
            {
                using var writer = new AssetBinaryWriter(stream, Encoding.UTF8, true, asset);
                parsed.Write(writer, false);
                var edited = Property(asset, type);
                using var reader = new AssetBinaryReader(new MemoryStream(stream.ToArray()), asset);
                edited.Read(reader, false, 1);
                Assert.AreEqual(42.125, ((DoublePropertyData)edited["X"]).Value);
                Assert.AreEqual(-28.819978513521647, ((DoublePropertyData)edited["Y"]).Value);
            }
        }

        [DataTestMethod]
        [DataRow("Vector_NetQuantize")]
        [DataRow("Vector_NetQuantizeNormal")]
        [DataRow("Vector_NetQuantize10")]
        [DataRow("Vector_NetQuantize100")]
        public void WholeStructZeroMaskRemainsPayloadFree(string type)
        {
            var asset = MakeAsset(type, true);
            var fields = new ConcurrentDictionary<int, UsmapProperty>();
            fields[0] = new UsmapProperty("TraceStart", 0, 0, 1, new UsmapStructData(type));
            asset.Mappings.Schemas["Owner"] = new UsmapSchema("Owner", null, 1, fields, false, null);
            var owner = new FName(asset, "Owner");
            byte[] input = { 0x80, 0x03, 0x01 };
            using var reader = new AssetBinaryReader(new MemoryStream(input), asset);
            var header = new FUnversionedHeader(reader);
            var property = MainSerializer.Read(reader, null, owner, null, header, true);
            Assert.IsTrue(property.IsZero);
            Assert.IsTrue(property.CanBeZero(asset));
            Assert.AreEqual((long)input.Length, reader.BaseStream.Position);
            var properties = new List<PropertyData> { property };
            using var output = new MemoryStream();
            using var writer = new AssetBinaryWriter(output, Encoding.UTF8, true, asset);
            MainSerializer.GenerateUnversionedHeader(ref properties, owner, null, asset).Write(writer);
            MainSerializer.Write(property, writer, true);
            CollectionAssert.AreEqual(input, output.ToArray());
        }

        [DataTestMethod]
        [DataRow("Vector_NetQuantize")]
        [DataRow("Vector_NetQuantizeNormal")]
        [DataRow("Vector_NetQuantize10")]
        [DataRow("Vector_NetQuantize100")]
        public void ZeroMaskDoesNotConsumeCoordinateBytes(string type)
        {
            var asset = MakeAsset(type, true);
            using var stream = new MemoryStream();
            using var writer = new AssetBinaryWriter(stream, Encoding.UTF8, true, asset);
            writer.Write((ushort)0x0780); // Three values, with a zero mask.
            writer.Write((byte)0x05); // X and Z are zero; only Y has payload.
            writer.Write(2.5);
            var input = stream.ToArray();
            using var reader = new AssetBinaryReader(new MemoryStream(input), asset);
            var value = Property(asset, type);
            value.Read(reader, false, 1);
            Assert.AreEqual(0.0, ((DoublePropertyData)value["X"]).Value);
            Assert.AreEqual(2.5, ((DoublePropertyData)value["Y"]).Value);
            Assert.AreEqual(0.0, ((DoublePropertyData)value["Z"]).Value);
            Assert.AreEqual((long)input.Length, reader.BaseStream.Position);
            using var output = new MemoryStream();
            using var outputWriter = new AssetBinaryWriter(output, Encoding.UTF8, true, asset);
            value.Write(outputWriter, false);
            CollectionAssert.AreEqual(input, output.ToArray());
        }
    }
}
