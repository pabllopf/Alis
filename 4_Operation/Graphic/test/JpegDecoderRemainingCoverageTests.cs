using System;
using System.IO;
using System.Reflection;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers the remaining restart-marker, Huffman-error, grayscale, AC-coefficient and
    ///     out-of-bounds block-write branches of <see cref="JpegDecoder" />.
    /// </summary>
    public class JpegDecoderRemainingCoverageTests
    {
        /// <summary>
        ///     Packs a bit string into bytes padded with zero bits.
        /// </summary>
        /// <param name="bits">Bit string made of zero and one characters.</param>
        /// <returns>The packed bytes.</returns>
        private static byte[] PackBits(string bits)
        {
            byte[] data = new byte[(bits.Length + 7) / 8];
            for (int i = 0; i < bits.Length; i++)
            {
                if (bits[i] == '1')
                {
                    data[i >> 3] |= (byte) (1 << (7 - (i & 7)));
                }
            }

            return data;
        }

        /// <summary>
        ///     Concatenates byte arrays into one payload.
        /// </summary>
        /// <param name="parts">Parts to concatenate.</param>
        /// <returns>The concatenated bytes.</returns>
        private static byte[] Concat(params byte[][] parts)
        {
            int length = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                length += parts[i].Length;
            }

            byte[] result = new byte[length];
            int offset = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                Buffer.BlockCopy(parts[i], 0, result, offset, parts[i].Length);
                offset += parts[i].Length;
            }

            return result;
        }

        /// <summary>
        ///     Writes one JPEG marker segment with its two-byte length prefix.
        /// </summary>
        /// <param name="stream">Destination stream.</param>
        /// <param name="marker">Marker byte.</param>
        /// <param name="payload">Segment payload.</param>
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
        ///     Builds a baseline grayscale JPEG with custom Huffman counts, values and entropy bytes.
        /// </summary>
        /// <param name="width">Image width.</param>
        /// <param name="height">Image height.</param>
        /// <param name="dcValues">DC Huffman symbol values.</param>
        /// <param name="dcCounts">DC Huffman length counts.</param>
        /// <param name="acValues">AC Huffman symbol values.</param>
        /// <param name="acCounts">AC Huffman length counts.</param>
        /// <param name="entropy">Raw entropy-coded bytes.</param>
        /// <param name="restartInterval">Restart interval, or zero when absent.</param>
        /// <returns>The complete JPEG byte array.</returns>
        private static byte[] BuildGrayscaleJpeg(int width, int height, byte[] dcCounts, byte[] dcValues,
            byte[] acCounts, byte[] acValues, byte[] entropy, int restartInterval = 0)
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

            byte[] dcTable = new byte[17 + dcValues.Length];
            dcTable[0] = 0x00;
            Buffer.BlockCopy(dcCounts, 0, dcTable, 1, 16);
            Buffer.BlockCopy(dcValues, 0, dcTable, 17, dcValues.Length);
            WriteSegment(stream, 0xC4, dcTable);

            byte[] acTable = new byte[17 + acValues.Length];
            acTable[0] = 0x10;
            Buffer.BlockCopy(acCounts, 0, acTable, 1, 16);
            Buffer.BlockCopy(acValues, 0, acTable, 17, acValues.Length);
            WriteSegment(stream, 0xC4, acTable);

            if (restartInterval > 0)
            {
                WriteSegment(stream, 0xDD, new[] { (byte) (restartInterval >> 8), (byte) restartInterval });
            }

            byte[] frame =
            {
                8, (byte) (height >> 8), (byte) height, (byte) (width >> 8), (byte) width,
                1, 1, 0x11, 0
            };
            WriteSegment(stream, 0xC0, frame);
            WriteSegment(stream, 0xDA, new byte[] { 1, 1, 0x00, 0, 63, 0 });
            stream.Write(entropy, 0, entropy.Length);
            return stream.ToArray();
        }

        /// <summary>
        ///     Creates the standard single-symbol DC and AC count arrays.
        /// </summary>
        /// <returns>The count array with one code of length one.</returns>
        private static byte[] SimpleCounts()
        {
            byte[] counts = new byte[16];
            counts[0] = 1;
            return counts;
        }

        /// <summary>
        ///     Verifies grayscale decoding handles restart intervals and resets DC predictions between MCUs.
        /// </summary>
        [Fact]
        public void Decode_GrayscaleWithRestartMarkers_ResetsPredictionsAndDecodesAllMcus()
        {
            byte[] entropy = Concat(PackBits("00"), new byte[] { 0x00, 0x00 }, new byte[] { 0xFF, 0xD0 },
                PackBits("00"));
            byte[] jpeg = BuildGrayscaleJpeg(16, 8, SimpleCounts(), new byte[] { 0 },
                SimpleCounts(), new byte[] { 0 }, entropy, 1);

            Image image = JpegDecoder.Decode(jpeg);

            Assert.Equal(16, image.Width);
            Assert.Equal(8, image.Height);
            Assert.Equal(16 * 8 * 4, image.Data.Length);
            Assert.Equal(128, image.Data[0]);
            Assert.Equal(128, image.Data[1]);
            Assert.Equal(128, image.Data[2]);
            Assert.Equal(255, image.Data[3]);
            Assert.Equal(128, image.Data[image.Data.Length - 4]);
            Assert.Equal(255, image.Data[image.Data.Length - 1]);

            byte[] verticalEntropy = Concat(PackBits("00"), new byte[] { 0xFF, 0xD1 }, PackBits("00"));
            byte[] verticalJpeg = BuildGrayscaleJpeg(8, 16, SimpleCounts(), new byte[] { 0 },
                SimpleCounts(), new byte[] { 0 }, verticalEntropy, 1);
            Image vertical = JpegDecoder.Decode(verticalJpeg);
            Assert.Equal(8, vertical.Width);
            Assert.Equal(16, vertical.Height);

            byte[] intervalTwo = BuildGrayscaleJpeg(16, 8, SimpleCounts(), new byte[] { 0 },
                SimpleCounts(), new byte[] { 0 }, Concat(PackBits("00"), PackBits("00")), 2);
            Image twoMcu = JpegDecoder.Decode(intervalTwo);
            Assert.Equal(16, twoMcu.Width);
            Assert.Equal(8, twoMcu.Height);
        }

        /// <summary>
        ///     Verifies malformed restart markers report missing or invalid marker diagnostics.
        /// </summary>
        [Fact]
        public void Decode_MalformedRestartMarkers_ThrowInvalidData()
        {
            byte[] missing = BuildGrayscaleJpeg(16, 8, SimpleCounts(), new byte[] { 0 },
                SimpleCounts(), new byte[] { 0 }, PackBits("00"), 1);
            InvalidDataException missingError =
                Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(missing));
            Assert.Contains("restart marker", missingError.Message, StringComparison.OrdinalIgnoreCase);

            byte[] repeatedEnd = BuildGrayscaleJpeg(16, 8, SimpleCounts(), new byte[] { 0 },
                SimpleCounts(), new byte[] { 0 }, Concat(PackBits("00"), new byte[] { 0xFF, 0xFF }), 1);
            InvalidDataException repeatedError =
                Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(repeatedEnd));
            Assert.Contains("restart marker", repeatedError.Message, StringComparison.OrdinalIgnoreCase);

            byte[] badMarker = BuildGrayscaleJpeg(16, 8, SimpleCounts(), new byte[] { 0 },
                SimpleCounts(), new byte[] { 0 }, Concat(PackBits("00"), new byte[] { 0xFF, 0xD9 }), 1);
            InvalidDataException badMarkerError =
                Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(badMarker));
            Assert.Contains("Invalid JPEG restart marker", badMarkerError.Message);

            byte[] lowMarker = BuildGrayscaleJpeg(16, 8, SimpleCounts(), new byte[] { 0 },
                SimpleCounts(), new byte[] { 0 }, Concat(PackBits("00"), new byte[] { 0xFF, 0x00 }), 1);
            InvalidDataException lowMarkerError =
                Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(lowMarker));
            Assert.Contains("Invalid JPEG restart marker", lowMarkerError.Message);
        }

        /// <summary>
        ///     Verifies AC zero-run, coefficient overflow and oversized DC symbols are handled.
        /// </summary>
        [Fact]
        public void Decode_AcRunsAndInvalidDcSymbol_ExerciseBlockBranches()
        {
            byte[] acRunCounts = new byte[16];
            acRunCounts[0] = 1;
            acRunCounts[1] = 1;
            byte[] zrlJpeg = BuildGrayscaleJpeg(8, 8, SimpleCounts(), new byte[] { 0 },
                acRunCounts, new byte[] { 0x00, 0xF0 }, PackBits("0100"));
            Image zrlImage = JpegDecoder.Decode(zrlJpeg);
            Assert.Equal(8, zrlImage.Width);
            Assert.Equal(128, zrlImage.Data[0]);

            byte[] overflowCounts = new byte[16];
            overflowCounts[0] = 1;
            overflowCounts[1] = 2;
            byte[] overflowJpeg = BuildGrayscaleJpeg(8, 8, SimpleCounts(), new byte[] { 0 },
                overflowCounts, new byte[] { 0x00, 0xF0, 0xF1 }, PackBits("010101011"));
            Image overflowImage = JpegDecoder.Decode(overflowJpeg);
            Assert.Equal(8, overflowImage.Height);
            Assert.Equal(128, overflowImage.Data[0]);

            byte[] invalidDc = BuildGrayscaleJpeg(8, 8, SimpleCounts(), new byte[] { 16 },
                SimpleCounts(), new byte[] { 0 }, PackBits("0"));
            InvalidDataException dcError = Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(invalidDc));
            Assert.Contains("Invalid JPEG DC coefficient", dcError.Message);

            byte[] invalidStream = BuildGrayscaleJpeg(8, 8, SimpleCounts(), new byte[] { 0 },
                SimpleCounts(), new byte[] { 0 }, new byte[] { 0x80, 0x80 });
            InvalidDataException streamError = Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(invalidStream));
            Assert.Contains("Invalid JPEG Huffman stream", streamError.Message);
        }

        /// <summary>
        ///     Verifies truncated non-standalone segments and trailing fill bytes end parsing safely.
        /// </summary>
        [Fact]
        public void Decode_TruncatedSegmentAndTrailingMarkerFill_ThrowMissingData()
        {
            byte[] truncatedSegment = { 0xFF, 0xD8, 0xFF, 0xDB };
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(truncatedSegment));

            byte[] trailingFill = { 0xFF, 0xD8, 0xFF, 0xFF };
            Assert.Throws<InvalidDataException>(() => JpegDecoder.Decode(trailingFill));
        }

        /// <summary>
        ///     Verifies invalid Huffman table states through the private reader are rejected.
        /// </summary>
        [Fact]
        public void BitReader_DecodeHuffman_InvalidTableState_ThrowsInvalidCode()
        {
            Type bitReaderType = typeof(JpegDecoder).GetNestedType("BitReader", BindingFlags.NonPublic);
            Type tableType = typeof(JpegDecoder).GetNestedType("HuffmanTable", BindingFlags.NonPublic);
            Assert.NotNull(bitReaderType);
            Assert.NotNull(tableType);
            MethodInfo decode = bitReaderType.GetMethod("DecodeHuffman", BindingFlags.Instance | BindingFlags.Public);
            Assert.NotNull(decode);

            object nullValuesTable = Activator.CreateInstance(tableType, true);
            SetTable(tableType, nullValuesTable, null, 0, 0, 0);
            object reader = Activator.CreateInstance(bitReaderType,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
                new object[] { new byte[] { 0x00 }, 0 }, null);
            TargetInvocationException nullError =
                Assert.Throws<TargetInvocationException>(() => decode.Invoke(reader, new[] { nullValuesTable }));
            Assert.IsType<InvalidDataException>(nullError.InnerException);

            object negativeIndexTable = Activator.CreateInstance(tableType, true);
            SetTable(tableType, negativeIndexTable, new byte[] { 0 }, 1, 0, 0);
            object negativeReader = Activator.CreateInstance(bitReaderType,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
                new object[] { new byte[] { 0x00 }, 0 }, null);
            TargetInvocationException negativeError =
                Assert.Throws<TargetInvocationException>(() => decode.Invoke(negativeReader, new[] { negativeIndexTable }));
            Assert.IsType<InvalidDataException>(negativeError.InnerException);

            object largeIndexTable = Activator.CreateInstance(tableType, true);
            SetTable(tableType, largeIndexTable, new byte[] { 0 }, 0, 1, 0);
            object largeReader = Activator.CreateInstance(bitReaderType,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
                new object[] { new byte[] { 0x80 }, 0 }, null);
            TargetInvocationException largeError =
                Assert.Throws<TargetInvocationException>(() => decode.Invoke(largeReader, new[] { largeIndexTable }));
            Assert.IsType<InvalidDataException>(largeError.InnerException);
        }

        /// <summary>
        ///     Verifies out-of-bounds block writes leave component planes unchanged.
        /// </summary>
        [Fact]
        public void WriteBlock_OutOfBoundsTargets_LeavePlaneUnchanged()
        {
            Type componentType = typeof(JpegDecoder).GetNestedType("Component", BindingFlags.NonPublic);
            Assert.NotNull(componentType);
            object component = Activator.CreateInstance(componentType, true);
            byte[] plane = new byte[4];
            componentType.GetField("PlaneWidth").SetValue(component, 2);
            componentType.GetField("PlaneHeight").SetValue(component, 2);
            componentType.GetField("Plane").SetValue(component, plane);
            MethodInfo writeBlock = typeof(JpegDecoder).GetMethod("WriteBlock",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(writeBlock);
            byte[] pixels = new byte[64];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = 9;
            }

            writeBlock.Invoke(null, new object[] { component, pixels, 0, -8 });
            Assert.All(plane, value => Assert.Equal(0, value));

            writeBlock.Invoke(null, new object[] { component, pixels, 0, 2 });
            Assert.All(plane, value => Assert.Equal(0, value));

            writeBlock.Invoke(null, new object[] { component, pixels, -8, 0 });
            Assert.All(plane, value => Assert.Equal(0, value));

            writeBlock.Invoke(null, new object[] { component, pixels, 2, 0 });
            Assert.All(plane, value => Assert.Equal(0, value));
        }

        /// <summary>
        ///     Configures a private Huffman table for a single-code test.
        /// </summary>
        /// <param name="tableType">Private table type.</param>
        /// <param name="table">Table instance.</param>
        /// <param name="values">Symbol values or null.</param>
        /// <param name="minCode">Minimum code at length one.</param>
        /// <param name="maxCode">Maximum code at length one.</param>
        /// <param name="valuePointer">Value pointer at length one.</param>
        private static void SetTable(Type tableType, object table, byte[] values, int minCode, int maxCode, int valuePointer)
        {
            int[] min = new int[17];
            int[] max = new int[17];
            int[] pointer = new int[17];
            for (int i = 0; i < 17; i++)
            {
                max[i] = i == 1 ? maxCode : -1;
            }

            min[1] = minCode;
            pointer[1] = valuePointer;
            tableType.GetField("MinCode").SetValue(table, min);
            tableType.GetField("MaxCode").SetValue(table, max);
            tableType.GetField("ValPtr").SetValue(table, pointer);
            tableType.GetField("Values").SetValue(table, values);
        }
    }
}
