using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using IxMilia.Dwg.Objects;

namespace IxMilia.Dwg
{
    internal class DwgObjectMap
    {
        private uint _nextHandle = 1;
        private IDictionary<DwgHandle, int> _handleOffsets = new Dictionary<DwgHandle, int>();

        public int HandleCount => _handleOffsets.Count;

        internal void InitializeHandles(IEnumerable<DwgObject> objects, DwgHandle nextAvailableHandle)
        {
            var visited = new HashSet<DwgObject>(ObjectReferenceComparer.Instance);
            var handles = new Dictionary<DwgHandle, DwgObject>();
            var pending = new Stack<DwgObject>(objects);
            uint highestHandle = 0;

            while (pending.Count > 0)
            {
                var obj = pending.Pop();
                if (!visited.Add(obj))
                {
                    continue;
                }

                if (!obj.Handle.IsNull)
                {
                    if (handles.TryGetValue(obj.Handle, out var existing) && !ReferenceEquals(existing, obj))
                    {
                        throw new InvalidOperationException($"Objects {existing.GetType().Name} and {obj.GetType().Name} have the same handle {obj.Handle}.");
                    }

                    handles.Add(obj.Handle, obj);
                    highestHandle = Math.Max(highestHandle, (uint)obj.Handle);
                }

                foreach (var child in obj.ChildItems)
                {
                    pending.Push(child);
                }
            }

            if (highestHandle == uint.MaxValue)
            {
                throw new InvalidOperationException("The highest object handle leaves no valid next available handle.");
            }

            _nextHandle = Math.Max(1, Math.Max(highestHandle + 1, (uint)nextAvailableHandle));
        }

        internal void SetOffset(DwgHandle handle, int offset)
        {
            _handleOffsets.Add(handle, offset);
        }

        public int GetOffsetFromHandle(DwgHandle handle)
        {
            if (_handleOffsets.TryGetValue(handle, out var offset))
            {
                return offset;
            }

            throw new InvalidOperationException($"Unable to get offset from handle {handle}.");
        }

        internal void AssignHandle(DwgObject obj)
        {
            if (!obj.Handle.IsNull)
            {
                return;
            }

            if (_nextHandle == uint.MaxValue)
            {
                throw new InvalidOperationException("No handle remains that can be assigned while preserving a valid next available handle.");
            }

            obj.Handle = new DwgHandle(_nextHandle++);
        }

        public void SetNextAvailableHandle(DwgHeaderVariables variables)
        {
            variables.NextAvailableHandle = new DwgHandleReference(DwgHandleReferenceCode.Declaration, _nextHandle);
        }

        private const int MaxSectionSize = 2032;
        private const int MaxSectionSizeBuffer = 10; // the maximum size of 2 MC values

        public void Write(BitWriter writer)
        {
            void WriteSection(byte[] data)
            {
                writer.StartCrcCalculation(initialValue: DwgHeaderVariables.InitialCrcValue);
                writer.WriteShortBigEndian((short)(data.Length + 2)); // account for crc
                writer.WriteBytes(data);
                writer.WriteCrc(writeCrcAsMsb: true);
            }

            // write in sections, each section is at most 2032 bytes, stop writing if remaining space is less than 10
            var sectionStart = writer.Position;
            uint lastHandle = 0;
            var lastLocation = 0;
            var ms = new MemoryStream();
            var sectionWriter = new BitWriter(ms);
            foreach (var kvp in _handleOffsets.OrderBy(k => k.Key))
            {
                var sectionSize = writer.Position - sectionStart;
                if (sectionSize >= MaxSectionSize - MaxSectionSizeBuffer)
                {
                    // flush section
                    var sectionBytes = sectionWriter.AsBytes();
                    WriteSection(sectionBytes);
                    ms.Dispose();
                    ms = new MemoryStream();
                    sectionWriter = new BitWriter(ms);
                    sectionStart = writer.Position;
                }

                // now write the values
                var handleDiff = (uint)kvp.Key - lastHandle;
                if (handleDiff > int.MaxValue)
                {
                    throw new InvalidOperationException($"The gap between object handles {lastHandle:X} and {(uint)kvp.Key:X} is too large to encode.");
                }

                var locationDiff = kvp.Value - lastLocation;
                sectionWriter.Write_MC((int)handleDiff);
                sectionWriter.Write_MC(locationDiff);
                lastHandle = (uint)kvp.Key;
                lastLocation = kvp.Value;
            }

            // flush the final section
            var finalBytes = sectionWriter.AsBytes();
            if (finalBytes.Length > 0)
            {
                WriteSection(finalBytes);
            }

            ms.Dispose();

            // always finish with an empty section
            WriteSection(new byte[0]);
        }

        private sealed class ObjectReferenceComparer : IEqualityComparer<DwgObject>
        {
            public static ObjectReferenceComparer Instance { get; } = new ObjectReferenceComparer();

            public bool Equals(DwgObject? x, DwgObject? y) => ReferenceEquals(x, y);

            public int GetHashCode(DwgObject obj) => RuntimeHelpers.GetHashCode(obj);
        }
    }
}
