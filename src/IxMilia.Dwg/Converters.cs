using System;

namespace IxMilia.Dwg
{
    internal static class Converters
    {
        private static DateTime JulianDublinBase = new DateTime(1899, 12, 31, 0, 0, 0);
        private const int JulianDublinOffset = 2415020;

        // R2000+ line weights are stored as an index into this table; values 29-31 are ByLayer/ByBlock/Default
        private static readonly short[] LineWeights = new short[]
        {
            0, 5, 9, 13, 15, 18, 20, 25, 30, 35, 40, 50, 53, 60, 70, 80, 90, 100, 106, 120, 140, 158, 200, 211,
            0, 0, 0, 0, 0,
            (short)DwgLineWeight.ByLayer,
            (short)DwgLineWeight.ByBlock,
            (short)DwgLineWeight.Default,
        };

        public static DwgLineWeight LineWeight(int rawValue)
        {
            return (DwgLineWeight)LineWeights[rawValue & 0x1F];
        }

        public static byte LineWeight(DwgLineWeight lineWeight)
        {
            var index = Array.IndexOf(LineWeights, (short)lineWeight);
            if (index < 0)
            {
                throw new InvalidOperationException($"Unsupported line weight value {(short)lineWeight}.");
            }

            return (byte)index;
        }

        public static bool BoolByte(byte value)
        {
            return value != 0;
        }

        public static byte BoolByte(bool value)
        {
            return value ? (byte)1 : (byte)0;
        }

        public static bool BoolShort(short value)
        {
            return value != 0;
        }

        public static short BoolShort(bool value)
        {
            return value ? (short)1 : (short)0;
        }

        public static T BoolToEnum<T>(bool value) where T : struct
        {
            return default(T);
        }

        public static DwgPoint DoublePoint(Tuple<double, double> value)
        {
            return new DwgPoint(value.Item1, value.Item2, 0.0);
        }

        public static Tuple<double, double> DoublePoint(DwgPoint p)
        {
            return Tuple.Create(p.X, p.Y);
        }

        public static DwgPoint TriplePoint(Tuple<double, double, double> value)
        {
            return new DwgPoint(value.Item1, value.Item2, value.Item3);
        }

        public static Tuple<double, double, double> TriplePoint(DwgPoint p)
        {
            return Tuple.Create(p.X, p.Y, p.Z);
        }

        public static DwgVector DoubleVector(Tuple<double, double> value)
        {
            return new DwgVector(value.Item1, value.Item2, 0.0);
        }

        public static Tuple<double, double> DoubleVector(DwgVector v)
        {
            return Tuple.Create(v.X, v.Y);
        }

        public static DwgVector TripleVector(Tuple<double, double, double> value)
        {
            return new DwgVector(value.Item1, value.Item2, value.Item3);
        }

        public static Tuple<double, double, double> TripleVector(DwgVector v)
        {
            return Tuple.Create(v.X, v.Y, v.Z);
        }

        public static DateTime JulianDate(Tuple<int, int> value)
        {
            var dublinOffset = value.Item1 - JulianDublinOffset;
            var date = JulianDublinBase.AddDays(dublinOffset).AddMilliseconds(value.Item2);
            return date;
        }

        public static Tuple<int, int> JulianDate(DateTime value)
        {
            var dublinOffset = value - JulianDublinBase;
            var fractionalDay = dublinOffset.Add(System.TimeSpan.FromDays(-dublinOffset.Days));
            return Tuple.Create(dublinOffset.Days + JulianDublinOffset, (int)fractionalDay.TotalMilliseconds);
        }

        public static TimeSpan TimeSpan(Tuple<int, int> value)
        {
            var days = System.TimeSpan.FromDays(value.Item1);
            var msIntoDay = System.TimeSpan.FromMilliseconds(value.Item2);
            return days.Add(msIntoDay);
        }

        public static Tuple<int, int> TimeSpan(TimeSpan value)
        {
            var days = value.Days;
            var msIntoDay = (value - System.TimeSpan.FromDays(days)).Milliseconds;
            return Tuple.Create(days, msIntoDay);
        }

        public static void SetFlag(ref int flags, int mask)
        {
            flags |= mask;
        }

        public static void ClearFlag(ref int flags, int mask)
        {
            flags &= ~mask;
        }

        public static bool GetFlag(int flags, int mask)
        {
            return (flags & mask) != 0;
        }

        public static void SetFlag(bool value, ref int flags, int mask)
        {
            if (value) SetFlag(ref flags, mask);
            else ClearFlag(ref flags, mask);
        }

        public static double NegativeIfEqual(double value1, double value2)
        {
            return value1 == value2
                ? -Math.Abs(value1)
                : value1;
        }
    }
}
