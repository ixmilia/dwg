using System.Collections.Generic;

namespace IxMilia.Dwg.Objects
{
    public partial class DwgViewPortEntity
    {
        public DwgViewPortEntityHeader ViewPortEntityHeader { get; set; } = new DwgViewPortEntityHeader();

        /// <summary>
        /// The layers frozen in this viewport (R2000+).
        /// </summary>
        public List<DwgLayer> FrozenLayers { get; } = new List<DwgLayer>();

        internal DwgHandleReference _viewPortEntityHeaderHandleReference;
        internal List<DwgHandleReference> _frozenLayerHandleReferences = new List<DwgHandleReference>();
        internal DwgHandleReference ClipBoundaryHandleReference { get; set; } = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0);
        internal DwgHandleReference NamedUCSHandleReference { get; set; } = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0);
        internal DwgHandleReference BaseUCSHandleReference { get; set; } = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0);

        internal override IEnumerable<DwgObject> ChildItems
        {
            get
            {
                yield return ViewPortEntityHeader;
            }
        }

        internal override void ReadPostData(BitReader reader, DwgVersionId version)
        {
            if (version >= DwgVersionId.R2000)
            {
                _frozenLayerHandleReferences.Clear();
                for (int i = 0; i < _frozenLayerCount; i++)
                {
                    _frozenLayerHandleReferences.Add(reader.Read_H());
                }

                ClipBoundaryHandleReference = reader.Read_H();
            }

            _viewPortEntityHeaderHandleReference = reader.Read_H();
            if (_viewPortEntityHeaderHandleReference.Code != DwgHandleReferenceCode.SoftOwner)
            {
                throw new DwgReadException("Incorrect view port entity header handle code.");
            }

            if (version >= DwgVersionId.R2000)
            {
                NamedUCSHandleReference = reader.Read_H();
                BaseUCSHandleReference = reader.Read_H();
            }
        }

        internal override void OnAfterEntityRead(BitReader reader, DwgObjectCache objectCache, DwgVersionId version)
        {
            ViewPortEntityHeader = objectCache.GetObject<DwgViewPortEntityHeader>(reader, ResolveHandleReference(_viewPortEntityHeaderHandleReference));
            FrozenLayers.Clear();
            foreach (var layerHandleReference in _frozenLayerHandleReferences)
            {
                FrozenLayers.Add(objectCache.GetObject<DwgLayer>(reader, ResolveHandleReference(layerHandleReference)));
            }
        }

        internal override void OnBeforeEntityWrite(DwgVersionId version)
        {
            _viewPortEntityHeaderHandleReference = ViewPortEntityHeader.MakeHandleReference(DwgHandleReferenceCode.SoftOwner);
            _frozenLayerHandleReferences.Clear();
            foreach (var layer in FrozenLayers)
            {
                _frozenLayerHandleReferences.Add(layer.MakeHandleReference(DwgHandleReferenceCode.SoftOwner));
            }

            _frozenLayerCount = _frozenLayerHandleReferences.Count;
        }

        internal override void WritePostData(BitWriter writer, DwgVersionId version)
        {
            if (version >= DwgVersionId.R2000)
            {
                foreach (var layerHandleReference in _frozenLayerHandleReferences)
                {
                    writer.Write_H(layerHandleReference);
                }

                writer.Write_H(ClipBoundaryHandleReference);
            }

            writer.Write_H(_viewPortEntityHeaderHandleReference);
            if (version >= DwgVersionId.R2000)
            {
                writer.Write_H(NamedUCSHandleReference);
                writer.Write_H(BaseUCSHandleReference);
            }
        }
    }
}
