using System;
using System.IO;
using System.Text;
using UAssetAPI.UnrealTypes;
using UAssetAPI.Unversioned;

namespace UAssetAPI
{
    /// <summary>
    /// Reads primitive data types from .usmap files.
    /// </summary>
    public class UsmapBinaryReader : BinaryReader
    {
        public Usmap File;

        public UsmapBinaryReader(Stream stream, Usmap file) : base(stream)
        {
            File = file;
        }

        private byte[] ReverseIfBigEndian(byte[] data)
        {
            if (!BitConverter.IsLittleEndian) Array.Reverse(data);
            return data;
        }

        public override short ReadInt16()
        {
            return BitConverter.ToInt16(ReverseIfBigEndian(base.ReadBytes(2)), 0);
        }

        public override ushort ReadUInt16()
        {
            return BitConverter.ToUInt16(ReverseIfBigEndian(base.ReadBytes(2)), 0);
        }

        public override int ReadInt32()
        {
            return BitConverter.ToInt32(ReverseIfBigEndian(base.ReadBytes(4)), 0);
        }

        public override uint ReadUInt32()
        {
            return BitConverter.ToUInt32(ReverseIfBigEndian(base.ReadBytes(4)), 0);
        }

        public override long ReadInt64()
        {
            return BitConverter.ToInt64(ReverseIfBigEndian(base.ReadBytes(8)), 0);
        }

        public override ulong ReadUInt64()
        {
            return BitConverter.ToUInt64(ReverseIfBigEndian(base.ReadBytes(8)), 0);
        }

        public override float ReadSingle()
        {
            return BitConverter.ToSingle(ReverseIfBigEndian(base.ReadBytes(4)), 0);
        }

        public override double ReadDouble()
        {
            return BitConverter.ToDouble(ReverseIfBigEndian(base.ReadBytes(8)), 0);
        }

        public override string ReadString()
        {
            return ReadString(-1);
        }

        public string ReadString(int fixedLength = -1)
        {
            int length = fixedLength > -1 ? fixedLength : this.ReadByte();
            switch (length)
            {
                case 0:
                    return null;
                default:
                    byte[] data = this.ReadBytes(length);
                    return Encoding.ASCII.GetString(data, 0, data.Length);
            }
        }

        public virtual FString ReadFString()
        {
            int length = this.ReadInt32();
            if (length > MainSerializer.MaxSerializedArrayLength) throw new InvalidOperationException($"Invalid FString length: {length}"); // some parsing error is obviously occurring if we have extremely large strings
            switch (length)
            {
                case < 0:
                    var len = -length * 2;
                    Span<byte> data = len < 512 ? stackalloc byte[len] : new byte[len];
                    BaseStream.ReadExactly(data);
                    return new FString(Encoding.Unicode.GetString(data[..^2]), Encoding.Unicode);
                case > 0:
                    data = length < 512 ? stackalloc byte[length] : new byte[length];
                    BaseStream.ReadExactly(data);
                    return new FString(Encoding.UTF8.GetString(data[..^1]), Encoding.UTF8);
                default:
                    return null;
            }
        }

        public string ReadName()
        {
            int val = ReadInt32();
            if (val < 0) return null;
            return File.NameMap[val];
        }
    }
}
