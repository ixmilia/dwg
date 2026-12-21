using System;
using System.Collections.Generic;
using System.IO;
using IxMilia.Dwg.Objects;
using Xunit;

namespace IxMilia.Dwg.Test
{
    public class R2000Tests : TestBase
    {
        private static byte[] WriteRaw(DwgObject obj, DwgVersionId version)
        {
            using (var ms = new MemoryStream())
            {
                var writer = new BitWriter(ms);
                var classMap = new Dictionary<string, short>() { { "DICTIONARYVAR", 500 } };
                obj.PrepareCommonValues();
                obj.WriteCoreRaw(writer, version, classMap, new Dictionary<string, DwgHandle>());
                return writer.AsBytes();
            }
        }

        private static T ParseRaw<T>(byte[] data, DwgVersionId version) where T : DwgObject
        {
            var classes = new DwgClassDefinition?[] { new DwgClassDefinition(0, 0, "", "", "DICTIONARYVAR", false, false) };
            var obj = DwgObject.ParseRaw(new BitReader(data), version, classes);
            return Assert.IsType<T>(obj);
        }

        [Fact]
        public void ObjectSizeIsWrittenBeforeHandleInR2000()
        {
            var d = new DwgDictionaryVar() { Handle = new DwgHandle(0x01EA), Str = "3" };
            d._parentHandleReference = new DwgHandleReference(DwgHandleReferenceCode.HardPointer, 0x00);
            var bytes = WriteRaw(d, DwgVersionId.R2000);

            var reader = new BitReader(bytes);
            reader.Read_MS();
            var objectStart = reader.BitOffset;
            Assert.Equal(500, reader.Read_BS());
            var objectSize = reader.Read_RL();
            Assert.Equal(new DwgHandleReference(DwgHandleReferenceCode.Declaration, 0x01EA), reader.Read_H());
            Assert.Equal(0, reader.Read_BS()); // no xdata
            Assert.Equal(0, reader.Read_BL()); // reactor count
            Assert.Equal(0, reader.Read_RC()); // int val
            Assert.Equal("3", reader.Read_T());
            Assert.Equal(objectSize, reader.BitOffset - objectStart);

            var roundTripped = ParseRaw<DwgDictionaryVar>(bytes, DwgVersionId.R2000);
            Assert.Equal(d.Handle, roundTripped.Handle);
            Assert.Equal("3", roundTripped.Str);
        }

