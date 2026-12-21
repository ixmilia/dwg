namespace IxMilia.Dwg.Objects
{
    public partial class DwgDictionary
    {
        internal override void OnBeforeObjectWrite(DwgVersionId version)
        {
            base.OnBeforeObjectWrite(version);
            PrepareEntriesForWrite(_names);
        }

        internal override void OnAfterObjectRead(BitReader reader, DwgObjectCache objectCache, DwgVersionId version)
        {
            ReadEntries(reader, objectCache, _names);
        }
    }
}
