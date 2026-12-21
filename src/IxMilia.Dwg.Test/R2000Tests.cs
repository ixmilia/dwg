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
    }
}
