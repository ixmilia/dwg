using System;
﻿using System.IO;

namespace IxMilia.Dwg
{
    public partial class DwgHeaderVariables
    {
        internal static byte[] StartSentinel = new byte[]
        {
            0xCF, 0x7B, 0x1F, 0x23, 0xFD, 0xDE, 0x38, 0xA9,
            0x5F, 0x7C, 0x68, 0xB8, 0x4E, 0x6D, 0x33, 0x5F
        };

        internal static byte[] EndSentinel = new byte[]
        {
            0x30, 0x84, 0xE0, 0xDC, 0x02, 0x21, 0xC7, 0x56,
            0xA0, 0x83, 0x97, 0x47, 0xB1, 0x92, 0xCC, 0xA0
        };

        internal const ushort InitialCrcValue = 0xC0C1;

        private static string NewGuidString() => Guid.NewGuid().ToString("B").ToUpperInvariant();

        /// <summary>
        /// The CELWEIGHT header variable.  Line weight of new objects.
        /// </summary>
        public DwgLineWeight CurrentEntityLineWeight
        {
            get => Converters.LineWeight(_r2000Flags & 0x1F);
            set => _r2000Flags = (_r2000Flags & ~0x1F) | Converters.LineWeight(value);
        }

        /// <summary>
        /// The ENDCAPS header variable.  Line end cap setting for new objects.
        /// </summary>
        public short LineEndCaps
        {
            get => (short)((_r2000Flags & 0x60) >> 5);
            set => _r2000Flags = (_r2000Flags & ~0x60) | ((value << 5) & 0x60);
        }

        /// <summary>
        /// The JOINSTYLE header variable.  Line join setting for new objects.
        /// </summary>
        public short LineJoinStyle
        {
            get => (short)((_r2000Flags & 0x180) >> 7);
            set => _r2000Flags = (_r2000Flags & ~0x180) | ((value << 7) & 0x180);
        }

        /// <summary>
        /// The LWDISPLAY header variable.  Controls the display of line weights.
        /// </summary>
        public bool DisplayLineWeights
        {
            get => (_r2000Flags & 0x200) == 0;
            set => _r2000Flags = value ? _r2000Flags & ~0x200 : _r2000Flags | 0x200;
        }

        /// <summary>
        /// The XEDIT header variable.  Controls whether the drawing can be edited in-place when referenced.
        /// </summary>
        public bool AllowInPlaceReferenceEditing
        {
            get => (_r2000Flags & 0x400) == 0;
            set => _r2000Flags = value ? _r2000Flags & ~0x400 : _r2000Flags | 0x400;
        }

        internal void Write(BitWriter writer, DwgVersionId version)
        {
            writer.AlignByte();
            using (var ms = new MemoryStream())
            {
                // write the variables to memory
                var variableWriter = new BitWriter(ms);
                WriteVariables(variableWriter, version);
                var variableBytes = variableWriter.AsBytes();

                // now write it all out
                writer.WriteBytes(StartSentinel);
                writer.StartCrcCalculation(initialValue: InitialCrcValue);
                writer.Write_RL(variableBytes.Length);
                writer.WriteBytes(variableBytes);
                writer.WriteCrc();
                writer.WriteBytes(EndSentinel);
            }
        }

        internal static DwgHeaderVariables Parse(BitReader reader, DwgVersionId version)
        {
            var header = new DwgHeaderVariables();
            reader.ValidateSentinel(StartSentinel);
            reader.StartCrcCheck();
            var size = reader.Read_RL();
            var startOffset = reader.Offset;
            header.ReadVariables(reader, version);
            reader.AlignToByte();
            var unreadByteCount = Math.Max(startOffset + size - reader.Offset, 0);
            var unreadBytes = reader.ReadBytes(unreadByteCount);
            reader.ValidateCrc(initialValue: InitialCrcValue);
            reader.ValidateSentinel(EndSentinel);
            return header;
        }
    }

    public enum DwgAngleDirection
    {
        CounterClockwise = 0,
        Clockwise = 1
    }

    public enum DwgAngleFormat
    {
        DecimalDegrees = 0,
        DegreesMinutesSeconds = 1,
        Gradians = 2,
        Radians = 3,
        SurveyorsUnits = 4
    }

    public enum DwgAttributeVisibility
    {
        None = 0,
        Normal = 1,
        All = 2
    }

    public enum DwgCoordinateDisplay
    {
        Static = 0,
        ContinuousUpdate = 1,
        DistanceAngleFormat = 2
    }

    public enum DwgDimensionFit
    {
        TextAndArrowsOutsideLines = 0,
        MoveArrowsFirst = 1,
        MoveTextFirst = 2,
        MoveEitherForBestFit = 3
    }

    public enum DwgDimensionTextJustification
    {
        AboveLineCenter = 0,
        AboveLineNextToFirstExtension = 1,
        AboveLineNextToSecondExtension = 2,
        AboveLineCenteredOnFirstExtension = 3,
        AboveLineCenteredOnSecondExtension = 4
    }

    public enum DwgDragMode
    {
        Off = 0,
        On = 1,
        Auto = 2
    }

    public enum DwgJustification
    {
        Top = 0,
        Middle = 1,
        Bottom = 2
    }

    public enum DwgPickStyle
    {
        None = 0,
        Group = 1,
        AssociativeHatch = 2,
        GroupAndAssociativeHatch = 3
    }

    public enum DwgPolylineCurvedAndSmoothSurfaceType
    {
        None = 0,
        QuadraticBSpline = 5,
        CubicBSpline = 6,
        Bezier = 8
    }

    public enum DwgPolySketchMode
    {
        SketchLines = 0,
        SketchPolylines = 1
    }

    public enum DwgShadeEdgeMode
    {
        FacesShadedEdgeNotHighlighted = 0,
        FacesShadedEdgesHighlightedInBlack = 1,
        FacesNotFilledEdgesInEntityColor = 2,
        FacesInEntityColorEdgesInBlack = 3
    }

    public enum DwgUnitFormat
    {
        Scientific = 1,
        Decimal = 2,
        Engineering = 3,
        ArchitecturalStacked = 4,
        FractionalStacked = 5,
        Architectural = 6,
        Fractional = 7,
    }

    public enum DwgUnitZeroSuppression
    {
        SuppressZeroFeetAndZeroInches = 0,
        IncludeZeroFeetAndZeroInches = 1,
        IncludeZeroFeetAndSuppressZeroInches = 2,
        IncludeZeroInchesAndSuppressZeroFeet = 3
    }

    public enum DwgPlotStyleType
    {
        ByLayer = 0,
        ByBlock = 1,
        DictionaryDefault = 2,
        ObjectId = 3
    }

    public enum DwgUnits
    {
        Unitless = 0,
        Inches = 1,
        Feet = 2,
        Miles = 3,
        Millimeters = 4,
        Centimeters = 5,
        Meters = 6,
        Kilometers = 7,
        Microinches = 8,
        Mils = 9,
        Yards = 10,
        Angstroms = 11,
        Nanometers = 12,
        Microns = 13,
        Decimeters = 14,
        Decameters = 15,
        Hectometers = 16,
        Gigameters = 17,
        AstronomicalUnits = 18,
        LightYears = 19,
        Parsecs = 20
    }
}
