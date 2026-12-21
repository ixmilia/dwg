using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

        private static T RoundTripObject<T>(T obj) where T : DwgObject
        {
            obj.Handle = new DwgHandle(0x42);
            var bytes = WriteRaw(obj, DwgVersionId.R2000);
            return ParseRaw<T>(bytes, DwgVersionId.R2000);
        }

        [Fact]
        public void LayerRoundTrip()
        {
            var layer = new DwgLayer() { Name = "layer", IsFrozen = true, IsOff = true, IsLocked = true, IsPlotted = false, LineWeight = DwgLineWeight.W035, Color = DwgColor.FromIndex(3) };
            layer.PlotStyleHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x0F);
            var rt = RoundTripObject(layer);
            Assert.Equal("layer", rt.Name);
            Assert.True(rt.IsFrozen);
            Assert.True(rt.IsOff);
            Assert.False(rt.IsFrozenInNew);
            Assert.True(rt.IsLocked);
            Assert.False(rt.IsPlotted);
            Assert.Equal(DwgLineWeight.W035, rt.LineWeight);
            Assert.Equal(DwgColor.FromIndex(3), rt.Color);
            Assert.Equal(layer.PlotStyleHandleReference, rt.PlotStyleHandleReference);
        }

        [Fact]
        public void BlockHeaderRoundTrip()
        {
            var blockHeader = new DwgBlockHeader() { Name = "block", Description = "description", PreviewData = new byte[] { 1, 2, 3 }, IsUnloadedXRef = true };
            blockHeader._insertHandleReferences.Add(new DwgHandleReference(DwgHandleReferenceCode.HardPointer, 0x50));
            blockHeader._insertHandleReferences.Add(new DwgHandleReference(DwgHandleReferenceCode.HardPointer, 0x51));
            blockHeader.LayoutHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x52);
            var rt = RoundTripObject(blockHeader);
            Assert.Equal("block", rt.Name);
            Assert.Equal("description", rt.Description);
            Assert.Equal(new byte[] { 1, 2, 3 }, rt.PreviewData);
            Assert.True(rt.IsUnloadedXRef);
            Assert.Equal(blockHeader._insertHandleReferences, rt._insertHandleReferences);
            Assert.Equal(blockHeader.LayoutHandleReference, rt.LayoutHandleReference);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ViewRoundTrip(bool isUcsAssociated)
        {
            var view = new DwgView() { Name = "view", RenderMode = 2, IsInPaperSpace = true, IsUCSAssociated = isUcsAssociated, UCSOrigin = new DwgPoint(1.0, 2.0, 3.0), UCSOrthographicViewType = 3 };
            view.BaseUCSHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x60);
            var rt = RoundTripObject(view);
            Assert.Equal(2, rt.RenderMode);
            Assert.True(rt.IsInPaperSpace);
            Assert.Equal(isUcsAssociated, rt.IsUCSAssociated);
            Assert.Equal(isUcsAssociated ? view.UCSOrigin : DwgPoint.Origin, rt.UCSOrigin);
            Assert.Equal(isUcsAssociated ? (short)3 : (short)0, rt.UCSOrthographicViewType);
            Assert.Equal(isUcsAssociated ? view.BaseUCSHandleReference : new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0), rt.BaseUCSHandleReference);
        }

        [Fact]
        public void UCSRoundTrip()
        {
            var ucs = new DwgUCS() { Name = "ucs", Elevation = 2.0, OrthographicViewType = 1, OrthographicType = 2 };
            ucs.NamedUCSHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x61);
            var rt = RoundTripObject(ucs);
            Assert.Equal(2.0, rt.Elevation);
            Assert.Equal(1, rt.OrthographicViewType);
            Assert.Equal(2, rt.OrthographicType);
            Assert.Equal(ucs.NamedUCSHandleReference, rt.NamedUCSHandleReference);
        }

        [Fact]
        public void ViewPortRoundTrip()
        {
            var viewPort = new DwgViewPort() { Name = "*ACTIVE", RenderMode = 1, IsUCSAtOrigin = false, IsUCSPerViewPort = false, UCSXAxis = new DwgVector(0.0, 1.0, 0.0), UCSElevation = 4.0 };
            viewPort.BaseUCSHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x62);
            var rt = RoundTripObject(viewPort);
            Assert.Equal(1, rt.RenderMode);
            Assert.False(rt.IsUCSAtOrigin);
            Assert.False(rt.IsUCSPerViewPort);
            Assert.Equal(viewPort.UCSXAxis, rt.UCSXAxis);
            Assert.Equal(4.0, rt.UCSElevation);
            Assert.Equal(viewPort.BaseUCSHandleReference, rt.BaseUCSHandleReference);
        }

        [Fact]
        public void DimStyleRoundTrip()
        {
            var dimStyle = new DwgDimStyle()
            {
                Name = "style",
                DimensioningSuffix = "mm",
                TextAboveDimensionLine = true,
                DimensionUnitZeroSuppression = DwgUnitZeroSuppression.IncludeZeroFeetAndZeroInches,
                AngularDimensionZeroSuppression = 3,
                DimensionAlternateRounding = 0.5,
                AlternateDimensioningDecimalPlaces = 300,
                AngularDimensionDecimalPlaces = 2,
                DimensionDecimalSeparator = ',',
                DimensionLinearUnitFormat = 4,
                DimensionTextJustification = DwgDimensionTextJustification.AboveLineCenteredOnSecondExtension,
                DimensionTextAndArrowPlacement = DwgDimensionFit.MoveEitherForBestFit,
                DimensionLineWeight = DwgLineWeight.W025,
                DimensionExtensionLineWeight = DwgLineWeight.ByLayer,
                DimensionTextColor = DwgColor.FromIndex(2),
            };
            dimStyle._arrowBlockHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x70);
            var rt = RoundTripObject(dimStyle);
            Assert.Equal("mm", rt.DimensioningSuffix);
            Assert.True(rt.TextAboveDimensionLine);
            Assert.Equal(DwgUnitZeroSuppression.IncludeZeroFeetAndZeroInches, rt.DimensionUnitZeroSuppression);
            Assert.Equal(3, rt.AngularDimensionZeroSuppression);
            Assert.Equal(0.5, rt.DimensionAlternateRounding);
            Assert.Equal(300, rt.AlternateDimensioningDecimalPlaces);
            Assert.Equal(2, rt.AngularDimensionDecimalPlaces);
            Assert.Equal(',', rt.DimensionDecimalSeparator);
            Assert.Equal(4, rt.DimensionLinearUnitFormat);
            Assert.Equal(DwgDimensionTextJustification.AboveLineCenteredOnSecondExtension, rt.DimensionTextJustification);
            Assert.Equal(DwgDimensionFit.MoveEitherForBestFit, rt.DimensionTextAndArrowPlacement);
            Assert.Equal(DwgLineWeight.W025, rt.DimensionLineWeight);
            Assert.Equal(DwgLineWeight.ByLayer, rt.DimensionExtensionLineWeight);
            Assert.Equal(DwgColor.FromIndex(2), rt.DimensionTextColor);
            Assert.Equal(dimStyle._arrowBlockHandleReference, rt._arrowBlockHandleReference);
        }

        [Fact]
        public void DimStyleR2000ValuesFollowTheSpecOrder()
        {
            var dimStyle = new DwgDimStyle() { Name = "style", DimensioningSuffix = "post", AlternateDimensioningSuffix = "apost", DimensioningScaleFactor = 2.0 };
            dimStyle.Handle = new DwgHandle(0x42);
            var reader = new BitReader(WriteRaw(dimStyle, DwgVersionId.R2000));
            reader.Read_MS();
            reader.Read_BS(); // type
            reader.Read_RL(); // object size
            reader.Read_H(); // handle
            Assert.Equal(0, reader.Read_BS()); // no xdata
            Assert.Equal(0, reader.Read_BL()); // reactors
            Assert.Equal("style", reader.Read_T());
            reader.Read_B(); // 64-flag
            reader.Read_BS(); // xref index
            reader.Read_B(); // xdep
            Assert.Equal("post", reader.Read_T());
            Assert.Equal("apost", reader.Read_T());
            Assert.Equal(2.0, reader.Read_BD());
        }

        [Fact]
        public void R14DimStyleIsUnchanged()
        {
            // the R14 layout ends with the colors and does not include any of the R2000 values
            var dimStyle = new DwgDimStyle() { Name = "style", AngularDimensionZeroSuppression = 3, DimensionLineWeight = DwgLineWeight.W025 };
            dimStyle.Handle = new DwgHandle(0x42);
            var r14 = ParseRaw<DwgDimStyle>(WriteRaw(dimStyle, DwgVersionId.R14), DwgVersionId.R14);
            Assert.Equal(0, r14.AngularDimensionZeroSuppression);
            Assert.Equal(DwgLineWeight.ByBlock, r14.DimensionLineWeight);
        }

        private static T RoundTripClassObject<T>(T obj, string className, DwgVersionId version = DwgVersionId.R2000) where T : DwgObject
        {
            obj.Handle = new DwgHandle(0x42);
            if (obj is DwgEntity entity)
            {
                entity.LayerHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x10);
            }

            byte[] bytes;
            using (var ms = new MemoryStream())
            {
                var writer = new BitWriter(ms);
                obj.PrepareCommonValues();
                obj.WriteCoreRaw(writer, version, new Dictionary<string, short>() { { className, 500 } }, new Dictionary<string, DwgHandle>());
                bytes = writer.AsBytes();
            }

            var classes = new DwgClassDefinition?[] { new DwgClassDefinition(500, 0, "", "", className, false, obj is DwgEntity) };
            return Assert.IsType<T>(DwgObject.ParseRaw(new BitReader(bytes), version, classes));
        }

        [Fact]
        public void DictionaryRoundTrip()
        {
            var dictionary = new DwgDictionary() { DuplicateRecordCloning = 3, IsHardOwner = true };
            var rt = RoundTripObject(dictionary);
            Assert.Equal(3, rt.DuplicateRecordCloning);
            Assert.True(rt.IsHardOwner);
        }

        [Fact]
        public void LwPolylineRoundTrip()
        {
            var poly = new DwgLwPolyline(new[]
            {
                new DwgLwPolylineVertex(1.0, 2.0, 0.0, 0.0, 0.0),
                new DwgLwPolylineVertex(1.0, 5.5, 0.0, 0.0, 0.5),
                new DwgLwPolylineVertex(-3.25, 5.5, 0.0, 0.0, 0.0),
            });
            poly.OnBeforeEntityWrite(DwgVersionId.R2000);
            var rt = RoundTripClassObject(poly, "LWPOLYLINE");
            rt.BindVertices();
            Assert.Equal(3, rt.Vertices.Count);
            Assert.Equal(new[] { 1.0, 1.0, -3.25 }, rt.Vertices.Select(v => v.X));
            Assert.Equal(new[] { 2.0, 5.5, 5.5 }, rt.Vertices.Select(v => v.Y));
            Assert.Equal(0.5, rt.Vertices[1].Bulge);
        }

        [Fact]
        public void Ole2FrameRoundTrip()
        {
            var frame = new DwgOle2Frame() { Flags = 2, Mode = 1, IsAspectRatioLocked = true };
            frame.Data.AddRange(new byte[] { 1, 2, 3 });
            frame._dataLength = frame.Data.Count;
            var rt = RoundTripClassObject(frame, "OLE2FRAME");
            Assert.Equal(2, rt.Flags);
            Assert.Equal(1, rt.Mode);
            Assert.Equal(new byte[] { 1, 2, 3 }, rt.Data);
            Assert.True(rt.IsAspectRatioLocked);
        }

        [Fact]
        public void ProxyRoundTrip()
        {
            var proxy = new DwgProxy() { ClassId = 501, ObjectDrawingFormat = 0x0015, IsOriginallyFromDxf = true, RawData = new byte[] { 0xAB, 0xCD } };
            proxy._parentHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftPointer, 0x0C);
            var rt = RoundTripClassObject(proxy, "PROXY");
            Assert.Equal(501, rt.ClassId);
            Assert.Equal(0x0015, rt.ObjectDrawingFormat);
            Assert.True(rt.IsOriginallyFromDxf);
            Assert.Equal(new byte[] { 0xAB, 0xCD }, rt.RawData);
        }

        [Theory]
        [InlineData(DwgVersionId.R14)]
        [InlineData(DwgVersionId.R2000)]
        public void ProxyTrailingBitsRoundTrip(DwgVersionId version)
        {
            var proxy = new DwgProxy() { RawData = new byte[] { 0xAB }, TrailingBits = 0b101, TrailingBitCount = 3 };
            proxy._parentHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftPointer, 0x0C);
            var rt = RoundTripClassObject(proxy, "PROXY", version);
            Assert.Equal(new byte[] { 0xAB }, rt.RawData);
            Assert.Equal(0b101, rt.TrailingBits);
            Assert.Equal(3, rt.TrailingBitCount);
        }
        [Fact]
        public void XRecordRoundTrip()
        {
            var xrecord = new DwgXRecord() { RawXRecordData = new byte[] { 1, 0, 2 }, DuplicateRecordCloning = 2 };
            var rt = RoundTripClassObject(xrecord, "XRECORD");
            Assert.Equal(new byte[] { 1, 0, 2 }, rt.RawXRecordData);
            Assert.Equal(2, rt.DuplicateRecordCloning);
        }

        private static DwgDrawing SaveAndLoadR2000(DwgDrawing drawing)
        {
            SnapshotTests.PrepareForSnapshot(drawing, DwgVersionId.R2000);
            drawing.FileHeader.MaintenenceVersion = 15;
            using (var ms = new MemoryStream())
            {
                drawing.Save(ms);
                return DwgDrawing.Load(ms.ToArray());
            }
        }

        [Fact]
        public void DefaultDrawingRoundTrip()
        {
            var rt = SaveAndLoadR2000(new DwgDrawing());
            Assert.Equal(DwgVersionId.R2000, rt.FileHeader.Version);
            Assert.Equal(15, rt.FileHeader.MaintenenceVersion);
            Assert.Equal("0", rt.CurrentLayer.Name);
            Assert.Equal("STANDARD", rt.DimensionStyle.Name);
        }

        [Fact]
        public void PopulatedDrawingRoundTrip()
        {
            var drawing = SnapshotTests.CreatePopulatedDrawing();
            var expectedTypes = drawing.ModelSpaceBlockRecord.Entities.Select(e => e.GetType()).ToList();
            var circle = drawing.ModelSpaceBlockRecord.Entities.OfType<DwgCircle>().Last();
            ((DwgGroup)drawing.GroupDictionary["some-group"]).Objects.Add(circle);
            var rt = SaveAndLoadR2000(drawing);
            Assert.Equal(expectedTypes, rt.ModelSpaceBlockRecord.Entities.Select(e => e.GetType()));
            Assert.Single(rt.PaperSpaceBlockRecord.Entities);

            // styles are written for R2000
            Assert.Equal("STANDARD", rt.ModelSpaceBlockRecord.Entities.OfType<DwgText>().Single().Style?.Name);
            Assert.Equal("STANDARD", rt.ModelSpaceBlockRecord.Entities.OfType<DwgMText>().Single().Style?.Name);
            Assert.Equal("STANDARD", rt.ModelSpaceBlockRecord.Entities.OfType<DwgInsert>().Single().Attributes.Single().Style?.Name);

            // group handles follow the parent, reactor, and xdictionary handles
            var group = (DwgGroup)rt.GroupDictionary["some-group"];
            Assert.Equal(new[] { new DwgPoint(1.0, 2.0, 3.0) }, group.Objects.Cast<DwgCircle>().Select(c => c.Center));

            var block = rt.BlockHeaders["some-block"];
            var inserts = rt.ModelSpaceBlockRecord.Entities.Where(e => e is DwgInsert || e is DwgMInsert).ToList();
            Assert.Equal(2, inserts.Count);
            Assert.Equal(inserts.Select(i => i.Handle.MakeHandleReference(DwgHandleReferenceCode.HardPointer)), block._insertHandleReferences);

            var line = rt.ModelSpaceBlockRecord.Entities.OfType<DwgLine>().Single(l => l.Layer.Name == "other-layer");
            Assert.Equal(new DwgPoint(1.0, 2.0, 3.0), line.P1);
            Assert.Equal(new DwgPoint(4.0, 5.0, 6.0), line.P2);
            Assert.Equal(2.0, line.LineTypeScale);
            Assert.Equal("dashed", line.LineType?.Name);

            var insert = rt.ModelSpaceBlockRecord.Entities.OfType<DwgInsert>().Single();
            Assert.Equal(new DwgPoint(5.0, 6.0, 0.0), insert.Location);
            Assert.Equal(new[] { 2.0, 3.0, 4.0 }, new[] { insert.XScale, insert.YScale, insert.ZScale });
            Assert.Equal("attribute value", insert.Attributes.Single().Value);
            Assert.Equal("some-group", rt.GroupDictionary.Keys.Single());
        }

        [Theory]
        [InlineData(DwgVersionId.R14, false)]
        [InlineData(DwgVersionId.R2000, true)]
        public void FreeSpaceUpdateTimeIsOnlyValidatedBeforeR2000(DwgVersionId version, bool expectSuccess)
        {
            var drawing = new DwgDrawing();
            SnapshotTests.PrepareForSnapshot(drawing, version);
            byte[] data;
            using (var ms = new MemoryStream())
            {
                drawing.Save(ms);
                data = ms.ToArray();
            }

            // the update time follows the unknown long and the handle count
            var freeSpaceOffset = DwgDrawing.Load(data).FileHeader.ObjectFreeSpaceLocator.Pointer;
            data[freeSpaceOffset + 8]++;
            if (expectSuccess)
            {
                DwgDrawing.Load(data);
            }
            else
            {
                Assert.Throws<DwgReadException>(() => DwgDrawing.Load(data));
            }
        }

        [Fact]
        public void LayoutRoundTrip()
        {
            var layout = new DwgLayout()
            {
                PageSetupName = "setup",
                PaperSize = "ANSI_A",
                PaperWidth = 279.4,
                PlotOrigin = new DwgPoint(1.0, 2.0, 0.0),
                PlotViewName = "view",
                CurrentStyleSheet = "acad.ctb",
                Name = "layout",
                TabOrder = 3,
                UCSOrigin = new DwgPoint(1.0, 2.0, 3.0),
                MaximumLimits = new DwgPoint(10.0, 20.0, 0.0),
                InsertionBasePoint = new DwgPoint(4.0, 5.0, 6.0),
                MaximumExtents = new DwgPoint(7.0, 8.0, 9.0),
            };
            layout._blockHeaderHandleReference = new DwgHandleReference(DwgHandleReferenceCode.HardPointer, 0x50);
            layout._lastActiveViewPortHandleReference = new DwgHandleReference(DwgHandleReferenceCode.HardPointer, 0x51);
            layout.NamedUCSHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x52);
            var rt = RoundTripClassObject(layout, "LAYOUT");
            Assert.Equal("setup", rt.PageSetupName);
            Assert.Equal("none_device", rt.PrinterOrConfigurationFile);
            Assert.Equal("ANSI_A", rt.PaperSize);
            Assert.Equal(279.4, rt.PaperWidth);
            Assert.Equal(new DwgPoint(1.0, 2.0, 0.0), rt.PlotOrigin);
            Assert.Equal("view", rt.PlotViewName);
            Assert.Equal("acad.ctb", rt.CurrentStyleSheet);
            Assert.Equal("layout", rt.Name);
            Assert.Equal(3, rt.TabOrder);
            Assert.Equal(new DwgPoint(1.0, 2.0, 3.0), rt.UCSOrigin);
            Assert.Equal(new DwgPoint(10.0, 20.0, 0.0), rt.MaximumLimits);
            Assert.Equal(new DwgPoint(4.0, 5.0, 6.0), rt.InsertionBasePoint);
            Assert.Equal(new DwgPoint(7.0, 8.0, 9.0), rt.MaximumExtents);
            Assert.Equal(layout._blockHeaderHandleReference, rt._blockHeaderHandleReference);
            Assert.Equal(layout._lastActiveViewPortHandleReference, rt._lastActiveViewPortHandleReference);
            Assert.Equal(layout.NamedUCSHandleReference, rt.NamedUCSHandleReference);
        }

        [Fact]
        public void DictionaryWithDefaultRoundTrip()
        {
            var dictionary = new DwgDictionaryWithDefault() { DuplicateRecordCloning = 2, IsHardOwner = true };
            dictionary._defaultEntryHandleReference = new DwgHandleReference(DwgHandleReferenceCode.SoftOwner, 0x60);
            var rt = RoundTripClassObject(dictionary, "ACDBDICTIONARYWDFLT");
            Assert.Equal(2, rt.DuplicateRecordCloning);
            Assert.True(rt.IsHardOwner);
            Assert.Equal(dictionary._defaultEntryHandleReference, rt._defaultEntryHandleReference);
        }

        [Fact]
        public void LayoutsAndPlotStylesAreCreatedForR2000()
        {
            var drawing = new DwgDrawing();
            var rt = SaveAndLoadR2000(drawing);

            var modelLayout = rt.ModelSpaceBlockRecord.Layout;
            Assert.NotNull(modelLayout);
            Assert.Equal(DwgLayout.ModelLayoutName, modelLayout.Name);
            Assert.Same(rt.ModelSpaceBlockRecord, modelLayout.BlockHeader);

            var paperLayout = rt.PaperSpaceBlockRecord.Layout;
            Assert.NotNull(paperLayout);
            Assert.Equal(DwgLayout.DefaultPaperLayoutName, paperLayout.Name);
            Assert.Equal(1, paperLayout.TabOrder);
            Assert.Same(rt.PaperSpaceBlockRecord, paperLayout.BlockHeader);

            var layouts = Assert.IsType<DwgDictionary>(rt.NamedObjectDictionary["ACAD_LAYOUT"]);
            Assert.Same(modelLayout, layouts[DwgLayout.ModelLayoutName]);
            Assert.Same(paperLayout, layouts[DwgLayout.DefaultPaperLayoutName]);

            var plotStyleNames = Assert.IsType<DwgDictionaryWithDefault>(rt.NamedObjectDictionary["ACAD_PLOTSTYLENAME"]);
            var normal = Assert.IsType<DwgPlaceHolder>(plotStyleNames["Normal"]);
            Assert.Same(normal, plotStyleNames.DefaultEntry);
            Assert.Same(normal, rt.CurrentLayer.PlotStyle);
            Assert.Equal(plotStyleNames.Handle, new DwgHandle(rt.Variables.PlotStyleNameDictionaryHandle.HandleOrOffset));
            Assert.Equal(layouts.Handle, new DwgHandle(rt.Variables.LayoutDictionaryHandle.HandleOrOffset));

            // saving again doesn't add more layouts or plot styles
            var rt2 = SaveAndLoadR2000(rt);
            Assert.Equal(new[] { DwgLayout.DefaultPaperLayoutName, DwgLayout.ModelLayoutName }, ((DwgDictionary)rt2.NamedObjectDictionary["ACAD_LAYOUT"]).Keys.OrderBy(k => k));
            Assert.Single((DwgDictionaryWithDefault)rt2.NamedObjectDictionary["ACAD_PLOTSTYLENAME"]);
        }

        [Fact]
        public void LayoutsAreNotCreatedForR14()
        {
            var drawing = new DwgDrawing();
            SnapshotTests.PrepareForSnapshot(drawing, DwgVersionId.R14);
            using (var ms = new MemoryStream())
            {
                drawing.Save(ms);
            }

            Assert.Null(drawing.ModelSpaceBlockRecord.Layout);
            Assert.Empty((DwgDictionary)drawing.NamedObjectDictionary["ACAD_LAYOUT"]);
            Assert.False(drawing.NamedObjectDictionary.ContainsKey("ACAD_PLOTSTYLENAME"));
        }

        [Fact]
        public void R14FileCanBeResavedAsR2000()
        {
            var drawing = DwgDrawing.Load(Path.Combine("Drawings", "R14.dwg"));
            var expectedTypes = drawing.ModelSpaceBlockRecord.Entities.Select(e => e.GetType()).ToList();
            var expectedLayers = drawing.Layers.Keys.OrderBy(k => k).ToList();
            var rt = SaveAndLoadR2000(drawing);
            Assert.Equal(expectedTypes, rt.ModelSpaceBlockRecord.Entities.Select(e => e.GetType()));
            Assert.Equal(expectedLayers, rt.Layers.Keys.OrderBy(k => k));
            Assert.NotNull(rt.ModelSpaceBlockRecord.Layout);
            Assert.NotNull(rt.PaperSpaceBlockRecord.Layout);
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

