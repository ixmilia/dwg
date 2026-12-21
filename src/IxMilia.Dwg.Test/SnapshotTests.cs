using System;
using System.IO;
using System.Runtime.CompilerServices;
using IxMilia.Dwg.Objects;
using Xunit;

namespace IxMilia.Dwg.Test
{
    /// <summary>
    /// Guards against unintended changes to the binary output of previously-supported file versions.
    /// Set the environment variable `IXMILIA_DWG_UPDATE_SNAPSHOTS=1` to regenerate the snapshots.
    /// </summary>
    public class SnapshotTests : TestBase
    {
        [Theory]
        [InlineData(DwgVersionId.R13)]
        [InlineData(DwgVersionId.R14)]
        [InlineData(DwgVersionId.R2000)]
        public void DefaultDrawingSnapshot(DwgVersionId version)
        {
            var drawing = new DwgDrawing();
            PrepareForSnapshot(drawing, version);
            VerifySnapshot(drawing, $"Default.{version}.dwg");
        }

        [Theory]
        [InlineData(DwgVersionId.R13)]
        [InlineData(DwgVersionId.R14)]
        [InlineData(DwgVersionId.R2000)]
        public void PopulatedDrawingSnapshot(DwgVersionId version)
        {
            var drawing = CreatePopulatedDrawing();
            PrepareForSnapshot(drawing, version);
            VerifySnapshot(drawing, $"Populated.{version}.dwg");
        }

        [Fact]
        public void ResavedR14FileSnapshot()
        {
            var drawing = DwgDrawing.Load(Path.Combine("Drawings", "R14.dwg"));
            VerifySnapshot(drawing, "Resaved.R14.dwg");
        }

        internal static void PrepareForSnapshot(DwgDrawing drawing, DwgVersionId version)
        {
            drawing.FileHeader.Version = version;
            drawing.Variables.CreationDate = new DateTime(2000, 1, 2, 3, 4, 5);
            drawing.Variables.UpdateDate = new DateTime(2001, 2, 3, 4, 5, 6);
            drawing.Variables.FingerprintGuid = "{00000000-0000-0000-0000-000000000001}";
            drawing.Variables.VersionGuid = "{00000000-0000-0000-0000-000000000002}";
        }

