namespace IxMilia.Dwg.Objects
{
    /// <summary>
    /// The R2000+ text, attribute, and attribute definition data that is compressed with a set of data flags.
    /// </summary>
    internal class DwgR2000TextData
    {
        public double Elevation { get; set; }
        public DwgPoint InsertionPoint { get; set; } = DwgPoint.Origin;
        public DwgPoint AlignmentPoint { get; set; } = DwgPoint.Origin;
        public DwgVector Extrusion { get; set; } = DwgVector.ZAxis;
        public double Thickness { get; set; }
        public double ObliqueAngle { get; set; }
        public double RotationAngle { get; set; }
        public double Height { get; set; }
        public double WidthFactor { get; set; } = 1.0;
        public string? Value { get; set; }
        public short Generation { get; set; }
        public short HorizontalAlignment { get; set; }
        public short VerticalAlignment { get; set; }

        public static DwgR2000TextData Read(BitReader reader)
        {
            var data = new DwgR2000TextData();
            var dataFlags = reader.Read_RC();
            if ((dataFlags & 0x01) == 0)
            {
                data.Elevation = reader.Read_RD();
            }

            data.InsertionPoint = Converters.DoublePoint(reader.Read_2RD());
            if ((dataFlags & 0x02) == 0)
            {
                var x = reader.Read_DD(data.InsertionPoint.X);
                var y = reader.Read_DD(data.InsertionPoint.Y);
                data.AlignmentPoint = new DwgPoint(x, y, 0.0);
            }
            else
            {
                data.AlignmentPoint = data.InsertionPoint;
            }

            data.Extrusion = Converters.TripleVector(reader.Read_BE());
            data.Thickness = reader.Read_BT();
            if ((dataFlags & 0x04) == 0)
            {
                data.ObliqueAngle = reader.Read_RD();
            }

            if ((dataFlags & 0x08) == 0)
            {
                data.RotationAngle = reader.Read_RD();
            }

            data.Height = reader.Read_RD();
            if ((dataFlags & 0x10) == 0)
            {
                data.WidthFactor = reader.Read_RD();
            }

            data.Value = reader.Read_T();
            if ((dataFlags & 0x20) == 0)
            {
                data.Generation = reader.Read_BS();
            }

            if ((dataFlags & 0x40) == 0)
            {
                data.HorizontalAlignment = reader.Read_BS();
            }

            if ((dataFlags & 0x80) == 0)
            {
                data.VerticalAlignment = reader.Read_BS();
            }

            return data;
        }

        public void Write(BitWriter writer)
        {
            // like other writers, the alignment point is always written for non-default alignments, even if it matches the insertion point
            var writeAlignmentPoint = AlignmentPoint.X != InsertionPoint.X || AlignmentPoint.Y != InsertionPoint.Y || HorizontalAlignment != 0 || VerticalAlignment != 0;
            byte dataFlags = 0xFF;
            if (Elevation != 0.0) dataFlags &= unchecked((byte)~0x01);
            if (writeAlignmentPoint) dataFlags &= unchecked((byte)~0x02);
            if (ObliqueAngle != 0.0) dataFlags &= unchecked((byte)~0x04);
            if (RotationAngle != 0.0) dataFlags &= unchecked((byte)~0x08);
            if (WidthFactor != 1.0) dataFlags &= unchecked((byte)~0x10);
            if (Generation != 0) dataFlags &= unchecked((byte)~0x20);
            if (HorizontalAlignment != 0) dataFlags &= unchecked((byte)~0x40);
            if (VerticalAlignment != 0) dataFlags &= unchecked((byte)~0x80);

            writer.Write_RC(dataFlags);
            if ((dataFlags & 0x01) == 0)
            {
                writer.Write_RD(Elevation);
            }

            writer.Write_2RD(Converters.DoublePoint(InsertionPoint));
            if ((dataFlags & 0x02) == 0)
            {
                writer.Write_DD(AlignmentPoint.X, InsertionPoint.X);
                writer.Write_DD(AlignmentPoint.Y, InsertionPoint.Y);
            }

            writer.Write_BE(Converters.TripleVector(Extrusion));
            writer.Write_BT(Thickness);
            if ((dataFlags & 0x04) == 0)
            {
                writer.Write_RD(ObliqueAngle);
            }

            if ((dataFlags & 0x08) == 0)
            {
                writer.Write_RD(RotationAngle);
            }

            writer.Write_RD(Height);
            if ((dataFlags & 0x10) == 0)
            {
                writer.Write_RD(WidthFactor);
            }

            writer.Write_T(Value);
            if ((dataFlags & 0x20) == 0)
            {
                writer.Write_BS(Generation);
            }

            if ((dataFlags & 0x40) == 0)
            {
                writer.Write_BS(HorizontalAlignment);
            }

            if ((dataFlags & 0x80) == 0)
            {
                writer.Write_BS(VerticalAlignment);
            }
        }
    }
}
