namespace IxMilia.Dwg.Objects
{
    public partial class DwgDictionaryWithDefault
    {
        /// <summary>
        /// The entry used when a requested entry isn't present.
        /// </summary>
        public DwgObject? DefaultEntry { get; set; }

        internal override void OnBeforeObjectWrite(DwgVersionId version)
        {
            base.OnBeforeObjectWrite(version);
            PrepareEntriesForWrite(_names);
            _defaultEntryHandleReference = (DefaultEntry?.Handle ?? default(DwgHandle)).MakeHandleReference(DwgHandleReferenceCode.SoftOwner);
        }

        internal override void OnAfterObjectRead(BitReader reader, DwgObjectCache objectCache, DwgVersionId version)
        {
            ReadEntries(reader, objectCache, _names);
            DefaultEntry = objectCache.GetObjectOrDefault<DwgObject>(reader, ResolveHandleReference(_defaultEntryHandleReference));
        }
    }
}
