namespace IxMilia.Dwg.Objects
{
    public partial class DwgFace3D
    {
        public DwgFace3D(DwgPoint firstCorner, DwgPoint secondCorner, DwgPoint thirdCorder, DwgPoint fourthCorner)
            : this()
        {
            FirstCorner = firstCorner;
            SecondCorner = secondCorner;
            ThirdCorner = thirdCorder;
            FourthCorner = fourthCorner;
        }

        private void ReadR2000Corners(BitReader reader, DwgVersionId version)
        {
            var hasNoFlags = reader.Read_B();
            var zIsZero = reader.Read_B();
            var x = reader.Read_RD();
            var y = reader.Read_RD();
            var z = zIsZero ? 0.0 : reader.Read_RD();
            FirstCorner = new DwgPoint(x, y, z);
            SecondCorner = ReadDefaultedPoint(reader, FirstCorner);
            ThirdCorner = ReadDefaultedPoint(reader, SecondCorner);
            FourthCorner = ReadDefaultedPoint(reader, ThirdCorner);
            InvisibilityFlags = hasNoFlags ? 0 : reader.Read_BS();
        }

        private void WriteR2000Corners(BitWriter writer, DwgVersionId version)
        {
            var hasNoFlags = InvisibilityFlags == 0;
            var zIsZero = FirstCorner.Z == 0.0;
            writer.Write_B(hasNoFlags);
            writer.Write_B(zIsZero);
            writer.Write_RD(FirstCorner.X);
            writer.Write_RD(FirstCorner.Y);
            if (!zIsZero)
            {
                writer.Write_RD(FirstCorner.Z);
            }

            WriteDefaultedPoint(writer, SecondCorner, FirstCorner);
            WriteDefaultedPoint(writer, ThirdCorner, SecondCorner);
            WriteDefaultedPoint(writer, FourthCorner, ThirdCorner);
            if (!hasNoFlags)
            {
                writer.Write_BS((short)InvisibilityFlags);
            }
        }

        private static DwgPoint ReadDefaultedPoint(BitReader reader, DwgPoint defaultPoint)
        {
            var x = reader.Read_DD(defaultPoint.X);
            var y = reader.Read_DD(defaultPoint.Y);
            var z = reader.Read_DD(defaultPoint.Z);
            return new DwgPoint(x, y, z);
        }

        private static void WriteDefaultedPoint(BitWriter writer, DwgPoint point, DwgPoint defaultPoint)
        {
            writer.Write_DD(point.X, defaultPoint.X);
            writer.Write_DD(point.Y, defaultPoint.Y);
            writer.Write_DD(point.Z, defaultPoint.Z);
        }
    }
}
