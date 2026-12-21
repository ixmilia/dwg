namespace IxMilia.Dwg.Objects
{
    public partial class DwgTolerance
    {
        /// <summary>
        /// The dimension style (R2000+).
        /// </summary>
        public DwgDimStyle? DimensionStyle { get; set; }

        private DwgHandleReference _dimStyleHandleReference;

        internal override void ReadPostData(BitReader reader, DwgVersionId version)
        {
            if (version >= DwgVersionId.R2000)
            {
                _dimStyleHandleReference = reader.Read_H();
            }
        }

        internal override void OnAfterEntityRead(BitReader reader, DwgObjectCache objectCache, DwgVersionId version)
        {
            if (version >= DwgVersionId.R2000)
            {
                DimensionStyle = objectCache.GetObjectOrDefault<DwgDimStyle>(reader, ResolveHandleReference(_dimStyleHandleReference));
            }
        }

        internal override void OnBeforeEntityWrite(DwgVersionId version)
        {
            _dimStyleHandleReference = (DimensionStyle?.Handle ?? default(DwgHandle)).MakeHandleReference(DwgHandleReferenceCode.SoftOwner);
        }

        internal override void WritePostData(BitWriter writer, DwgVersionId version)
        {
            if (version >= DwgVersionId.R2000)
            {
                writer.Write_H(_dimStyleHandleReference);
            }
        }
    }
}
