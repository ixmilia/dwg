namespace IxMilia.Dwg.Objects
{
    public partial class DwgAttributeDefinition
    {
        public DwgAttributeDefinition(string? defaultValue, string? tag, string? prompt)
            : this()
        {
            DefaultValue = defaultValue;
            Tag = tag;
            Prompt = prompt;
        }

        private void ReadR2000TextData(BitReader reader, DwgVersionId version)
        {
            var data = DwgR2000TextData.Read(reader);
            Elevation = data.Elevation;
            InsertionPoint = data.InsertionPoint;
            AlignmentPoint = data.AlignmentPoint;
            Extrusion = data.Extrusion;
            Thickness = data.Thickness;
            ObliqueAngle = data.ObliqueAngle;
            RotationAngle = data.RotationAngle;
            Height = data.Height;
            WidthFactor = data.WidthFactor;
            DefaultValue = data.Value;
            Generation = data.Generation;
            HorizontalAlignment = (DwgHorizontalTextJustification)data.HorizontalAlignment;
            VerticalAlignment = (DwgVerticalTextJustification)data.VerticalAlignment;
        }

        private void WriteR2000TextData(BitWriter writer, DwgVersionId version)
        {
            var data = new DwgR2000TextData()
            {
                Elevation = Elevation,
                InsertionPoint = InsertionPoint,
                AlignmentPoint = AlignmentPoint,
                Extrusion = Extrusion,
                Thickness = Thickness,
                ObliqueAngle = ObliqueAngle,
                RotationAngle = RotationAngle,
                Height = Height,
                WidthFactor = WidthFactor,
                Value = DefaultValue,
                Generation = Generation,
                HorizontalAlignment = (short)HorizontalAlignment,
                VerticalAlignment = (short)VerticalAlignment,
            };
            data.Write(writer);
        }

        /// <summary>
        /// The text style (R2000+).
        /// </summary>
        public DwgStyle? Style { get; set; }

        private DwgHandleReference _styleHandleReference;

        internal override void ReadPostData(BitReader reader, DwgVersionId version)
        {
            if (version >= DwgVersionId.R2000)
            {
                _styleHandleReference = reader.Read_H();
            }
        }

        internal override void OnAfterEntityRead(BitReader reader, DwgObjectCache objectCache, DwgVersionId version)
        {
            if (version >= DwgVersionId.R2000)
            {
                Style = objectCache.GetObjectOrDefault<DwgStyle>(reader, ResolveHandleReference(_styleHandleReference));
            }
        }

        internal override void OnBeforeEntityWrite(DwgVersionId version)
        {
            _styleHandleReference = (Style?.Handle ?? default(DwgHandle)).MakeHandleReference(DwgHandleReferenceCode.SoftOwner);
        }

        internal override void WritePostData(BitWriter writer, DwgVersionId version)
        {
            if (version >= DwgVersionId.R2000)
            {
                writer.Write_H(_styleHandleReference);
            }
        }
    }
}
