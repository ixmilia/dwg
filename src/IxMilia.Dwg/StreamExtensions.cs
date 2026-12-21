#if NETSTANDARD2_0
using System.IO;

namespace IxMilia.Dwg
{
    internal static class StreamExtensions
    {
        internal static void ReadExactly(this Stream stream, byte[] buffer)
        {
            var offset = 0;
            while (offset < buffer.Length)
            {
                var read = stream.Read(buffer, offset, buffer.Length - offset);
                if (read == 0)
                {
                    throw new EndOfStreamException();
                }

                offset += read;
            }
        }
    }
}
#endif
