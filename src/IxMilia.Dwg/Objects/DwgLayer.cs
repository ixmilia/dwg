using System;
using System.Collections.Generic;

namespace IxMilia.Dwg.Objects
{
    public partial class DwgLayer : DwgObject
    {
        public DwgLineType LineType { get; set; }

        /// <summary>
        /// Whether the layer is plotted (R2000+).
        /// </summary>
        public bool IsPlotted { get; set; } = true;

        /// <summary>
        /// The layer line weight (R2000+).
        /// </summary>
        public DwgLineWeight LineWeight { get; set; } = DwgLineWeight.Default;

        /// <summary>
        /// The layer plot style, usually a <see cref="DwgPlaceHolder"/> from the plot style name dictionary (R2000+).
        /// </summary>
        public DwgObject? PlotStyle { get; set; }

        private void ReadR2000Values(BitReader reader, DwgVersionId version)
        {
            var values = reader.Read_BS();
            IsFrozen = (values & 0x01) != 0;
            IsOff = (values & 0x02) != 0;
            IsFrozenInNew = (values & 0x04) != 0;
            IsLocked = (values & 0x08) != 0;
            IsPlotted = (values & 0x10) != 0;
            LineWeight = Converters.LineWeight((values & 0x03E0) >> 5);
        }

        private void WriteR2000Values(BitWriter writer, DwgVersionId version)
        {
            var values = 0;
            if (IsFrozen) values |= 0x01;
            if (IsOff) values |= 0x02;
            if (IsFrozenInNew) values |= 0x04;
            if (IsLocked) values |= 0x08;
            if (IsPlotted) values |= 0x10;
            values |= Converters.LineWeight(LineWeight) << 5;
            writer.Write_BS((short)values);
        }

        internal override IEnumerable<DwgObject> ChildItems
        {
            get
            {
                yield return LineType;
            }
        }

        internal override DwgHandleReferenceCode ExpectedNullHandleCode => DwgHandleReferenceCode.SoftOwner;

        // only exists for object creation during parsing
        internal DwgLayer()
            : this("0", new DwgLineType())
        {
        }

        public DwgLayer(string name, DwgLineType lineType)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException(nameof(name), "Name cannot be empty.");
            }

            SetDefaults();

            Name = name;
            LineType = lineType;
        }

        internal override void OnBeforeObjectWrite(DwgVersionId version)
        {
            base.OnBeforeObjectWrite(version);
            _lineTypeHandleReference = LineType.MakeHandleReference(DwgHandleReferenceCode.SoftOwner);
            PlotStyleHandleReference = (PlotStyle?.Handle ?? default(DwgHandle)).MakeHandleReference(DwgHandleReferenceCode.SoftOwner);
        }

        internal override void OnAfterObjectRead(BitReader reader, DwgObjectCache objectCache, DwgVersionId version)
        {
            // according to the spec, LayerControlHandleReference.Code should be HardPointer (4), but AutoCAD sometimes produces HandleMinus1 (8)

            if (_lineTypeHandleReference.Code != DwgHandleReferenceCode.SoftOwner)
            {
                throw new DwgReadException("Incorrect layer line type handle code.");
            }

            LineType = objectCache.GetObject<DwgLineType>(reader, ResolveHandleReference(_lineTypeHandleReference));
            if (version >= DwgVersionId.R2000)
            {
                PlotStyle = objectCache.GetObjectOrDefault<DwgObject>(reader, ResolveHandleReference(PlotStyleHandleReference));
            }
        }
    }
}
