using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace IxMilia.Dwg
{
    internal static class BitReaderExtensions
    {
        public static bool Read_B(this BitReader reader)
        {
            return reader.ReadBit() == 1;
        }

        public static int Read_BB(this BitReader reader)
        {
            return reader.ReadBits(2);
        }

        public static int Read_4B(this BitReader reader)
        {
            return reader.ReadBits(4);
        }

        public static short Read_BS(this BitReader reader)
        {
            var twoBits = reader.Read_BB();
            switch (twoBits)
            {
                case 0b00:
                    return reader.ReadShort();
                case 0b01:
                    return reader.ReadByte();
                case 0b10:
                    return 0;
                default:
                    return 256;
            }
        }

        public static int Read_BL(this BitReader reader)
        {
            var twoBits = reader.Read_BB();
            switch (twoBits)
            {
                case 0b00:
                    return reader.ReadInt();
                case 0b01:
                    return reader.ReadByte();
                case 0b10:
                    return 0;
                default:
                    throw new DwgReadException("Unsupported bit code.");
            }
        }

        public static Tuple<int, int> Read_2BL(this BitReader reader)
        {
            return Tuple.Create(reader.Read_BL(), reader.Read_BL());
        }

        public static double Read_BD(this BitReader reader)
        {
            var twoBits = reader.Read_BB();
            switch (twoBits)
            {
                case 0b00:
                    return reader.ReadDouble();
                case 0b01:
                    return 1.0;
                case 0b10:
                    return 0.0;
                default:
                    throw new DwgReadException("Unsupported bit code.");
            }
        }

        public static Tuple<double, double> Read_2BD(this BitReader reader)
        {
            return Tuple.Create(reader.Read_BD(), reader.Read_BD());
        }

        public static Tuple<double, double, double> Read_3BD(this BitReader reader)
        {
            return Tuple.Create(reader.Read_BD(), reader.Read_BD(), reader.Read_BD());
        }

        /// <summary>
        /// Bit extrusion (R2000+).  A single set bit indicates the default extrusion of (0, 0, 1).
        /// </summary>
        public static Tuple<double, double, double> Read_BE(this BitReader reader)
        {
            if (reader.Read_B())
            {
                return Tuple.Create(0.0, 0.0, 1.0);
            }

            return reader.Read_3BD();
        }

        /// <summary>
        /// Bit thickness (R2000+).  A single set bit indicates the default thickness of 0.0.
        /// </summary>
        public static double Read_BT(this BitReader reader)
        {
            if (reader.Read_B())
            {
                return 0.0;
            }

            return reader.Read_BD();
        }

        /// <summary>
        /// Bit double with default (R2000+).
        /// </summary>
        public static double Read_DD(this BitReader reader, double defaultValue)
        {
            var twoBits = reader.Read_BB();
            switch (twoBits)
            {
                case 0b00:
                    return defaultValue;
                case 0b01:
                    {
                        var bytes = BitConverter.GetBytes(defaultValue);
                        EnsureLittleEndian(bytes);
                        for (int i = 0; i < 4; i++)
                        {
                            bytes[i] = reader.ReadByte();
                        }

                        EnsureLittleEndian(bytes);
                        return BitConverter.ToDouble(bytes, 0);
                    }
                case 0b10:
                    {
                        var bytes = BitConverter.GetBytes(defaultValue);
                        EnsureLittleEndian(bytes);
                        bytes[4] = reader.ReadByte();
                        bytes[5] = reader.ReadByte();
                        for (int i = 0; i < 4; i++)
                        {
                            bytes[i] = reader.ReadByte();
                        }

                        EnsureLittleEndian(bytes);
                        return BitConverter.ToDouble(bytes, 0);
                    }
                default:
                    return reader.ReadDouble();
            }
        }

        private static void EnsureLittleEndian(byte[] bytes)
        {
            if (!BitConverter.IsLittleEndian)
            {
                Array.Reverse(bytes);
            }
        }

        public static byte Read_EC(this BitReader reader)
        {
            return reader.Read_RC();
        }

        public static byte Read_RC(this BitReader reader)
        {
            return reader.ReadByte();
        }

        public static byte[] Read_Bytes(this BitReader reader, int count)
        {
            return reader.ReadBytes(count);
        }

        public static short Read_RS(this BitReader reader)
        {
            return reader.ReadShort();
        }

        public static double Read_RD(this BitReader reader)
        {
            return reader.ReadDouble();
        }

        public static int Read_RL(this BitReader reader)
        {
            return reader.ReadInt();
        }

        public static Tuple<double, double> Read_2RD(this BitReader reader)
        {
            return Tuple.Create(reader.Read_RD(), reader.Read_RD());
        }

        public static Tuple<double, double, double> Read_3RD(this BitReader reader)
        {
            return Tuple.Create(reader.Read_RD(), reader.Read_RD(), reader.Read_RD());
        }

        public static int Read_MC(this BitReader reader, bool allowNegation = true)
        {
            // read bytes until no high bit
            var bytes = new Stack<byte>();
            byte b;
            do
            {
                b = reader.ReadByte();
                bytes.Push((byte)(b & 0x7F)); // only take lowest 7 bits
            } while ((b & 0x80) != 0); // while high bit set

            bool negate = false;
            if (allowNegation && (b & 0x40) != 0)
            {
                negate = true;
                bytes.Pop();
                bytes.Push((byte)(b & 0x3F));
            }

            // re-create number
            int result = 0;
            while (bytes.Any())
            {
                result = (result << 7) + bytes.Pop();
            }

            if (negate)
            {
                result *= -1;
            }

            return result;
        }

        public static int Read_MS(this BitReader reader)
        {
            // read shorts until no high bit
            var shorts = new Stack<short>();
            short s;
            do
            {
                s = reader.ReadShort();
                shorts.Push((short)(s & 0x7FFF)); // only take the lowest 15 bits
            } while ((s & 0x8000) != 0); // while high bit set

            // re-create number
            int result = 0;
            while (shorts.Any())
            {
                result = (result << 15) + shorts.Pop();
            }

            return result;
        }

        public static DwgHandleReference Read_H(this BitReader reader)
        {
            var code = reader.ReadBits(4);
            var counter = reader.ReadBits(4);
            var offset = 0;
            for (int i = 0; i < counter; i++)
            {
                var b = reader.ReadByte();
                offset = (offset << 8) + b;
            }

            return new DwgHandleReference((DwgHandleReferenceCode)code, (uint)offset);
        }

        public static string Read_T(this BitReader reader)
        {
            var length = reader.Read_BS();
            var sb = new StringBuilder();
            for (int i = 0; i < length; i++)
            {
                var b = reader.ReadByte();
                if (i == length - 1 && b == 0)
                {
                    // toss trailing null
                    break;
                }

                sb.Append((char)b);
            }

            return sb.ToString();
        }

        public static void ValidateBytes(this BitReader reader, byte[] expectedBytes)
        {
            for (int i = 0; i < expectedBytes.Length; i++)
            {
                var b = reader.ReadByte();
                if (b != expectedBytes[i])
                {
                    throw new DwgReadException($"Invalid sentinel byte.  Expected: 0x{expectedBytes[i]:X}, Actual: 0x{b:X}");
                }
            }
        }

        public static void ValidateSentinel(this BitReader reader, byte[] expectedSentinel)
        {
            if (expectedSentinel.Length != 16)
            {
                throw new InvalidOperationException("Expected sentinel must be 16 bytes");
            }

            reader.AlignToByte();
            ValidateBytes(reader, expectedSentinel);
        }

        public static ushort ComputeCRC(byte[] data, int offset, int length, ushort initialValue)
        {
            ushort dx = initialValue;
            for (int i = 0; i < length; i++)
            {
                dx = ComputeCRC(data[offset + i], dx);
            }

            return dx;
        }

        public static ushort ComputeCRC(byte value, ushort lastValue)
        {
            var dx = lastValue;
            var al = value ^ (dx & 0xFF);
            dx = (ushort)((dx >> 8) & 0xFF);
            dx = (ushort)(dx ^ crcTable[al & 0xFF]);
            return dx;
        }

        private static readonly int[] crcTable =
        {
            0x0000, 0xC0C1, 0xC181, 0x0140, 0xC301, 0x03C0, 0x0280, 0xC241,
            0xC601, 0x06C0, 0x0780, 0xC741, 0x0500, 0xC5C1, 0xC481, 0x0440,
            0xCC01, 0x0CC0, 0x0D80, 0xCD41, 0x0F00, 0xCFC1, 0xCE81, 0x0E40,
            0x0A00, 0xCAC1, 0xCB81, 0x0B40, 0xC901, 0x09C0, 0x0880, 0xC841,
            0xD801, 0x18C0, 0x1980, 0xD941, 0x1B00, 0xDBC1, 0xDA81, 0x1A40,
            0x1E00, 0xDEC1, 0xDF81, 0x1F40, 0xDD01, 0x1DC0, 0x1C80, 0xDC41,
            0x1400, 0xD4C1, 0xD581, 0x1540, 0xD701, 0x17C0, 0x1680, 0xD641,
            0xD201, 0x12C0, 0x1380, 0xD341, 0x1100, 0xD1C1, 0xD081, 0x1040,
            0xF001, 0x30C0, 0x3180, 0xF141, 0x3300, 0xF3C1, 0xF281, 0x3240,
            0x3600, 0xF6C1, 0xF781, 0x3740, 0xF501, 0x35C0, 0x3480, 0xF441,
            0x3C00, 0xFCC1, 0xFD81, 0x3D40, 0xFF01, 0x3FC0, 0x3E80, 0xFE41,
            0xFA01, 0x3AC0, 0x3B80, 0xFB41, 0x3900, 0xF9C1, 0xF881, 0x3840,
            0x2800, 0xE8C1, 0xE981, 0x2940, 0xEB01, 0x2BC0, 0x2A80, 0xEA41,
            0xEE01, 0x2EC0, 0x2F80, 0xEF41, 0x2D00, 0xEDC1, 0xEC81, 0x2C40,
            0xE401, 0x24C0, 0x2580, 0xE541, 0x2700, 0xE7C1, 0xE681, 0x2640,
            0x2200, 0xE2C1, 0xE381, 0x2340, 0xE101, 0x21C0, 0x2080, 0xE041,
            0xA001, 0x60C0, 0x6180, 0xA141, 0x6300, 0xA3C1, 0xA281, 0x6240,
            0x6600, 0xA6C1, 0xA781, 0x6740, 0xA501, 0x65C0, 0x6480, 0xA441,
            0x6C00, 0xACC1, 0xAD81, 0x6D40, 0xAF01, 0x6FC0, 0x6E80, 0xAE41,
            0xAA01, 0x6AC0, 0x6B80, 0xAB41, 0x6900, 0xA9C1, 0xA881, 0x6840,
            0x7800, 0xB8C1, 0xB981, 0x7940, 0xBB01, 0x7BC0, 0x7A80, 0xBA41,
            0xBE01, 0x7EC0, 0x7F80, 0xBF41, 0x7D00, 0xBDC1, 0xBC81, 0x7C40,
            0xB401, 0x74C0, 0x7580, 0xB541, 0x7700, 0xB7C1, 0xB681, 0x7640,
            0x7200, 0xB2C1, 0xB381, 0x7340, 0xB101, 0x71C0, 0x7080, 0xB041,
            0x5000, 0x90C1, 0x9181, 0x5140, 0x9301, 0x53C0, 0x5280, 0x9241,
            0x9601, 0x56C0, 0x5780, 0x9741, 0x5500, 0x95C1, 0x9481, 0x5440,
            0x9C01, 0x5CC0, 0x5D80, 0x9D41, 0x5F00, 0x9FC1, 0x9E81, 0x5E40,
            0x5A00, 0x9AC1, 0x9B81, 0x5B40, 0x9901, 0x59C0, 0x5880, 0x9841,
            0x8801, 0x48C0, 0x4980, 0x8941, 0x4B00, 0x8BC1, 0x8A81, 0x4A40,
            0x4E00, 0x8EC1, 0x8F81, 0x4F40, 0x8D01, 0x4DC0, 0x4C80, 0x8C41,
            0x4400, 0x84C1, 0x8581, 0x4540, 0x8701, 0x47C0, 0x4680, 0x8641,
            0x8201, 0x42C0, 0x4380, 0x8341, 0x4100, 0x81C1, 0x8081, 0x4040
        };
    }
}
