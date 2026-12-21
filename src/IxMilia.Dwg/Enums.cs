namespace IxMilia.Dwg
{
    public enum DwgAnnotationType
    {
        MText = 0,
        Tolerance = 1,
        Insert = 2,
        None = 3,
    }

    public enum DwgAttachmentPoint
    {
        TopLeft = 1,
        TopCenter = 2,
        TopRight = 3,
        MiddleLeft = 4,
        MiddleCenter = 5,
        MiddleRight = 6,
        BottomLeft = 7,
        BottomCenter = 8,
        BottomRight = 9
    }

    public enum DwgClipBoundaryType
    {
        Rectangle = 1,
        Polygon = 2,
    }

    public enum DwgCurveType
    {
        None = 0,
        QuadraticBSpline = 5,
        CubicBSpline = 6,
        Bezier = 8
    }

    public enum DwgDrawingDirection
    {
        LeftToRight = 1,
        TopToBottom = 3,
        ByStyle = 5
    }

    public enum DwgLineSpacingStyle
    {
        AtLeast = 1,
        Exact = 2
    }

    public enum DwgHatchPatternType
    {
        UserDefined = 0,
        Predefined = 1,
        Custom = 2
    }

    public enum DwgHatchStyle
    {
        OddParity = 0,
        OutermostAreaOnly = 1,
        EntireArea = 2
    }

    public enum DwgHorizontalTextJustification
    {
        Left = 0,
        Center = 1,
        Right = 2,
        Aligned = 3,
        Middle = 4,
        Fit = 5
    }

    public enum DwgImageResolutionUnits
    {
        None = 0,
        Millimieters = 1,
        Centimeters = 2,
        Meters = 3,
        Kilometers = 4,
        Inches = 5,
        Feet = 6,
        Yards = 7,
        Miles = 8,
    }

    /// <summary>
    /// Line weights in hundredths of a millimeter.
    /// </summary>
    public enum DwgLineWeight : short
    {
        Default = -3,
        ByBlock = -2,
        ByLayer = -1,
        W000 = 0,
        W005 = 5,
        W009 = 9,
        W013 = 13,
        W015 = 15,
        W018 = 18,
        W020 = 20,
        W025 = 25,
        W030 = 30,
        W035 = 35,
        W040 = 40,
        W050 = 50,
        W053 = 53,
        W060 = 60,
        W070 = 70,
        W080 = 80,
        W090 = 90,
        W100 = 100,
        W106 = 106,
        W120 = 120,
        W140 = 140,
        W158 = 158,
        W200 = 200,
        W211 = 211,
    }

    public enum DwgVerticalTextJustification
    {
        Baseline = 0,
        Bottom = 1,
        Middle = 2,
        Top = 3
    }

    public enum DwgSplineType
    {
        ControlAndKnotsOnly = 1,
        FitPointsOnly = 2,
    }
}
