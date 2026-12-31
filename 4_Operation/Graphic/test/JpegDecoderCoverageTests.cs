using System;
using System.Collections.Generic;
using System.IO;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers baseline JPEG decoding, segment parsing, validation failures, malformed
    ///     tables and entropy stream error handling in <see cref="JpegDecoder" />.
    /// </summary>
    public class JpegDecoderCoverageTests
    {
        private const string RedJpegBase64 = "/9j/4AAQSkZJRgABAgAAAQABAAD//gAQTGF2YzYzLjI0LjEwMAD/2wBDAAgEBAQEBAUFBQUFBQYGBgYGBgYGBgYGBgYHBwcICAgHBwcGBgcHCAgICAkJCQgICAgJCQoKCgwMCwsODg4RERT/xABMAAEBAAAAAAAAAAAAAAAAAAAABgEBAQAAAAAAAAAAAAAAAAAABgcQAQAAAAAAAAAAAAAAAAAAAAARAQAAAAAAAAAAAAAAAAAAAAD/wAARCAAIAAgDASIAAhEAAxEA/9oADAMBAAIRAxEAPwCLAE1/f//Z";
        private const string GrayJpegBase64 = "/9j/4AAQSkZJRgABAgAAAQABAAD//gAQTGF2YzYzLjI0LjEwMAD/2wBDAAgEBAQEBAUFBQUFBQYGBgYGBgYGBgYGBgYHBwcICAgHBwcGBgcHCAgICAkJCQgICAgJCQoKCgwMCwsODg4RERT/xABKAAEAAAAAAAAAAAAAAAAAAAAAAQEAAAAAAAAAAAAAAAAAAAAAEAEAAAAAAAAAAAAAAAAAAAAAEQEAAAAAAAAAAAAAAAAAAAAA/8AAEQgACAAIAwESAAISAAMSAP/aAAwDAQACEQMRAD8AAA//2Q==";
        private const string TestPattern16JpegBase64 = "/9j/4AAQSkZJRgABAgAAAQABAAD//gAQTGF2YzYzLjI0LjEwMAD/2wBDAAgEBAQEBAUFBQUFBQYGBgYGBgYGBgYGBgYHBwcICAgHBwcGBgcHCAgICAkJCQgICAgJCQoKCgwMCwsODg4RERT/xABrAAEBAQAAAAAAAAAAAAAAAAAGAwUBAQEAAAAAAAAAAAAAAAAAAAECEAACAgEEAAUFAQAAAAAAAAAEAwIFARIGBxEhABMiFDEkQSMWFREAAQQDAQEBAQAAAAAAAAAAAQIDBREEBhITFCIV/8AAEQgAEAAQAwEiAAIRAAMRAP/aAAwDAQACEQMRAD8AMyqLXj3iuiKDsHh2NkEPaTKrynpnBJ0hyhFQZCKGQlAUzSRGPeMtkzGucMRz5bb53iPw1uwGxqq8MSrSUP8A6AAQI0IsDZ8VZHx1LkNGJEVEvYP+1a8vzHLdUe8ZyrcXb28ONNtq/pasGANXV1Tm+sM+MMhDBjRaz7tWF+tISXS5Z9uZZjqlp8Y8t1e4+Rr+xqEUNsLlWjQ1QhRuXdYRL2rihP1ijV4Sl4S7/HmZAN7MjUXNTpAjVbAdko/ylPqIjuO05fzKkS2Bk2GQ/wCQUb5CxZiKRkbJDQEvwqTZM0MtvLCQws+expgry3KxH1NtrhPip1ZbDTBTXh+f/9k=";

        private static byte[] FromBase64(string value) => Convert.FromBase64String(value);

        private static byte[] BuildJpeg(params byte[][] segments)
        {
            using MemoryStream stream = new MemoryStream();
            stream.WriteByte(0xFF);
            stream.WriteByte(0xD8);
            foreach (byte[] segment in segments)
            {
                stream.Write(segment, 0, segment.Length);
            }

            return stream.ToArray();
        }

        private static byte[] Segment(byte marker, params byte[] payload)
        {
            byte[] result = new byte[payload.Length + 4];
            result[0] = 0xFF;
            result[1] = marker;
            result[2] = (byte) ((payload.Length + 2) >> 8);
            result[3] = (byte) (payload.Length + 2);
            Buffer.BlockCopy(payload, 0, result, 4, payload.Length);
            return result;
        }

        private static bool IsStandalone(byte marker) =>
            marker == 0xD9 || marker == 0xD8 || marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7);

        private static (int SegmentStart, int PayloadStart, int Length) FindSegment(byte[] data, byte marker)
        {
            int position = 2;
            while (position + 3 < data.Length)
            {
                if (data[position] != 0xFF)
                {
                    position++;
                    continue;
                }

                while (position < data.Length && data[position] == 0xFF)
                {
                    position++;
                }

                if (position >= data.Length)
                {
                    break;
                }

                byte current = data[position++];
                if (IsStandalone(current))
                {
                    continue;
                }

                if (position + 1 >= data.Length)
                {
                    break;
                }

                int length = (data[position] << 8) | data[position + 1];
                if (current == marker)
                {
                    return (position - 2, position + 2, length);
                }

                position += length;
            }

            throw new InvalidOperationException("Marker not found: " + marker.ToString("X2"));
        }

        private static byte[] InsertBeforeSos(byte[] jpeg, byte[] inserted)
        {
            int sos = FindSegment(jpeg, 0xDA).SegmentStart;
            byte[] result = new byte[jpeg.Length + inserted.Length];
            Buffer.BlockCopy(jpeg, 0, result, 0, sos);
            Buffer.BlockCopy(inserted, 0, result, sos, inserted.Length);
            Buffer.BlockCopy(jpeg, sos, result, sos + inserted.Length, jpeg.Length - sos);
            return result;
        }

        private static byte[] Mutate(byte[] source, Action<byte[]> mutation)
        {
            byte[] copy = (byte[]) source.Clone();
            mutation(copy);
            return copy;
        }

        /// <summary>
        ///     Verifies real baseline color, grayscale and multi-MCU JPEG images decode to RGBA.
        /// </summary>
        [Fact]
        public void Decode_RealBaselineJpegs_ReturnsRgbaImages()
        {
            Image red = JpegDecoder.Decode(FromBase64(RedJpegBase64));
            Assert.Equal(8, red.Width);
            Assert.Equal(8, red.Height);
            Assert.Equal(8 * 8 * 4, red.Data.Length);
            Assert.True(red.Data[0] > 150);
            Assert.Equal(255, red.Data[3]);

            Image gray = JpegDecoder.Decode(FromBase64(GrayJpegBase64));
            Assert.Equal(8, gray.Width);
            Assert.Equal(8, gray.Height);
            Assert.Equal(255, gray.Data[3]);

            Image pattern = JpegDecoder.Decode(FromBase64(TestPattern16JpegBase64));
            Assert.Equal(16, pattern.Width);
            Assert.Equal(16, pattern.Height);
            Assert.Equal(16 * 16 * 4, pattern.Data.Length);
            Assert.Equal(255, pattern.Data[3]);
            Assert.Contains(pattern.Data, value => value != 0);
        }

        /// <summary>
        ///     Verifies structurally invalid and incomplete streams are rejected.
        /// </summary>
        [Fact]
        public void Decode_InvalidSignaturesAndMissingSegments_ThrowInvalidData()
        {
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(null));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(Array.Empty<byte>()));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(new byte[] { 0xFF, 0xD9 }));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(new byte[] { 1, 2, 3, 4 }));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg()));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(new byte[] { 0xFF, 0xD9 })));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(new byte[] { 0xFF, 0xD0 })));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(new byte[] { 0xFF, 0x01 })));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(new byte[] { 0xFF })));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(new byte[] { 0xFF, 0xD8, 0x00, 0x01, 0x02 }));
        }

        /// <summary>
        ///     Verifies malformed segment lengths, quantization tables and Huffman tables fail.
        /// </summary>
        [Fact]
        public void Decode_MalformedSegmentsAndTables_ThrowExpectedExceptions()
        {
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(new byte[] { 0xFF, 0xDB, 0x00, 0x01 })));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(new byte[] { 0xFF, 0xDB, 0x00, 0x20, 0x00, 0x00 })));

            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xDB, 0x04, 0x00))));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xDB, 0x20))));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xDB, 0x00))));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xDB, 0x10, 1, 2))));

            byte[] quant16 = new byte[129];
            quant16[0] = 0x10;
            quant16[1] = 0xFF;
            quant16[2] = 0xFF;
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xDB, quant16))));

            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xC4, 0x04))));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xC4, 0x00, 1, 2))));
            byte[] counts = new byte[17];
            counts[0] = 0x00;
            counts[1] = 5;
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xC4, counts))));
            byte[] validHuffman = new byte[18];
            validHuffman[0] = 0x00;
            validHuffman[2] = 1;
            validHuffman[17] = 0x00;
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xC4, validHuffman))));
        }

        /// <summary>
        ///     Verifies frame header validation and every progressive/lossless marker rejection.
        /// </summary>
        [Fact]
        public void Decode_InvalidFrameHeadersAndProgressiveMarkers_Throw()
        {
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xC0, 8, 0))));
            Assert.Throws<NotSupportedException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xC0, 12, 0, 8, 0, 8, 1, 1, 0x11, 0))));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xC0, 8, 0, 8, 0, 8, 0))));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xC0, 8, 0, 8, 0, 8, 5))));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xC0, 8, 0, 8, 0, 8, 1, 1, 0x00, 0))));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xC0, 8, 0, 8, 0, 8, 1, 1, 0x11, 4))));

            byte[] progressive =
            {
                0xC2, 0xC3, 0xC5, 0xC6, 0xC7, 0xC9, 0xCA, 0xCB, 0xCD, 0xCE, 0xCF
            };
            foreach (byte marker in progressive)
            {
                Assert.Throws<NotSupportedException>(() => JpegDecoder.Decode(BuildJpeg(Segment(marker))));
            }

            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xDD))));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xDD, 0, 1))));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(BuildJpeg(Segment(0xFE, 1, 2, 3))));
        }

        /// <summary>
        ///     Verifies malformed scan headers are rejected and valid DRI segments are accepted.
        /// </summary>
        [Fact]
        public void Decode_ScanHeaderValidationAndDriInsertion_Work()
        {
            byte[] jpeg = FromBase64(RedJpegBase64);
            (int sosSegmentStart, int sosPayload, int sosLength) = FindSegment(jpeg, 0xDA);
            int scanCount = jpeg[sosPayload];

            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(Mutate(jpeg, data =>
            {
                data[sosPayload] = 0;
            })));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(Mutate(jpeg, data =>
            {
                data[sosPayload] = 5;
            })));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(Mutate(jpeg, data =>
            {
                data[sosPayload + 1] = 99;
            })));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(Mutate(jpeg, data =>
            {
                data[sosPayload + 2] = 0x44;
            })));
            Assert.Throws<NotSupportedException>(() => JpegDecoder.Decode(Mutate(jpeg, data =>
            {
                data[sosPayload + 1 + (scanCount * 2)] = 1;
            })));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(Mutate(jpeg, data =>
            {
                data[sosSegmentStart + 2] = 0;
                data[sosSegmentStart + 3] = 2;
                data[sosPayload - 2] = 0;
                data[sosPayload - 1] = 2;
            })));

            byte[] withDri = InsertBeforeSos(jpeg, Segment(0xDD, 0, 1));
            Image image = JpegDecoder.Decode(withDri);
            Assert.Equal(8, image.Width);
            Assert.Equal(8, image.Height);
        }

        /// <summary>
        ///     Verifies frame quantization-table lookups and entropy-stream corruptions fail.
        /// </summary>
        [Fact]
        public void Decode_QuantLookupAndEntropyCorruption_Throw()
        {
            byte[] jpeg = FromBase64(RedJpegBase64);
            int sofPayload = FindSegment(jpeg, 0xC0).PayloadStart;
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(Mutate(jpeg, data =>
            {
                data[sofPayload + 8] = 1;
            })));

            (int sosStart, _, int sosLength) = FindSegment(jpeg, 0xDA);
            int entropyStart = sosStart + 2 + sosLength;
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(Mutate(jpeg, data =>
            {
                data[entropyStart] = 0xFF;
                data[entropyStart + 1] = 0xD9;
            })));
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(Mutate(jpeg, data =>
            {
                for (int i = entropyStart; i < data.Length; i++)
                {
                    data[i] = 0xFF;
                }
            })));
            byte[] truncated = new byte[entropyStart];
            Buffer.BlockCopy(jpeg, 0, truncated, 0, entropyStart);
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(truncated));

            int dhtPayload = FindSegment(jpeg, 0xC4).PayloadStart;
            Assert.ThrowsAny<InvalidDataException>(() => JpegDecoder.Decode(Mutate(jpeg, data =>
            {
                data[dhtPayload + 17] = 16;
            })));
        }
    }
}
