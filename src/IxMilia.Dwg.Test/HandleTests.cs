using System;
using System.Collections.Generic;
using System.IO;
using IxMilia.Dwg.Objects;
using Xunit;

namespace IxMilia.Dwg.Test
{
    public class HandleTests : TestBase
    {
        [Fact]
        public void SavePreservesCustomHandleAndAllocatesAboveIt()
        {
            var drawing = new DwgDrawing();
            drawing.CurrentLayer.Handle = new DwgHandle(0x500);
            var line = new DwgLine(new DwgPoint(0.0, 0.0, 0.0), new DwgPoint(1.0, 1.0, 0.0))
            {
                Layer = drawing.CurrentLayer,
            };
            drawing.ModelSpaceBlockRecord.Entities.Add(line);

            using (var stream = new MemoryStream())
            {
                drawing.Save(stream);
            }

            Assert.Equal(new DwgHandle(0x500), drawing.CurrentLayer.Handle);
            Assert.True((uint)line.Handle > 0x500);
            Assert.True(drawing.Variables.NextAvailableHandle.HandleOrOffset > (uint)line.Handle);
        }

        [Fact]
        public void RoundTripPreservesHandles()
        {
            var drawing = new DwgDrawing();
            drawing.CurrentLayer.Handle = new DwgHandle(0x500);
            var line = new DwgLine(new DwgPoint(0.0, 0.0, 0.0), new DwgPoint(1.0, 1.0, 0.0))
            {
                Layer = drawing.CurrentLayer,
                Handle = new DwgHandle(0x700),
            };
            drawing.ModelSpaceBlockRecord.Entities.Add(line);

            var roundTripped = RoundTrip(drawing);

            Assert.Equal(new DwgHandle(0x500), roundTripped.CurrentLayer.Handle);
            Assert.Equal(new DwgHandle(0x700), roundTripped.ModelSpaceBlockRecord.Entities[0].Handle);
        }

        [Fact]
        public void NewObjectsStartAtLoadedNextAvailableHandle()
        {
            var drawing = RoundTrip(new DwgDrawing());
            var nextAvailableHandle = drawing.Variables.NextAvailableHandle.HandleOrOffset;
            var line = new DwgLine(new DwgPoint(0.0, 0.0, 0.0), new DwgPoint(1.0, 1.0, 0.0))
            {
                Layer = drawing.CurrentLayer,
            };
            drawing.ModelSpaceBlockRecord.Entities.Add(line);

            using (var stream = new MemoryStream())
            {
                drawing.Save(stream);
            }

            Assert.True((uint)line.Handle >= nextAvailableHandle);
        }

        [Fact]
        public void SaveRejectsDuplicateHandles()
        {
            var drawing = new DwgDrawing();
            drawing.CurrentLayer.Handle = new DwgHandle(0x500);
            drawing.ContinuousLineType.Handle = new DwgHandle(0x500);

            Assert.Throws<InvalidOperationException>(() => drawing.Save(new MemoryStream()));
        }

        [Fact]
        public void SharedChildObjectIsNotTreatedAsDuplicate()
        {
            var drawing = new DwgDrawing();

            using (var stream = new MemoryStream())
            {
                drawing.Save(stream);
            }
        }

        [Fact]
        public void ObjectMapReadRejectsDuplicateHandles()
        {
            using (var dataStream = new MemoryStream())
            {
                var dataWriter = new BitWriter(dataStream);
                dataWriter.Write_MC(1);
                dataWriter.Write_MC(0);
                dataWriter.Write_MC(0);
                dataWriter.Write_MC(0);

                using (var mapStream = new MemoryStream())
                {
                    var mapWriter = new BitWriter(mapStream);
                    WriteObjectMapSection(mapWriter, dataWriter.AsBytes());
                    WriteObjectMapSection(mapWriter, Array.Empty<byte>());

                    Assert.Throws<DwgReadException>(() =>
                        DwgObjectCache.Parse(new BitReader(mapStream.ToArray()), DwgVersionId.R14, new List<DwgClassDefinition?>()));
                }
            }
        }

        [Fact]
        public void ObjectMapRejectsHandleGapsThatCannotBeEncoded()
        {
            var objectMap = new DwgObjectMap();
            objectMap.SetOffset(new DwgHandle(0x80000000), 0);

            Assert.Throws<InvalidOperationException>(() => objectMap.Write(new BitWriter(new MemoryStream())));
        }

        private static void WriteObjectMapSection(BitWriter writer, byte[] data)
        {
            writer.StartCrcCalculation(initialValue: DwgHeaderVariables.InitialCrcValue);
            writer.WriteShortBigEndian((short)(data.Length + 2));
            writer.WriteBytes(data);
            writer.WriteCrc(writeCrcAsMsb: true);
        }
    }
}
