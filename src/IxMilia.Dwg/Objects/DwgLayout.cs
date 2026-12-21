namespace IxMilia.Dwg.Objects
{
    public partial class DwgLayout
    {
        public const string ModelLayoutName = "Model";
        public const string DefaultPaperLayoutName = "Layout1";

        /// <summary>
        /// The model or paper space block associated with this layout.
        /// </summary>
        public DwgBlockHeader? BlockHeader { get; set; }

        /// <summary>
        /// The last active viewport in this layout.
        /// </summary>
        public DwgViewPortEntity? LastActiveViewPort { get; set; }

        public DwgLayout(string name, DwgBlockHeader blockHeader)
            : this()
        {
            Name = name;
            BlockHeader = blockHeader;
        }

        internal override void OnBeforeObjectWrite(DwgVersionId version)
        {
            base.OnBeforeObjectWrite(version);
            _blockHeaderHandleReference = (BlockHeader?.Handle ?? default(DwgHandle)).MakeHandleReference(DwgHandleReferenceCode.HardPointer);
            _lastActiveViewPortHandleReference = (LastActiveViewPort?.Handle ?? default(DwgHandle)).MakeHandleReference(DwgHandleReferenceCode.HardPointer);
        }

        internal override void OnAfterObjectRead(BitReader reader, DwgObjectCache objectCache, DwgVersionId version)
        {
            // the block header and viewport refer back to this layout, so they're resolved once everything has been read
            var blockHeaderHandle = ResolveHandleReference(_blockHeaderHandleReference);
            if (!blockHeaderHandle.IsNull)
            {
                objectCache.GetObjectLazy(blockHeaderHandle, blockHeader => BlockHeader = blockHeader as DwgBlockHeader, allowNull: true);
            }

            var viewPortHandle = ResolveHandleReference(_lastActiveViewPortHandleReference);
            if (!viewPortHandle.IsNull)
            {
                objectCache.GetObjectLazy(viewPortHandle, viewPort => LastActiveViewPort = viewPort as DwgViewPortEntity, allowNull: true);
            }
        }
    }
}
