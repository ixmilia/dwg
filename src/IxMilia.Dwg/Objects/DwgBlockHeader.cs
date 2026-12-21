using System;
using System.Collections.Generic;
using System.Linq;

namespace IxMilia.Dwg.Objects
{
    public partial class DwgBlockHeader : DwgObject
    {
        public DwgBlock Block { get; set; } = new DwgBlock();
        public DwgEndBlock EndBlock { get; set; } = new DwgEndBlock();
        public List<DwgEntity> Entities { get; } = new List<DwgEntity>();

        public const string ModelSpaceBlockName = "*MODEL_SPACE";
        public const string PaperSpaceBlockName = "*PAPER_SPACE";

        public bool IsModelSpaceBlock => string.Compare(Name, ModelSpaceBlockName, StringComparison.OrdinalIgnoreCase) == 0;
        public bool IsPaperSpaceBlock => string.Compare(Name, PaperSpaceBlockName, StringComparison.OrdinalIgnoreCase) == 0;

        /// <summary>
        /// The block description (R2000+).
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// The raw preview image data (R2000+).
        /// </summary>
        public byte[] PreviewData { get; set; } = new byte[0];

        internal int _insertCount;

        /// <summary>
        /// The layout associated with this block (R2000+).
        /// </summary>
        public DwgLayout? Layout { get; set; }

        private void ReadR2000BlockData(BitReader reader, DwgVersionId version)
        {
            _insertCount = 0;
            while (reader.Read_RC() != 0)
            {
                _insertCount++;
            }

            Description = reader.Read_T();
            var previewSize = reader.Read_BL();
            PreviewData = reader.Read_Bytes(previewSize);
        }

        private void WriteR2000BlockData(BitWriter writer, DwgVersionId version)
        {
            _insertCount = _insertHandleReferences.Count;
            for (int i = 0; i < _insertCount; i++)
            {
                writer.Write_RC(1);
            }

            writer.Write_RC(0);
            writer.Write_T(Description);
            writer.Write_BL(PreviewData.Length);
            writer.Write_Bytes(PreviewData);
        }

        public DwgBlockHeader(string name)
            : this()
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException(nameof(name), "Name cannot be empty.");
            }

