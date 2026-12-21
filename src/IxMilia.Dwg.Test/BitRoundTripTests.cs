using System;
using System.IO;
using Xunit;

namespace IxMilia.Dwg.Test
{
    public class BitRoundTripTests
    {
        private static void RoundTrip<T>(Action<BitWriter> writerAction, Func<BitReader, T> readerAction, T expected)
        {
            using (var ms = new MemoryStream())
            {
                var writer = new BitWriter(ms);
                writerAction(writer);
                writer.Flush();
                ms.Seek(0, SeekOrigin.Begin);

                var buffer = new byte[ms.Length];
                ms.Read(buffer, 0, buffer.Length);
                var reader = new BitReader(buffer);
                var actual = readerAction(reader);

                Assert.Equal(expected, actual);
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(42)]
        [InlineData(256)]
        [InlineData(342)]
        public void RoundTrip_BS(short value)
        {
            RoundTrip(writer => writer.Write_BS(value), reader => reader.Read_BS(), value);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(15)]
        [InlineData(257)]
        public void RoundTrip_BL(int value)
        {
            RoundTrip(writer => writer.Write_BL(value), reader => reader.Read_BL(), value);
        }

        [Theory]
        [InlineData(0.0)]
        [InlineData(1.0)]
        [InlineData(23.0)]
        public void RoundTrip_BD(double value)
        {
            RoundTrip(writer => writer.Write_BD(value), reader => reader.Read_BD(), value);
        }

        [Theory]
        [InlineData(4610)]
        [InlineData(112823273)]
        [InlineData(-1413)]
        [InlineData(64)]
        [InlineData(0)]
        public void RoundTrip_MC(int value)
        {
            RoundTrip(writer => writer.Write_MC(value), reader => reader.Read_MC(), value);
        }

        [Fact]
        public void RoundTrip_MS()
        {
            var value = 4650033;
            RoundTrip(writer => writer.Write_MS(value), reader => reader.Read_MS(), value);
        }

        [Fact]
        public void RoundTrip_H()
        {
            var value = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x05E7);
            RoundTrip(writer => writer.Write_H(value), reader => reader.Read_H(), value);
        }

        [Theory]
        [InlineData(0.0, 0.0, 1.0)]
        [InlineData(0.0, 1.0, 0.0)]
        [InlineData(1.5, 2.5, 3.5)]
        public void RoundTrip_BE(double x, double y, double z)
        {
            var value = Tuple.Create(x, y, z);
            RoundTrip(writer => writer.Write_BE(value), reader => reader.Read_BE(), value);
        }

        [Theory]
        [InlineData(0.0)]
        [InlineData(1.0)]
        [InlineData(2.5)]
        public void RoundTrip_BT(double value)
        {
            RoundTrip(writer => writer.Write_BT(value), reader => reader.Read_BT(), value);
        }

        [Theory]
        [InlineData(1.0, 1.0, 1)] // same value, opcode 00
        [InlineData(1.0000000000000002, 1.0, 5)] // only the low 4 bytes differ, opcode 01
        [InlineData(1.001, 1.0, 7)] // bytes 5 and 6 differ, opcode 10
        [InlineData(123.456, 1.0, 9)] // completely different, opcode 11
        [InlineData(0.0, 123.456, 9)]
        public void RoundTrip_DD(double value, double defaultValue, int expectedByteCount)
        {
            RoundTrip(writer => writer.Write_DD(value, defaultValue), reader => reader.Read_DD(defaultValue), value);
            using (var ms = new MemoryStream())
            {
                var writer = new BitWriter(ms);
                writer.Write_DD(value, defaultValue);
                Assert.Equal(expectedByteCount, writer.AsBytes().Length);
            }
        }

        [Fact]
        public void Read_DD_PatchesDefaultBytes()
        {
            // opcode 10, then bytes 5/6 of the double, then bytes 1-4
            var reader = new BitReader(new byte[] { 0b10_000000, 0b01_000000, 0b00_000000, 0b01_000000, 0b00_000000, 0b00_000000, 0b00_000000 });
            var defaultBits = BitConverter.DoubleToInt64Bits(1.0);
            var expectedBits = (defaultBits & unchecked((long)0xFFFF_0000_0000_0000)) | (0x0001L << 32) | 0x01;
            Assert.Equal(BitConverter.Int64BitsToDouble(expectedBits), reader.Read_DD(1.0));
        }
    }
}
