using System.Collections.Generic;
using System.Linq;
using IxMilia.Dwg.Objects;
using Xunit;

namespace IxMilia.Dwg.Test
{
    public class ObjectTests : TestBase
    {
        [Theory]
        [MemberData(nameof(Entities))]
        public void RoundTripWellKnownEntities(DwgEntity entity)
        {
            var roundTripped = RoundTrip(entity);
            AssertEquivalent(entity, roundTripped);
        }

        [Fact]
        public void RoundTripGroup()
        {
            var g = new DwgGroup();
            g.Name = "the-name";
            g.IsSelectable = true;
            g.Objects.Add(new DwgGroup());
            var roundTrippedGroup = (DwgGroup)RoundTrip(g);
            Assert.Equal(g.Name, roundTrippedGroup.Name);
            Assert.Equal(g.IsSelectable, roundTrippedGroup.IsSelectable);
            Assert.Single(g.Objects);
            Assert.Equal(g.Objects.Count, roundTrippedGroup.Objects.Count);
        }

        [Theory]
        [InlineData(DwgVersionId.R13)]
        [InlineData(DwgVersionId.R14)]
        public void RoundTripEntityStylesAndGroupMembers(DwgVersionId version)
        {
            var drawing = new DwgDrawing();
            drawing.FileHeader.Version = version;
            var textStyle = new DwgStyle("text-style");
            drawing.Styles.Add(textStyle);
            var dimStyle = new DwgDimStyle("dim-style", textStyle);
            drawing.DimStyles.Add(dimStyle);
            var text = new DwgText("text") { Layer = drawing.CurrentLayer, Style = textStyle };
            var mtext = new DwgMText() { Layer = drawing.CurrentLayer, Text = "mtext" };
            var tolerance = new DwgTolerance() { Layer = drawing.CurrentLayer, DimensionStyle = dimStyle };
            drawing.ModelSpaceBlockRecord.Entities.Add(text);
            drawing.ModelSpaceBlockRecord.Entities.Add(mtext);
            drawing.ModelSpaceBlockRecord.Entities.Add(tolerance);
            var group = new DwgGroup() { Name = "the-group" };
            group.Objects.Add(text);
            group.Objects.Add(tolerance);
            drawing.GroupDictionary["the-group"] = group;

            var roundTripped = RoundTrip(drawing);
            var entities = roundTripped.ModelSpaceBlockRecord.Entities;
            var rtText = entities.OfType<DwgText>().Single();
            var rtTolerance = entities.OfType<DwgTolerance>().Single();
            Assert.Equal("text-style", rtText.Style?.Name);
            Assert.Equal("STANDARD", entities.OfType<DwgMText>().Single().Style?.Name);
            Assert.Equal("dim-style", rtTolerance.DimensionStyle?.Name);
            var rtGroup = (DwgGroup)roundTripped.GroupDictionary["the-group"];
            Assert.Equal(new DwgObject[] { rtText, rtTolerance }, rtGroup.Objects);
        }

        [Fact]
        public void RoundTripDictionaryEntryOwners()
        {
            var drawing = new DwgDrawing();
            var child = new DwgDictionary();
            child["xrecord"] = new DwgXRecord();
            drawing.NamedObjectDictionary["child"] = child;
            drawing.GroupDictionary["the-group"] = new DwgGroup() { Name = "the-group" };

            var roundTripped = RoundTrip(drawing);
            Assert.Same(roundTripped.GroupDictionary, roundTripped.NamedObjectDictionary["ACAD_GROUP"]);
            Assert.Same(roundTripped.MLineStyleDictionary, roundTripped.NamedObjectDictionary["ACAD_MLINESTYLE"]);
            var roundTrippedChild = (DwgDictionary)roundTripped.NamedObjectDictionary["child"];
            Assert.Same(roundTrippedChild, ((DwgXRecord)roundTrippedChild["xrecord"]).Parent);
            var roundTrippedGroup = (DwgGroup)roundTripped.GroupDictionary["the-group"];
            Assert.Equal(roundTripped.GroupDictionary.Handle, roundTrippedGroup.ResolveHandleReference(roundTrippedGroup._parentHandleReference));
            var mlineStyle = roundTripped.CurrentMultiLineStyle;
            Assert.Equal(roundTripped.MLineStyleDictionary.Handle, mlineStyle.ResolveHandleReference(mlineStyle._parentHandleReference));
        }

        [Theory]
        [InlineData(DwgVersionId.R13)]
        [InlineData(DwgVersionId.R14)]
        public void RoundTripViewPortSnapRotation(DwgVersionId version)
        {
            var drawing = new DwgDrawing();
            drawing.FileHeader.Version = version;
            drawing.ViewPorts.Add(new DwgViewPort() { Name = "the-viewport", SnapRotation = 0.25 });
            var roundTripped = RoundTrip(drawing);
            Assert.Equal(0.25, roundTripped.ViewPorts["the-viewport"].SnapRotation);
        }

        [Fact]
        public void RoundTripIdBuffer()
        {
            var id = new DwgIdBuffer();
            id.Objects.Add(new DwgIdBuffer());
            var roundTrippedIdBuffer = (DwgIdBuffer)RoundTrip(id);
            Assert.Equal(id._unknownRc, roundTrippedIdBuffer._unknownRc);
            Assert.Single(id.Objects);
            Assert.Equal(id.Objects.Count, roundTrippedIdBuffer.Objects.Count);
        }

        [Fact]
        public void RoundTripEntityWithLineType()
        {
            var drawing = new DwgDrawing();
            var line = new DwgLine()
            {
                Layer = drawing.CurrentLayer,
                LineType = drawing.CurrentEntityLineType,
            };
            drawing.ModelSpaceBlockRecord.Entities.Add(line);
            var roundTrippedDrawing = RoundTrip(drawing);
            var roundTrippedLine = (DwgLine)roundTrippedDrawing.ModelSpaceBlockRecord.Entities.Single();
            Assert.NotNull(roundTrippedLine.LineType);
            Assert.Equal(drawing.CurrentEntityLineType.Name, roundTrippedLine.LineType.Name);
        }

        [Fact]
        public void RoundTripEntityWithCustomLineType()
        {
            var drawing = new DwgDrawing();
            var lineType = new DwgLineType("custom-line-type");
            lineType.DashInfos.Add(new DwgLineType.DwgLineTypeDashInfo(0.5));
            lineType.DashInfos.Add(new DwgLineType.DwgLineTypeDashInfo(0.25));
            drawing.LineTypes.Add(lineType);

            var line = new DwgLine()
            {
                Layer = drawing.CurrentLayer,
                LineType = lineType,
            };
            drawing.ModelSpaceBlockRecord.Entities.Add(line);

            var roundTrippedDrawing = RoundTrip(drawing);
            var roundTrippedLine = (DwgLine)roundTrippedDrawing.ModelSpaceBlockRecord.Entities.Single();
            var roundTrippedLineType = roundTrippedLine.LineType;
            Assert.NotNull(roundTrippedLineType);
            Assert.Equal(2, roundTrippedLineType.DashInfos.Count);
            Assert.Equal(2, roundTrippedLineType._shapeFileHandleReferences.Count);
            Assert.Equal(0.5, roundTrippedLineType.DashInfos[0].DashLength);
            Assert.Equal(-0.25, roundTrippedLineType.DashInfos[1].DashLength);
            Assert.Equal(new string(' ', 47), roundTrippedLineType.Description);
        }

        public static IEnumerable<object[]> Entities()
        {
            foreach (var entity in GetTestEntities())
            {
                yield return new object[] { entity };
            }
        }
    }
}
