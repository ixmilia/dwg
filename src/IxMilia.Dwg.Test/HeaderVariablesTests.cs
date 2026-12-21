using System.IO;
using Xunit;

namespace IxMilia.Dwg.Test
{
    public class HeaderVariablesTests
    {
        internal static DwgVersionId[] AllVersions = new DwgVersionId[] { DwgVersionId.R13, DwgVersionId.R14, DwgVersionId.R2000 };

        [Fact]
        public void NextAvailableHandle()
        {
            var drawing = new DwgDrawing();
            Assert.True(drawing.Variables.NextAvailableHandle.IsEmpty);
            using (var ms = new MemoryStream())
            {
                drawing.Save(ms);
            }

            Assert.False(drawing.Variables.NextAvailableHandle.IsEmpty);
        }

        [Fact]
        public void RoundTrip()
        {
            foreach (var version in AllVersions)
            {
                using (var ms = new MemoryStream())
                {
                    // write it
                    var writer = new BitWriter(ms);
                    var variables = new DwgHeaderVariables();
                    variables.Write(writer, version);

                    // read it
                    var reader = new BitReader(writer.AsBytes());
                    var variables2 = DwgHeaderVariables.Parse(reader, version);

                    // this also verifies the CRC
                }
            }
        }

        private static DwgHeaderVariables RoundTripVariables(DwgHeaderVariables variables, DwgVersionId version)
        {
            using (var ms = new MemoryStream())
            {
                var writer = new BitWriter(ms);
                variables.Write(writer, version);
                var reader = new BitReader(writer.AsBytes());
                return DwgHeaderVariables.Parse(reader, version);
            }
        }

        [Fact]
        public void RoundTripR2000SpecificValues()
        {
            var variables = new DwgHeaderVariables()
            {
                PaperSpaceViewportScale = 2.5,
                PaperSpaceUCSOrthographicView = 3,
                PaperSpaceUCSOriginLeft = new DwgPoint(1.0, 2.0, 3.0),
                UCSOrthographicView = 4,
                UCSOriginBack = new DwgPoint(4.0, 5.0, 6.0),
                DimensioningSuffix = "suffix",
                AlternateDimensioningSuffix = "alt-suffix",
                GenerateDimensionTolerances = true,
                TextAboveDimensionLine = true,
                DimensionUnitZeroSuppression = DwgUnitZeroSuppression.IncludeZeroFeetAndSuppressZeroInches,
                AngularDimensionZeroSuppression = 2,
                DimensionAlternateRounding = 0.25,
                UseAlternateDimensioning = true,
                AlternateDimensioningDecimalPlaces = 300,
                AngularDimensionDecimalPlaces = 3,
                DimensionUnitToleranceDecimalPlaces = 5,
                DimensionFractionFormat = 1,
                DimensionLinearUnitFormat = 4,
                DimensionDecimalSeparator = ',',
                DimensionTextMovement = 2,
                DimensionTextJustification = DwgDimensionTextJustification.AboveLineCenteredOnSecondExtension,
                DimensionToleranceVerticalJustification = DwgJustification.Bottom,
                DimensionCursorControlsTextPosition = true,
                DimensionTextAndArrowPlacement = DwgDimensionFit.MoveEitherForBestFit,
                DimensionLineWeight = DwgLineWeight.W050,
                DimensionExtensionLineWeight = DwgLineWeight.ByLayer,
                StackedTextAlignment = 2,
                StackedTextSize = 50,
                HyperlinkBase = "http://example.com",
                StyleSheet = "monochrome.ctb",
                CurrentEntityLineWeight = DwgLineWeight.W025,
                LineEndCaps = 2,
                LineJoinStyle = 1,
                DisplayLineWeights = true,
                AllowInPlaceReferenceEditing = false,
                UseExtendedNames = false,
                UseColorDependentPlotStyles = false,
                StartOleWithApplication = true,
                DrawingUnits = DwgUnits.Millimeters,
                CurrentPlotStyleType = DwgPlotStyleType.ObjectId,
                CurrentPlotStyleHandle = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x42),
                FingerprintGuid = "{fingerprint}",
                VersionGuid = "{version}",
                DimensionLineColor = DwgColor.FromIndex(5),
                DimensioningScaleFactor = 3.0,
            };

