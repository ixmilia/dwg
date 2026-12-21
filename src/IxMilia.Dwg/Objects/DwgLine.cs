namespace IxMilia.Dwg.Objects
{
    public partial class DwgLine
    {
        public DwgLine(DwgPoint p1, DwgPoint p2)
            : this()
        {
            P1 = p1;
            P2 = p2;
        }

        private void ReadR2000Points(BitReader reader, DwgVersionId version)
        {
            var zIsZero = reader.Read_B();
            var x1 = reader.Read_RD();
            var x2 = reader.Read_DD(x1);
            var y1 = reader.Read_RD();
            var y2 = reader.Read_DD(y1);
            var z1 = 0.0;
            var z2 = 0.0;
            if (!zIsZero)
            {
                z1 = reader.Read_RD();
                z2 = reader.Read_DD(z1);
            }

            P1 = new DwgPoint(x1, y1, z1);
            P2 = new DwgPoint(x2, y2, z2);
        }

        private void WriteR2000Points(BitWriter writer, DwgVersionId version)
        {
            var zIsZero = P1.Z == 0.0 && P2.Z == 0.0;
            writer.Write_B(zIsZero);
            writer.Write_RD(P1.X);
            writer.Write_DD(P2.X, P1.X);
            writer.Write_RD(P1.Y);
            writer.Write_DD(P2.Y, P1.Y);
            if (!zIsZero)
            {
                writer.Write_RD(P1.Z);
                writer.Write_DD(P2.Z, P1.Z);
            }
        }
    }
}