            Name = name;
            Block = new DwgBlock(name);
            EndBlock = new DwgEndBlock();
        }

        public void SetLayer(DwgLayer layer)
        {
            Block.Layer = layer;
            EndBlock.Layer = layer;
        }

        internal override DwgHandleReferenceCode ExpectedNullHandleCode => DwgHandleReferenceCode.SoftOwner;

        internal override IEnumerable<DwgObject> ChildItems
        {
            get
            {
                yield return Block;
                yield return EndBlock;
                foreach (var entity in Entities)
                {
                    yield return entity;
                }
            }
        }

        internal override void OnBeforeObjectWrite(DwgVersionId version)
        {
            base.OnBeforeObjectWrite(version);
            BlockEntityHandleReference = Block.MakeHandleReference(DwgHandleReferenceCode.SoftPointer);
            EndBlockEntityHandleReference = EndBlock.MakeHandleReference(DwgHandleReferenceCode.SoftPointer);
            LayoutHandleReference = (Layout?.Handle ?? default(DwgHandle)).MakeHandleReference(DwgHandleReferenceCode.SoftOwner);
            if (Entities.Count == 0)
            {
                _firstEntityHandleReference = new DwgHandleReference(DwgHandleReferenceCode.HardPointer, 0);
                _lastEntityHandleReference = new DwgHandleReference(DwgHandleReferenceCode.HardPointer, 0);
            }
            else
            {
                var flatList = DwgEntityHelpers.FlattenAndAssignPointersForWrite(Entities).OfType<DwgEntity>().ToArray();
                foreach (var entity in Entities)
                {
                    AssignEntityMode(entity);
                }

                _firstEntityHandleReference = flatList.First().MakeHandleReference(DwgHandleReferenceCode.HardPointer);
                _lastEntityHandleReference = flatList.Last().MakeHandleReference(DwgHandleReferenceCode.HardPointer);
            }

            // assign subentity references
            AssignEntityMode(Block);
            AssignEntityMode(EndBlock);
            Block.AssignSubentityReference(Handle);
            EndBlock.AssignSubentityReference(Handle);
            foreach (var entity in Entities)
            {
                entity.AssignSubentityReference(Handle);
            }
        }

        private void AssignEntityMode(DwgEntity entity)
        {
            switch (Name.ToUpperInvariant())
            {
                case ModelSpaceBlockName:
                    entity._entityMode = 0b10;
                    break;
                case PaperSpaceBlockName:
                    entity._entityMode = 0b01;
                    break;
                default:
                    entity._entityMode = 0b00;
                    break;
            }
        }

        internal override void OnAfterObjectRead(BitReader reader, DwgObjectCache objectCache, DwgVersionId version)
        {
            // according to the spec, BlockControlHandleReference.Code should be HardPointer (4), but AutoCAD sometimes produces HandleMinus1 (8)

            if (BlockEntityHandleReference.Code != DwgHandleReferenceCode.SoftPointer)
            {
                throw new DwgReadException("Incorrect block entity handle code.");
            }

            if (!IsXRef && !IsOverlaidXref)
            {
                if (_firstEntityHandleReference.Code != DwgHandleReferenceCode.HardPointer)
                {
                    throw new DwgReadException("Incorrect first entity handle code.");
                }

                if (_lastEntityHandleReference.Code != DwgHandleReferenceCode.HardPointer)
                {
                    throw new DwgReadException("Incorrect last entity handle code.");
                }
            }

            if (EndBlockEntityHandleReference.Code != DwgHandleReferenceCode.SoftPointer)
            {
                throw new DwgReadException("Incorrect end block entity handle code.");
            }

            Block = objectCache.GetObject<DwgBlock>(reader, ResolveHandleReference(BlockEntityHandleReference));
            EndBlock = objectCache.GetObject<DwgEndBlock>(reader, ResolveHandleReference(EndBlockEntityHandleReference));
            LoadEntities(reader, objectCache);
            if (version >= DwgVersionId.R2000)
            {
                // the layout refers back to this block header, so it's resolved once everything has been read
                var layoutHandle = ResolveHandleReference(LayoutHandleReference);
                if (!layoutHandle.IsNull)
                {
                    objectCache.GetObjectLazy(layoutHandle, layout => Layout = layout as DwgLayout, allowNull: true);
                }
            }
        }

        private void LoadEntities(BitReader reader, DwgObjectCache objectCache)
        {
            var isModelSpaceBlock = IsModelSpaceBlock;
            var isPaperSpaceBlock = IsPaperSpaceBlock;

            Entities.Clear();
            var currentEntityHandle = ResolveHandleReference(_firstEntityHandleReference);
            while (!currentEntityHandle.IsNull)
            {
                var obj = objectCache.GetObject(reader, currentEntityHandle, allowNull: true);
                if (obj is DwgEntity entity)
                {
                    Entities.Add(entity);
                    currentEntityHandle = currentEntityHandle.ResolveHandleReference(entity.NextEntityHandle);
                    if (isModelSpaceBlock && entity._entityMode != 0b10)
                    {
                        throw new DwgReadException("Expected entity mode 2 for children of model space block.");
                    }
                    if (isPaperSpaceBlock && entity._entityMode != 0b01)
                    {
                        throw new DwgReadException("Expected entity mode 1 for children of paper space block.");
                    }
                    if (!isModelSpaceBlock && !isPaperSpaceBlock && entity._entityMode != 0b00)
                    {
                        throw new DwgReadException("Expected entity mode 0 for children of regular blocks.");
                    }
                }
                else
                {
                    currentEntityHandle = default(DwgHandle);
                }
            }
        }

        public static DwgBlockHeader CreateBlockRecordWithName(string name, DwgLayer layer)
        {
            var blockHeader = new DwgBlockHeader(name);
            blockHeader.SetLayer(layer);
            return blockHeader;
        }
    }
}