        internal static DwgDrawing CreatePopulatedDrawing()
        {
            var drawing = new DwgDrawing();
            var layer = drawing.CurrentLayer;

            var lineType = new DwgLineType("dashed");
            lineType.DashInfos.Add(new DwgLineType.DwgLineTypeDashInfo(0.5));
            lineType.DashInfos.Add(new DwgLineType.DwgLineTypeDashInfo(0.25));
            drawing.LineTypes.Add(lineType);

            var otherLayer = new DwgLayer("other-layer", lineType) { Color = DwgColor.FromIndex(3) };
            drawing.Layers.Add(otherLayer);

            var blockHeader = DwgBlockHeader.CreateBlockRecordWithName("some-block", layer);
            blockHeader.Entities.Add(new DwgLine(new DwgPoint(0.0, 0.0, 0.0), new DwgPoint(1.0, 1.0, 0.0)) { Layer = layer });
            drawing.BlockHeaders.Add(blockHeader);

            foreach (var entity in GetTestEntities())
            {
                entity.Layer = layer;
                drawing.ModelSpaceBlockRecord.Entities.Add(entity);
            }

            drawing.ModelSpaceBlockRecord.Entities.Add(new DwgLine(new DwgPoint(1.0, 2.0, 3.0), new DwgPoint(4.0, 5.0, 6.0)) { Layer = otherLayer, LineType = lineType, Color = DwgColor.FromIndex(1), LineTypeScale = 2.0 });
            drawing.ModelSpaceBlockRecord.Entities.Add(new DwgCircle(new DwgPoint(1.0, 2.0, 3.0), 4.0) { Layer = layer, Thickness = 2.5, Extrusion = new DwgVector(0.0, 1.0, 0.0) });
            drawing.ModelSpaceBlockRecord.Entities.Add(new DwgFace3D(new DwgPoint(0.0, 0.0, 0.0), new DwgPoint(1.0, 0.0, 0.0), new DwgPoint(1.0, 1.0, 1.0), new DwgPoint(0.0, 1.0, 1.0)) { Layer = layer });
            drawing.ModelSpaceBlockRecord.Entities.Add(new DwgSolid() { Layer = layer, FirstCorner = new DwgPoint(0.0, 0.0, 0.0), SecondCorner = new DwgPoint(1.0, 0.0, 0.0), ThirdCorner = new DwgPoint(0.0, 1.0, 0.0), FourthCorner = new DwgPoint(1.0, 1.0, 0.0) });
            drawing.ModelSpaceBlockRecord.Entities.Add(new DwgTrace() { Layer = layer, FirstCorner = new DwgPoint(0.0, 0.0, 0.0), SecondCorner = new DwgPoint(2.0, 0.0, 0.0), ThirdCorner = new DwgPoint(0.0, 2.0, 0.0), FourthCorner = new DwgPoint(2.0, 2.0, 0.0) });
            drawing.ModelSpaceBlockRecord.Entities.Add(new DwgRay(new DwgPoint(1.0, 1.0, 0.0), new DwgVector(1.0, 0.0, 0.0)) { Layer = layer });
            drawing.ModelSpaceBlockRecord.Entities.Add(new DwgXLine(new DwgPoint(2.0, 2.0, 0.0), new DwgVector(0.0, 1.0, 0.0)) { Layer = layer });
            drawing.ModelSpaceBlockRecord.Entities.Add(new DwgMText() { Layer = layer, InsertionPoint = new DwgPoint(1.0, 2.0, 0.0), TextHeight = 0.5, Text = "mtext value" });

            var insert = new DwgInsert(blockHeader, new DwgAttribute("attribute value")) { Layer = layer, Location = new DwgPoint(5.0, 6.0, 0.0), XScale = 2.0, YScale = 3.0, ZScale = 4.0, Rotation = 0.5 };
            insert.Attributes[0].Layer = layer;
            drawing.ModelSpaceBlockRecord.Entities.Add(insert);

            var minsert = new DwgMInsert(blockHeader) { Layer = layer, Location = new DwgPoint(7.0, 8.0, 0.0), ColumnCount = 2, RowCount = 3, ColumnSpacing = 1.5, RowSpacing = 2.5 };
            drawing.ModelSpaceBlockRecord.Entities.Add(minsert);

            drawing.PaperSpaceBlockRecord.Entities.Add(new DwgLine(new DwgPoint(0.0, 0.0, 0.0), new DwgPoint(3.0, 4.0, 0.0)) { Layer = layer });

            var xrecord = new DwgXRecord() { Parent = drawing.NamedObjectDictionary };
            drawing.NamedObjectDictionary["some-xrecord"] = xrecord;

            var group = new DwgGroup() { Name = "some-group", IsSelectable = true };
            drawing.GroupDictionary["some-group"] = group;

            return drawing;
        }

        internal static void VerifySnapshot(DwgDrawing drawing, string snapshotName, [CallerFilePath] string callerFilePath = "")
        {
            byte[] actual;
            using (var ms = new MemoryStream())
            {
                drawing.Save(ms);
                actual = ms.ToArray();
            }

            // ensure the output is readable
            DwgDrawing.Load(actual);

            var sourceSnapshotPath = Path.Combine(Path.GetDirectoryName(callerFilePath)!, "Drawings", "Snapshots", snapshotName);
            if (Environment.GetEnvironmentVariable("IXMILIA_DWG_UPDATE_SNAPSHOTS") == "1")
            {
                Directory.CreateDirectory(Path.GetDirectoryName(sourceSnapshotPath)!);
                File.WriteAllBytes(sourceSnapshotPath, actual);
                return;
            }

            var expected = File.ReadAllBytes(Path.Combine("Drawings", "Snapshots", snapshotName));
            var length = Math.Min(expected.Length, actual.Length);
            for (int i = 0; i < length; i++)
            {
                if (expected[i] != actual[i])
                {
                    Assert.Fail($"Snapshot '{snapshotName}' differs at byte offset 0x{i:X}.  Expected: 0x{expected[i]:X2}, Actual: 0x{actual[i]:X2}");
                }
            }

            Assert.Equal(expected.Length, actual.Length);
        }
    }
}
