using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.IO;
using System.Text;
using UAssetAPI.Unversioned;

namespace UAssetAPI.Tests
{
    [TestClass]
    public class UsmapEnumTests
    {
        [TestMethod]
        public void DuplicateEnumNamesKeepSeparateExtensionIndices()
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
            writer.Write((ushort)0x30C4);
            writer.Write((byte)4);
            writer.Write(0); // no package version
            writer.Write((byte)0); // uncompressed
            writer.Write(0L); // both payload lengths filled below

            string[] names = { "Status", "/Game/A", "/Game/B", "First", "Second", "Data" };
            writer.Write(names.Length);
            foreach (string name in names)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(name);
                writer.Write((ushort)bytes.Length);
                writer.Write(bytes);
            }

            writer.Write(2);
            for (int i = 0; i < 2; i++)
            {
                writer.Write(0); // same short name
                writer.Write((ushort)1);
                writer.Write(0L);
                writer.Write(3 + i);
            }
            writer.Write(1); // one schema with an array, a gap and a scalar
            writer.Write(5);
            writer.Write(-1);
            writer.Write((ushort)4);
            writer.Write((ushort)2);
            void Property(ushort index, byte size, int name)
            {
                writer.Write(index);
                writer.Write(size);
                writer.Write(name);
                writer.Write((byte)UsmapPropertyType.IntProperty);
            }
            Property(0, 2, 3);
            Property(3, 1, 4);
            writer.Write("CEXT"u8);
            writer.Write((byte)0);
            writer.Write(2);
            void Extension(string tag, int size, int first, int second)
            {
                writer.Write(Encoding.ASCII.GetBytes(tag));
                writer.Write(17 + size); // version, enum count, two values, schema count and payload
                writer.Write((byte)0);
                writer.Write(2);
                writer.Write(first);
                writer.Write(second);
                writer.Write(1);
            }
            Extension("PPTH", 4, 1, 2);
            writer.Write(1); // /Game/A
            Extension("EATR", 25, 0, 1);
            writer.Write((byte)UsmapStructKind.UScriptStruct);
            writer.Write(0);
            writer.Write(2);
            writer.Write(8UL);
            writer.Write(16UL);
            int length = (int)stream.Length - 16;
            stream.Position = 8;
            writer.Write(length);
            writer.Write(length);
            stream.Position = 0;

            var map = new Usmap();
            using var reader = new UsmapBinaryReader(stream, map);
            map.ReadUSMAP(reader);
            Assert.AreEqual(0, map.FailedExtensions.Count);
            var first = map.EnumMap["/Game/A.Status"];
            var second = map.EnumMap["/Game/B.Status"];
            Assert.AreSame(first, map.EnumMap["Status"]);
            Assert.AreEqual("First", first.Values[0]);
            Assert.AreEqual("Second", second.Values[0]);
            Assert.AreEqual(0, first.EnumFlags);
            Assert.AreEqual(1, second.EnumFlags);
            var fields = map.Schemas["/Game/A.Data"].Properties;
            Assert.AreEqual(8UL, (ulong)fields[0].PropertyFlags);
            Assert.AreEqual(8UL, (ulong)fields[1].PropertyFlags);
            Assert.AreEqual(16UL, (ulong)fields[3].PropertyFlags);
        }
    }
}