            var rt = RoundTripVariables(variables, DwgVersionId.R2000);
            Assert.Equal(2.5, rt.PaperSpaceViewportScale);
            Assert.Equal(3, rt.PaperSpaceUCSOrthographicView);
            Assert.Equal(new DwgPoint(1.0, 2.0, 3.0), rt.PaperSpaceUCSOriginLeft);
            Assert.Equal(4, rt.UCSOrthographicView);
            Assert.Equal(new DwgPoint(4.0, 5.0, 6.0), rt.UCSOriginBack);
            Assert.Equal("suffix", rt.DimensioningSuffix);
            Assert.Equal("alt-suffix", rt.AlternateDimensioningSuffix);
            Assert.True(rt.GenerateDimensionTolerances);
            Assert.True(rt.TextAboveDimensionLine);
            Assert.Equal(DwgUnitZeroSuppression.IncludeZeroFeetAndSuppressZeroInches, rt.DimensionUnitZeroSuppression);
            Assert.Equal(2, rt.AngularDimensionZeroSuppression);
            Assert.Equal(0.25, rt.DimensionAlternateRounding);
            Assert.True(rt.UseAlternateDimensioning);
            Assert.Equal(300, rt.AlternateDimensioningDecimalPlaces); // BS in R2000, RC in R13/R14
            Assert.Equal(3, rt.AngularDimensionDecimalPlaces);
            Assert.Equal(5, rt.DimensionUnitToleranceDecimalPlaces);
            Assert.Equal(1, rt.DimensionFractionFormat);
            Assert.Equal(4, rt.DimensionLinearUnitFormat);
            Assert.Equal(',', rt.DimensionDecimalSeparator);
            Assert.Equal(2, rt.DimensionTextMovement);
            Assert.Equal(DwgDimensionTextJustification.AboveLineCenteredOnSecondExtension, rt.DimensionTextJustification);
            Assert.Equal(DwgJustification.Bottom, rt.DimensionToleranceVerticalJustification);
            Assert.True(rt.DimensionCursorControlsTextPosition);
            Assert.Equal(DwgDimensionFit.MoveEitherForBestFit, rt.DimensionTextAndArrowPlacement);
            Assert.Equal(DwgLineWeight.W050, rt.DimensionLineWeight);
            Assert.Equal(DwgLineWeight.ByLayer, rt.DimensionExtensionLineWeight);
            Assert.Equal(2, rt.StackedTextAlignment);
            Assert.Equal(50, rt.StackedTextSize);
            Assert.Equal("http://example.com", rt.HyperlinkBase);
            Assert.Equal("monochrome.ctb", rt.StyleSheet);
            Assert.Equal(DwgLineWeight.W025, rt.CurrentEntityLineWeight);
            Assert.Equal(2, rt.LineEndCaps);
            Assert.Equal(1, rt.LineJoinStyle);
            Assert.True(rt.DisplayLineWeights);
            Assert.False(rt.AllowInPlaceReferenceEditing);
            Assert.False(rt.UseExtendedNames);
            Assert.False(rt.UseColorDependentPlotStyles);
            Assert.True(rt.StartOleWithApplication);
            Assert.Equal(DwgUnits.Millimeters, rt.DrawingUnits);
            Assert.Equal(DwgPlotStyleType.ObjectId, rt.CurrentPlotStyleType);
            Assert.Equal(new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x42), rt.CurrentPlotStyleHandle);
            Assert.Equal("{fingerprint}", rt.FingerprintGuid);
            Assert.Equal("{version}", rt.VersionGuid);
            Assert.Equal(DwgColor.FromIndex(5), rt.DimensionLineColor);
            Assert.Equal(3.0, rt.DimensioningScaleFactor);
        }

        [Fact]
        public void R2000FlagDefaults()
        {
            var variables = new DwgHeaderVariables();
            Assert.Equal(DwgLineWeight.ByLayer, variables.CurrentEntityLineWeight);
            Assert.False(variables.DisplayLineWeights);
            Assert.True(variables.AllowInPlaceReferenceEditing);
            Assert.True(variables.UseExtendedNames);
            Assert.True(variables.UseColorDependentPlotStyles);
            Assert.False(variables.StartOleWithApplication);
            Assert.Matches("^\\{[0-9A-F-]{36}\\}$", variables.FingerprintGuid);
            Assert.NotEqual(variables.FingerprintGuid, variables.VersionGuid);
        }
    }
}
