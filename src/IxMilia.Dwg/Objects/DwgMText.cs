namespace IxMilia.Dwg.Objects
{
    public partial class DwgMText
    {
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
