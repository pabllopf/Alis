using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Shared deterministic image and asset-pack builders used by coverage remediation tests.
    /// </summary>
    internal static class CoverageAssetFixtures
    {
        /// <summary>
        ///     Builds a 24-bit BMP with top-left red pixel and remaining pixels white.
        /// </summary>
        /// <param name="width">Image width.</param>
        /// <param name="height">Image height.</param>
        /// <returns>The BMP bytes.</returns>
        internal static byte[] MinimalBmp(int width, int height)
        {
            int rowSize = (width * 3 + 3) / 4 * 4;
            int pixelSize = rowSize * height;
            byte[] bmp = new byte[54 + pixelSize];
            bmp[0] = (byte) 'B';
            bmp[1] = (byte) 'M';
            WriteUInt32LittleEndian(bmp, 2, (uint) bmp.Length);
            WriteUInt32LittleEndian(bmp, 10, 54);
            WriteUInt32LittleEndian(bmp, 14, 40);
            WriteUInt32LittleEndian(bmp, 18, (uint) width);
            WriteUInt32LittleEndian(bmp, 22, (uint) height);
            bmp[26] = 1;
            bmp[28] = 24;
            WriteUInt32LittleEndian(bmp, 34, (uint) pixelSize);
            int offset = 54;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool first = y == 0 && x == 0;
                    bmp[offset++] = first ? (byte) 0 : (byte) 255;
                    bmp[offset++] = first ? (byte) 0 : (byte) 255;
                    bmp[offset++] = first ? (byte) 255 : (byte) 255;
                }

                while (offset < 54 + rowSize * (y + 1))
                {
                    bmp[offset++] = 0;
                }
            }

            return bmp;
        }

        /// <summary>
        ///     Builds a minimal baseline grayscale JPEG with one DC and one AC EOB code.
        /// </summary>
        /// <param name="width">Image width.</param>
        /// <param name="height">Image height.</param>
        /// <returns>The JPEG bytes.</returns>
        internal static byte[] MinimalGrayscaleJpeg(int width, int height)
        {
            using MemoryStream stream = new MemoryStream();
            stream.WriteByte(0xFF);
            stream.WriteByte(0xD8);

            byte[] quant = new byte[65];
            quant[0] = 0;
            for (int i = 1; i < quant.Length; i++)
            {
                quant[i] = 1;
            }

            WriteSegment(stream, 0xDB, quant);
            byte[] table = new byte[18];
            table[0] = 0x00;
            table[1] = 1;
            table[17] = 0x00;
            WriteSegment(stream, 0xC4, table);
            byte[] acTable = new byte[18];
            acTable[0] = 0x10;
            acTable[1] = 1;
            acTable[17] = 0x00;
            WriteSegment(stream, 0xC4, acTable);
            byte[] frame =
            {
                8, (byte) (height >> 8), (byte) height, (byte) (width >> 8), (byte) width,
                1, 1, 0x11, 0
            };
            WriteSegment(stream, 0xC0, frame);
            WriteSegment(stream, 0xDA, new byte[] { 1, 1, 0x00, 0, 63, 0 });
            int mcuWidth = 8;
            int mcuHeight = 8;
            int mcus = ((width + mcuWidth - 1) / mcuWidth) * ((height + mcuHeight - 1) / mcuHeight);
            for (int i = 0; i < mcus; i++)
            {
                stream.WriteByte(0x00);
            }

            return stream.ToArray();
        }

        /// <summary>
        ///     Builds a one-pixel RGBA PNG using zlib compression.
        /// </summary>
        /// <returns>The PNG bytes.</returns>
        internal static byte[] MinimalPng()
        {
            byte[] signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
            using MemoryStream png = new MemoryStream();
            png.Write(signature, 0, signature.Length);
            byte[] header = new byte[13];
            WriteUInt32BigEndian(header, 0, 1u);
            WriteUInt32BigEndian(header, 4, 1u);
            header[8] = 8;
            header[9] = 6;
            WriteChunk(png, "IHDR", header);
            byte[] raw = { 0, 10, 20, 30, 255 };
            using MemoryStream compressed = new MemoryStream();
            using (ZLibStream zlib = new ZLibStream(compressed, CompressionLevel.Optimal, true))
            {
                zlib.Write(raw, 0, raw.Length);
            }

            WriteChunk(png, "IDAT", compressed.ToArray());
            WriteChunk(png, "IEND", Array.Empty<byte>());
            return png.ToArray();
        }

        /// <summary>
        ///     Builds a zip archive containing the supplied named entries.
        /// </summary>
        /// <param name="entries">Entries to add.</param>
        /// <returns>The archive bytes.</returns>
        internal static byte[] Zip(params (string Name, byte[] Content)[] entries)
        {
            using MemoryStream stream = new MemoryStream();
            using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    ZipArchiveEntry entry = archive.CreateEntry(entries[i].Name, CompressionLevel.Optimal);
                    using Stream entryStream = entry.Open();
                    entryStream.Write(entries[i].Content, 0, entries[i].Content.Length);
                }
            }

            return stream.ToArray();
        }

        /// <summary>
        ///     Writes one JPEG marker segment.
        /// </summary>
        /// <param name="stream">Destination stream.</param>
        /// <param name="marker">Marker byte.</param>
        /// <param name="payload">Payload bytes.</param>
        private static void WriteSegment(Stream stream, byte marker, byte[] payload)
        {
            int length = payload.Length + 2;
            stream.WriteByte(0xFF);
            stream.WriteByte(marker);
            stream.WriteByte((byte) (length >> 8));
            stream.WriteByte((byte) length);
            stream.Write(payload, 0, payload.Length);
        }

        /// <summary>
        ///     Writes one PNG chunk with a zero CRC.
        /// </summary>
        /// <param name="stream">Destination stream.</param>
        /// <param name="type">Chunk type.</param>
        /// <param name="data">Chunk payload.</param>
        private static void WriteChunk(Stream stream, string type, byte[] data)
        {
            byte[] length = new byte[4];
            WriteUInt32BigEndian(length, 0, (uint) data.Length);
            stream.Write(length, 0, 4);
            byte[] typeBytes = Encoding.ASCII.GetBytes(type);
            stream.Write(typeBytes, 0, 4);
            stream.Write(data, 0, data.Length);
            stream.Write(new byte[4], 0, 4);
        }

        /// <summary>
        ///     Writes a big-endian unsigned integer.
        /// </summary>
        /// <param name="buffer">Destination buffer.</param>
        /// <param name="offset">Write offset.</param>
        /// <param name="value">Value to write.</param>
        private static void WriteUInt32BigEndian(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte) (value >> 24);
            buffer[offset + 1] = (byte) (value >> 16);
            buffer[offset + 2] = (byte) (value >> 8);
            buffer[offset + 3] = (byte) value;
        }

        /// <summary>
        ///     Writes a little-endian unsigned integer.
        /// </summary>
        /// <param name="buffer">Destination buffer.</param>
        /// <param name="offset">Write offset.</param>
        /// <param name="value">Value to write.</param>
        private static void WriteUInt32LittleEndian(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte) value;
            buffer[offset + 1] = (byte) (value >> 8);
            buffer[offset + 2] = (byte) (value >> 16);
            buffer[offset + 3] = (byte) (value >> 24);
        }
    }
}