        [Fact]
        public void EntityCommonDataInR2000()
        {
            var ray = new DwgRay(new DwgPoint(1.0, 2.0, 3.0), new DwgVector(1.0, 0.0, 0.0))
            {
                Handle = new DwgHandle(0x42),
                Color = DwgColor.FromIndex(3),
                LineTypeScale = 2.0,
                LineWeight = DwgLineWeight.W050,
            };
            ray.LayerHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x10);
            ray.LineTypeHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x20);
            ray._lineTypeFlags = 3;
            ray._plotStyleFlags = 3;
            ray.PlotStyleHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x30);
            ray.PreviousEntityHandle = new DwgHandleReference(DwgHandleReferenceCode.HardPointer, 0x41);
            ray.NextEntityHandle = new DwgHandleReference(DwgHandleReferenceCode.HardPointer, 0x43);
            var bytes = WriteRaw(ray, DwgVersionId.R2000);

            var reader = new BitReader(bytes);
            reader.Read_MS();
            var objectStart = reader.BitOffset;
            Assert.Equal((short)DwgObjectType.Ray, reader.Read_BS());
            var objectSize = reader.Read_RL();
            Assert.Equal(new DwgHandleReference(DwgHandleReferenceCode.Declaration, 0x42), reader.Read_H());
            Assert.Equal(0, reader.Read_BS()); // no xdata
            Assert.False(reader.Read_B()); // no graphics
            Assert.Equal(2, reader.Read_BB()); // entity mode
            Assert.Equal(0, reader.Read_BL()); // reactor count
            Assert.False(reader.Read_B()); // nolinks
            Assert.Equal(3, reader.Read_BS()); // color
            Assert.Equal(2.0, reader.Read_BD()); // line type scale
            Assert.Equal(3, reader.Read_BB()); // line type flags
            Assert.Equal(3, reader.Read_BB()); // plot style flags
            Assert.Equal(0, reader.Read_BS()); // invisibility
            Assert.Equal(11, reader.Read_RC()); // line weight index of 0.50mm
            reader.Read_3BD(); // point
            reader.Read_3BD(); // vector
            Assert.Equal(objectSize, reader.BitOffset - objectStart);

            // handles: xdic, previous, next, layer, line type, plot style
            Assert.Equal(new DwgHandleReference(DwgHandleReferenceCode.SoftPointer, 0), reader.Read_H());
            Assert.Equal(new DwgHandleReference(DwgHandleReferenceCode.HardPointer, 0x41), reader.Read_H());
            Assert.Equal(new DwgHandleReference(DwgHandleReferenceCode.HardPointer, 0x43), reader.Read_H());
            Assert.Equal(new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x10), reader.Read_H());
            Assert.Equal(new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x20), reader.Read_H());
            Assert.Equal(new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x30), reader.Read_H());

            var roundTripped = ParseRaw<DwgRay>(bytes, DwgVersionId.R2000);
            Assert.Equal(DwgLineWeight.W050, roundTripped.LineWeight);
            Assert.Equal(DwgColor.FromIndex(3), roundTripped.Color);
            Assert.Equal(2.0, roundTripped.LineTypeScale);
            Assert.Equal(3, roundTripped._lineTypeFlags);
            Assert.Equal(3, roundTripped._plotStyleFlags);
            Assert.Equal(ray.LayerHandleReference, roundTripped.LayerHandleReference);
            Assert.Equal(ray.LineTypeHandleReference, roundTripped.LineTypeHandleReference);
            Assert.Equal(ray.PlotStyleHandleReference, roundTripped.PlotStyleHandleReference);
            Assert.Equal(ray.Point, roundTripped.Point);
        }

        [Theory]
        [InlineData(null, 0)]
        [InlineData("BYLAYER", 0)]
        [InlineData("ByBlock", 1)]
        [InlineData("CONTINUOUS", 2)]
        [InlineData("DASHED", 3)]
        public void LineTypeFlagsAreComputedFromLineType(string? lineTypeName, int expectedFlags)
        {
            var drawing = new DwgDrawing();
            var line = new DwgLine(new DwgPoint(0.0, 0.0, 0.0), new DwgPoint(1.0, 1.0, 0.0)) { Layer = drawing.CurrentLayer };
            if (lineTypeName is not null)
            {
                line.LineType = new DwgLineType(lineTypeName);
            }

            line.OnBeforeObjectWrite(DwgVersionId.R2000);
            Assert.Equal(expectedFlags, line._lineTypeFlags);
        }

        [Theory]
        [InlineData(DwgLineWeight.ByLayer, 29)]
        [InlineData(DwgLineWeight.ByBlock, 30)]
        [InlineData(DwgLineWeight.Default, 31)]
        [InlineData(DwgLineWeight.W000, 0)]
        [InlineData(DwgLineWeight.W211, 23)]
        public void LineWeightConversion(DwgLineWeight lineWeight, byte rawValue)
        {
            Assert.Equal(rawValue, Converters.LineWeight(lineWeight));
            Assert.Equal(lineWeight, Converters.LineWeight(rawValue));
        }

        private static T RoundTripEntity<T>(T entity) where T : DwgEntity
        {
            entity.Handle = new DwgHandle(0x42);
            entity.LayerHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x10);
            var bytes = WriteRaw(entity, DwgVersionId.R2000);
            return ParseRaw<T>(bytes, DwgVersionId.R2000);
        }

        private static BitReader ReaderAtEntityData(DwgEntity entity)
        {
            entity.Handle = new DwgHandle(0x42);
            entity.LayerHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x10);
            var reader = new BitReader(WriteRaw(entity, DwgVersionId.R2000));
            reader.Read_MS();
            reader.Read_BS(); // type
            reader.Read_RL(); // object size
            reader.Read_H(); // handle
            Assert.Equal(0, reader.Read_BS()); // no xdata
            Assert.False(reader.Read_B()); // no graphics
            reader.Read_BB(); // entity mode
            Assert.Equal(0, reader.Read_BL()); // reactors
            reader.Read_B(); // nolinks
            reader.Read_BS(); // color
            reader.Read_BD(); // line type scale
            reader.Read_BB(); // line type flags
            reader.Read_BB(); // plot style flags
            reader.Read_BS(); // invisibility
            reader.Read_RC(); // line weight
            return reader;
        }

        [Fact]
        public void TextWithDefaultValuesUsesDataFlags()
        {
            var text = new DwgText("abc") { InsertionPoint = new DwgPoint(1.0, 2.0, 0.0), AlignmentPoint = new DwgPoint(1.0, 2.0, 0.0), Thickness = 0.0, Height = 3.0 };
            var reader = ReaderAtEntityData(text);
            Assert.Equal(0xFF, reader.Read_RC()); // data flags: everything is the default
            Assert.Equal(Tuple.Create(1.0, 2.0), reader.Read_2RD());
            Assert.Equal(Tuple.Create(0.0, 0.0, 1.0), reader.Read_BE());
            Assert.Equal(0.0, reader.Read_BT());
            Assert.Equal(3.0, reader.Read_RD()); // height
            Assert.Equal("abc", reader.Read_T());
        }

        [Fact]
        public void TextRoundTrip()
        {
            var text = new DwgText("abc")
            {
                Elevation = 1.5,
                InsertionPoint = new DwgPoint(1.0, 2.0, 0.0),
                AlignmentPoint = new DwgPoint(3.0, 2.0, 0.0),
                Extrusion = new DwgVector(0.0, 1.0, 0.0),
                Thickness = 0.25,
                ObliqueAngle = 0.1,
                RotationAngle = 0.2,
                Height = 3.0,
                WidthFactor = 0.5,
                IsTextBackward = true,
                HorizontalAlignment = DwgHorizontalTextJustification.Center,
                VerticalAlignment = DwgVerticalTextJustification.Top,
            };
            var rt = RoundTripEntity(text);
            Assert.Equal(1.5, rt.Elevation);
            Assert.Equal(text.InsertionPoint, rt.InsertionPoint);
            Assert.Equal(text.AlignmentPoint, rt.AlignmentPoint);
            Assert.Equal(text.Extrusion, rt.Extrusion);
            Assert.Equal(0.25, rt.Thickness);
            Assert.Equal(0.1, rt.ObliqueAngle);
            Assert.Equal(0.2, rt.RotationAngle);
            Assert.Equal(3.0, rt.Height);
            Assert.Equal(0.5, rt.WidthFactor);
            Assert.Equal("abc", rt.Value);
            Assert.True(rt.IsTextBackward);
            Assert.Equal(DwgHorizontalTextJustification.Center, rt.HorizontalAlignment);
            Assert.Equal(DwgVerticalTextJustification.Top, rt.VerticalAlignment);
        }

        [Fact]
        public void TextAlignmentPointIsWrittenForNonDefaultAlignment()
        {
            var text = new DwgText("abc") { InsertionPoint = new DwgPoint(1.0, 2.0, 0.0), AlignmentPoint = new DwgPoint(1.0, 2.0, 0.0), HorizontalAlignment = DwgHorizontalTextJustification.Right };
            var reader = ReaderAtEntityData(text);
            Assert.Equal(0, reader.Read_RC() & 0x02);
            var rt = RoundTripEntity(text);
            Assert.Equal(text.AlignmentPoint, rt.AlignmentPoint);
        }

        [Fact]
        public void AttributeDefinitionRoundTrip()
        {
            var attdef = new DwgAttributeDefinition("default", "tag", "prompt") { InsertionPoint = new DwgPoint(1.0, 2.0, 0.0), Generation = 4, Flags = 2 };
            var rt = RoundTripEntity(attdef);
            Assert.Equal("default", rt.DefaultValue);
            Assert.Equal("tag", rt.Tag);
            Assert.Equal("prompt", rt.Prompt);
            Assert.Equal(attdef.InsertionPoint, rt.InsertionPoint);
            Assert.Equal(DwgPoint.Origin, rt.AlignmentPoint);
            Assert.Equal(4, rt.Generation);
            Assert.Equal(2, rt.Flags);
        }

        [Fact]
        public void AttributeRoundTrip()
        {
            var attrib = new DwgAttribute("value") { Tag = "tag", RotationAngle = 1.0, Flags = 1 };
            var rt = RoundTripEntity(attrib);
            Assert.Equal("value", rt.Value);
            Assert.Equal("tag", rt.Tag);
            Assert.Equal(1.0, rt.RotationAngle);
            Assert.Equal(1, rt.Flags);
        }

        [Theory]
        [InlineData(0.0, 0.0)]
        [InlineData(3.0, 0.0)]
        [InlineData(0.0, 4.0)]
        public void LineRoundTrip(double z1, double z2)
        {
            var line = new DwgLine(new DwgPoint(1.0, 2.0, z1), new DwgPoint(1.0, 5.0, z2)) { Thickness = 2.0, Extrusion = new DwgVector(1.0, 0.0, 0.0) };
            var rt = RoundTripEntity(line);
            Assert.Equal(line.P1, rt.P1);
            Assert.Equal(line.P2, rt.P2);
            Assert.Equal(2.0, rt.Thickness);
            Assert.Equal(line.Extrusion, rt.Extrusion);
        }

        [Fact]
        public void LineWithZeroZValuesOmitsZ()
        {
            var line = new DwgLine(new DwgPoint(1.0, 2.0, 0.0), new DwgPoint(1.0, 5.0, 0.0));
            var reader = ReaderAtEntityData(line);
            Assert.True(reader.Read_B()); // z is zero
            Assert.Equal(1.0, reader.Read_RD());
            Assert.Equal(1.0, reader.Read_DD(1.0));
            Assert.Equal(2.0, reader.Read_RD());
            Assert.Equal(5.0, reader.Read_DD(2.0));
            Assert.Equal(0.0, reader.Read_BT());
            Assert.Equal(Tuple.Create(0.0, 0.0, 1.0), reader.Read_BE());
        }

        [Theory]
        [InlineData(0, 0.0)]
        [InlineData(5, 1.0)]
        public void Face3DRoundTrip(int invisibilityFlags, double z)
        {
            var face = new DwgFace3D(new DwgPoint(0.0, 0.0, z), new DwgPoint(1.0, 0.0, z), new DwgPoint(1.0, 1.0, 2.0), new DwgPoint(1.0, 1.0, 2.0)) { InvisibilityFlags = invisibilityFlags };
            var rt = RoundTripEntity(face);
            Assert.Equal(face.FirstCorner, rt.FirstCorner);
            Assert.Equal(face.SecondCorner, rt.SecondCorner);
            Assert.Equal(face.ThirdCorner, rt.ThirdCorner);
            Assert.Equal(face.FourthCorner, rt.FourthCorner);
            Assert.Equal(invisibilityFlags, rt.InvisibilityFlags);
        }

        [Fact]
        public void CircleRoundTrip()
        {
            var circle = new DwgCircle(new DwgPoint(1.0, 2.0, 3.0), 4.0) { Thickness = 0.0, Extrusion = new DwgVector(0.0, 0.0, -1.0) };
            var reader = ReaderAtEntityData(circle);
            reader.Read_3BD();
            reader.Read_BD();
            Assert.True(reader.Read_B()); // default thickness
            Assert.False(reader.Read_B()); // non-default extrusion
            Assert.Equal(Tuple.Create(0.0, 0.0, -1.0), reader.Read_3BD());

            var rt = RoundTripEntity(circle);
            Assert.Equal(circle.Center, rt.Center);
            Assert.Equal(4.0, rt.Radius);
            Assert.Equal(0.0, rt.Thickness);
            Assert.Equal(circle.Extrusion, rt.Extrusion);
        }
        [Fact]
        public void DimensionRoundTrip()
        {
            var dimStyle = new DwgDimStyle() { Handle = new DwgHandle(0x20) };
            var block = new DwgBlock() { Handle = new DwgHandle(0x21) };
            var dim = new DwgDimensionLinear(dimStyle, block)
            {
                Text = "dim",
                InsertionRotation = 0.5,
                AttachmentPoint = DwgAttachmentPoint.TopRight,
                LineSpacingStyle = DwgLineSpacingStyle.Exact,
                LineSpacingFactor = 1.5,
                ActualMeasurement = 12.5,
                InsertionPoint = new DwgPoint(1.0, 2.0, 0.0),
                DimensionRotation = 0.25,
            };
            dim.OnBeforeEntityWrite(DwgVersionId.R2000);
            var rt = RoundTripEntity(dim);
            Assert.Equal("dim", rt.Text);
            Assert.Equal(0.5, rt.InsertionRotation);
            Assert.Equal(DwgAttachmentPoint.TopRight, rt.AttachmentPoint);
            Assert.Equal(DwgLineSpacingStyle.Exact, rt.LineSpacingStyle);
            Assert.Equal(1.5, rt.LineSpacingFactor);
            Assert.Equal(12.5, rt.ActualMeasurement);
            Assert.Equal(dim.InsertionPoint, rt.InsertionPoint);
            Assert.Equal(0.25, rt.DimensionRotation);
            Assert.Equal(dim._dimStyleHandleReference, rt._dimStyleHandleReference);
            Assert.Equal(dim._anonymousBlockHandleReference, rt._anonymousBlockHandleReference);
        }

        [Fact]
        public void MTextRoundTrip()
        {
            var mtext = new DwgMText() { Text = "abc", LineSpacingStyle = DwgLineSpacingStyle.Exact, LineSpacingFactor = 2.0 };
            var rt = RoundTripEntity(mtext);
            Assert.Equal("abc", rt.Text);
            Assert.Equal(DwgLineSpacingStyle.Exact, rt.LineSpacingStyle);
            Assert.Equal(2.0, rt.LineSpacingFactor);
        }

        [Fact]
        public void LeaderRoundTrip()
        {
            var leader = new DwgLeader() { ArrowheadType = 3, BoxHeight = 2.0, DimensionStyle = new DwgDimStyle() { Handle = new DwgHandle(0x20) } };
            leader.Points.Add(new DwgPoint(1.0, 2.0, 3.0));
            leader.Points.Add(new DwgPoint(4.0, 5.0, 6.0));
            leader._pointCount = leader.Points.Count;
            leader.OnBeforeEntityWrite(DwgVersionId.R2000);
            var rt = RoundTripEntity(leader);
            Assert.Equal(leader.Points, rt.Points);
            Assert.Equal(3, rt.ArrowheadType);
            Assert.Equal(2.0, rt.BoxHeight);
            Assert.Equal(0u, rt._associatedAnnotationHandleReference.HandleOrOffset);
            Assert.Equal(leader._dimStyleHandleReference, rt._dimStyleHandleReference);
        }

        [Fact]
        public void ToleranceRoundTrip()
        {
            var tolerance = new DwgTolerance() { Text = "tol", InsertionPoint = new DwgPoint(1.0, 2.0, 3.0) };
            var rt = RoundTripEntity(tolerance);
            Assert.Equal("tol", rt.Text);
            Assert.Equal(tolerance.InsertionPoint, rt.InsertionPoint);
        }

        [Fact]
        public void ViewPortEntityRoundTrip()
        {
            var layer = new DwgLayer() { Handle = new DwgHandle(0x30) };
            var viewPort = new DwgViewPortEntity()
            {
                Center = new DwgPoint(1.0, 2.0, 3.0),
                ViewTarget = new DwgPoint(4.0, 5.0, 6.0),
                ViewHeight = 7.0,
                GridSpacing = new DwgVector(0.5, 0.5, 0.0),
                StyleSheet = "style.ctb",
                UCSOrigin = new DwgPoint(1.0, 1.0, 1.0),
                UCSOrthographicViewType = 2,
                ViewPortEntityHeader = new DwgViewPortEntityHeader() { Handle = new DwgHandle(0x31) },
            };
            viewPort.FrozenLayers.Add(layer);
            viewPort.NamedUCSHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x32);
            viewPort.OnBeforeEntityWrite(DwgVersionId.R2000);
            var rt = RoundTripEntity(viewPort);
            Assert.Equal(viewPort.Center, rt.Center);
            Assert.Equal(viewPort.ViewTarget, rt.ViewTarget);
            Assert.Equal(7.0, rt.ViewHeight);
            Assert.Equal(viewPort.GridSpacing, rt.GridSpacing);
            Assert.Equal("style.ctb", rt.StyleSheet);
            Assert.Equal(viewPort.UCSOrigin, rt.UCSOrigin);
            Assert.Equal(2, rt.UCSOrthographicViewType);
            Assert.Equal(new[] { new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x30) }, rt._frozenLayerHandleReferences);
            Assert.Equal(viewPort._viewPortEntityHeaderHandleReference, rt._viewPortEntityHeaderHandleReference);
            Assert.Equal(viewPort.NamedUCSHandleReference, rt.NamedUCSHandleReference);
        }

        [Theory]
        [InlineData(1.0, 1.0, 1.0, 3)]
        [InlineData(2.0, 2.0, 2.0, 2)]
        [InlineData(1.0, 2.0, 3.0, 1)]
        [InlineData(2.0, 3.0, 4.0, 0)]
        public void InsertScaleRoundTrip(double x, double y, double z, int expectedFlags)
        {
            using (var ms = new MemoryStream())
            {
                var writer = new BitWriter(ms);
                DwgEntityHelpers.WriteR2000Scale(writer, x, y, z);
                var bytes = writer.AsBytes();
                Assert.Equal(expectedFlags, new BitReader(bytes).Read_BB());
                Assert.Equal(Tuple.Create(x, y, z), DwgEntityHelpers.ReadR2000Scale(new BitReader(bytes)));
            }
        }
    }
}

