using System;
using System.Collections.Generic;
using System.IO;
using Alis.Core.Graphic;

namespace Alis.Core.Graphic
{
    /// <summary>
    ///     Baseline JPEG decoder implemented with the BCL so photo assets can be previewed
    ///     on every platform without native imaging dependencies.
    /// </summary>
    internal static class JpegDecoder
    {
        /// <summary>
        /// The zig zag
        /// </summary>
        private static readonly int[] ZigZag =
        {
            0, 1, 8, 16, 9, 2, 3, 10,
            17, 24, 32, 25, 18, 11, 4, 5,
            12, 19, 26, 33, 40, 48, 41, 34,
            27, 20, 13, 6, 7, 14, 21, 28,
            35, 42, 49, 56, 57, 50, 43, 36,
            29, 22, 15, 23, 30, 37, 44, 51,
            58, 59, 52, 45, 38, 31, 39, 46,
            53, 60, 61, 54, 47, 55, 62, 63
        };

        /// <summary>
        /// The create idct table
        /// </summary>
        private static readonly float[,] IdctCos = CreateIdctTable();

        /// <summary>
        /// Creates the idct table
        /// </summary>
        /// <returns>The table</returns>
        private static float[,] CreateIdctTable()
        {
            float[,] table = new float[8, 8];
            double factor = Math.Sqrt(0.5);
            for (int x = 0; x < 8; x++)
            {
                for (int u = 0; u < 8; u++)
                {
                    double scale = u == 0 ? factor : 1.0;
                    table[x, u] = (float) (Math.Cos(((2 * x) + 1) * u * Math.PI / 16.0) * scale * 0.5);
                }
            }

            return table;
        }

        /// <summary>
        /// The huffman table class
        /// </summary>
        private sealed class HuffmanTable
        {
            /// <summary>
            /// The min code
            /// </summary>
            public readonly int[] MinCode = new int[17];
            /// <summary>
            /// The max code
            /// </summary>
            public readonly int[] MaxCode = new int[17];
            /// <summary>
            /// The val ptr
            /// </summary>
            public readonly int[] ValPtr = new int[17];
            /// <summary>
            /// The empty
            /// </summary>
            public byte[] Values = Array.Empty<byte>();

            /// <summary>
            /// Builds the counts
            /// </summary>
            /// <param name="counts">The counts</param>
            /// <param name="values">The values</param>
            public void Build(ReadOnlySpan<byte> counts, ReadOnlySpan<byte> values)
            {
                Values = values.ToArray();
                int code = 0;
                int valueIndex = 0;
                for (int length = 1; length <= 16; length++)
                {
                    int count = counts[length - 1];
                    if (count == 0)
                    {
                        MinCode[length] = 0;
                        MaxCode[length] = -1;
                        ValPtr[length] = 0;
                    }
                    else
                    {
                        MinCode[length] = code;
                        ValPtr[length] = valueIndex;
                        MaxCode[length] = code + count - 1;
                        valueIndex += count;
                        code += count;
                    }

                    code <<= 1;
                }
            }
        }

        /// <summary>
        /// The component class
        /// </summary>
        private sealed class Component
        {
            /// <summary>
            /// The id
            /// </summary>
            public int Id;
            /// <summary>
            /// The horizontal
            /// </summary>
            public int Horizontal;
            /// <summary>
            /// The vertical
            /// </summary>
            public int Vertical;
            /// <summary>
            /// The quant table
            /// </summary>
            public int QuantTable;
            /// <summary>
            /// The dc table
            /// </summary>
            public HuffmanTable DcTable;
            /// <summary>
            /// The ac table
            /// </summary>
            public HuffmanTable AcTable;
            /// <summary>
            /// The dc prediction
            /// </summary>
            public int DcPrediction;
            /// <summary>
            /// The plane
            /// </summary>
            public byte[] Plane;
            /// <summary>
            /// The plane width
            /// </summary>
            public int PlaneWidth;
            /// <summary>
            /// The plane height
            /// </summary>
            public int PlaneHeight;
        }

        /// <summary>
        /// The bit reader class
        /// </summary>
        private sealed class BitReader
        {
            /// <summary>
            /// The data
            /// </summary>
            private readonly byte[] _data;
            /// <summary>
            /// The position
            /// </summary>
            private int _position;
            /// <summary>
            /// The bit buffer
            /// </summary>
            private int _bitBuffer;
            /// <summary>
            /// The bit count
            /// </summary>
            private int _bitCount;

            /// <summary>
            /// Initializes a new instance of the <see cref="BitReader"/> class
            /// </summary>
            /// <param name="data">The data</param>
            /// <param name="position">The position</param>
            public BitReader(byte[] data, int position)
            {
                _data = data;
                _position = position;
            }

            /// <summary>
            /// Reads the bit
            /// </summary>
            /// <returns>The int</returns>
            public int ReadBit()
            {
                if (_bitCount == 0)
                {
                    int next = ReadEntropyByte();
                    _bitBuffer = next;
                    _bitCount = 8;
                }

                _bitCount--;
                return (_bitBuffer >> _bitCount) & 1;
            }

            /// <summary>
            /// Reads the bits using the specified count
            /// </summary>
            /// <param name="count">The count</param>
            /// <returns>The value</returns>
            public int ReadBits(int count)
            {
                int value = 0;
                for (int i = 0; i < count; i++)
                {
                    value = (value << 1) | ReadBit();
                }

                return value;
            }

            /// <summary>
            /// Decodes the huffman using the specified table
            /// </summary>
            /// <param name="table">The table</param>
            /// <exception cref="InvalidDataException">Invalid JPEG Huffman code.</exception>
            /// <exception cref="InvalidDataException">Invalid JPEG Huffman stream.</exception>
            /// <returns>The int</returns>
            public int DecodeHuffman(HuffmanTable table)
            {
                int code = 0;
                for (int length = 1; length <= 16; length++)
                {
                    code = (code << 1) | ReadBit();
                    int max = table.MaxCode[length];
                    if (max >= 0 && code <= max)
                    {
                        int index = table.ValPtr[length] + code - table.MinCode[length];
                        if (table.Values == null || index < 0 || index >= table.Values.Length)
                        {
                            throw new InvalidDataException("Invalid JPEG Huffman code.");
                        }

                        return table.Values[index];
                    }
                }

                throw new InvalidDataException("Invalid JPEG Huffman stream.");
            }

            /// <summary>
            /// Discards the bits
            /// </summary>
            public void DiscardBits()
            {
                _bitCount = 0;
            }

            /// <summary>
            /// Consumes the restart marker
            /// </summary>
            /// <exception cref="InvalidDataException">Invalid JPEG restart marker.</exception>
            /// <exception cref="InvalidDataException">Missing JPEG restart marker.</exception>
            /// <exception cref="InvalidDataException">Missing JPEG restart marker.</exception>
            public void ConsumeRestartMarker()
            {
                DiscardBits();
                while (_position < _data.Length && _data[_position] != 0xFF)
                {
                    _position++;
                }

                if (_position >= _data.Length)
                {
                    throw new InvalidDataException("Missing JPEG restart marker.");
                }

                while (_position < _data.Length && _data[_position] == 0xFF)
                {
                    _position++;
                }

                if (_position >= _data.Length)
                {
                    throw new InvalidDataException("Missing JPEG restart marker.");
                }

                byte marker = _data[_position++];
                if (marker < 0xD0 || marker > 0xD7)
                {
                    throw new InvalidDataException("Invalid JPEG restart marker.");
                }
            }

            /// <summary>
            /// Reads the entropy byte
            /// </summary>
            /// <exception cref="InvalidDataException">Unexpected JPEG marker inside entropy data.</exception>
            /// <exception cref="InvalidDataException">Unexpected end of JPEG data.</exception>
            /// <exception cref="InvalidDataException">Unexpected end of JPEG data.</exception>
            /// <returns>The int</returns>
            private int ReadEntropyByte()
            {
                if (_position >= _data.Length)
                {
                    throw new InvalidDataException("Unexpected end of JPEG data.");
                }

                byte value = _data[_position++];
                if (value != 0xFF)
                {
                    return value;
                }

                while (_position < _data.Length && _data[_position] == 0xFF)
                {
                    _position++;
                }

                if (_position >= _data.Length)
                {
                    throw new InvalidDataException("Unexpected end of JPEG data.");
                }

                byte next = _data[_position++];
                if (next == 0x00)
                {
                    return 0xFF;
                }

                throw new InvalidDataException("Unexpected JPEG marker inside entropy data.");
            }
        }

        /// <summary>
        ///     Decodes a baseline JPEG byte array into RGBA pixels.
        /// </summary>
        public static Image Decode(byte[] data)
        {
            if (data == null || data.Length < 4 || data[0] != 0xFF || data[1] != 0xD8)
            {
                throw new InvalidDataException("Not a valid JPEG image.");
            }

            byte[][] quantTables = new byte[4][];
            HuffmanTable[] dcTables = new HuffmanTable[4];
            HuffmanTable[] acTables = new HuffmanTable[4];
            List<Component> components = new List<Component>(3);
            int width = 0;
            int height = 0;
            int restartInterval = 0;
            HuffmanTable[] scanDc = null;
            HuffmanTable[] scanAc = null;
            Component[] scanComponents = null;
            int scanStart = -1;

            int position = 2;
            while (position + 1 < data.Length)
            {
                while (position < data.Length && data[position] != 0xFF)
                {
                    position++;
                }

                if (position >= data.Length)
                {
                    break;
                }

                while (position < data.Length && data[position] == 0xFF)
                {
                    position++;
                }

                if (position >= data.Length)
                {
                    break;
                }

                byte marker = data[position++];
                if (marker == 0xD9 || marker == 0xD8)
                {
                    continue;
                }

                if (marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7))
                {
                    continue;
                }

                if (position + 1 >= data.Length)
                {
                    break;
                }

                int length = ReadUInt16(data, position);
                if (length < 2 || position + length > data.Length)
                {
                    throw new InvalidDataException("Invalid JPEG segment length.");
                }

                int segment = position + 2;
                int segmentEnd = position + length;

                switch (marker)
                {
                    case 0xDB:
                        ReadQuantizationTables(data, segment, segmentEnd, quantTables);
                        break;
                    case 0xC4:
                        ReadHuffmanTables(data, segment, segmentEnd, dcTables, acTables);
                        break;
                    case 0xC0:
                    case 0xC1:
                        ReadFrame(data, segment, segmentEnd, components, out width, out height);
                        break;
                    case 0xC2:
                    case 0xC3:
                    case 0xC5:
                    case 0xC6:
                    case 0xC7:
                    case 0xC9:
                    case 0xCA:
                    case 0xCB:
                    case 0xCD:
                    case 0xCE:
                    case 0xCF:
                        throw new NotSupportedException("Progressive or lossless JPEG images are not supported. Re-save the photo as baseline JPEG.");
                    case 0xDD:
                        if (segment + 2 <= segmentEnd)
                        {
                            restartInterval = ReadUInt16(data, segment);
                        }

                        break;
                    case 0xDA:
                        ReadScan(data, segment, segmentEnd, components, dcTables, acTables, out scanComponents, out scanDc, out scanAc);
                        scanStart = segmentEnd;
                        break;
                    default:
                        break;
                }

                position = segmentEnd;
                if (scanStart >= 0)
                {
                    break;
                }
            }

            if (width <= 0 || height <= 0 || components.Count == 0 || scanStart < 0 || scanComponents == null)
            {
                throw new InvalidDataException("JPEG image is missing frame or scan data.");
            }

            int maxH = 1;
            int maxV = 1;
            for (int i = 0; i < components.Count; i++)
            {
                maxH = Math.Max(maxH, components[i].Horizontal);
                maxV = Math.Max(maxV, components[i].Vertical);
            }

            int mcuWidth = 8 * maxH;
            int mcuHeight = 8 * maxV;
            int mcusX = (width + mcuWidth - 1) / mcuWidth;
            int mcusY = (height + mcuHeight - 1) / mcuHeight;

            for (int i = 0; i < components.Count; i++)
            {
                Component component = components[i];
                component.PlaneWidth = mcusX * component.Horizontal * 8;
                component.PlaneHeight = mcusY * component.Vertical * 8;
                component.Plane = new byte[component.PlaneWidth * component.PlaneHeight];
                component.DcPrediction = 0;
            }

            BitReader reader = new BitReader(data, scanStart);
            int[] block = new int[64];
            byte[] blockPixels = new byte[64];
            int mcuCount = 0;
            for (int mcuY = 0; mcuY < mcusY; mcuY++)
            {
                for (int mcuX = 0; mcuX < mcusX; mcuX++)
                {
                    for (int s = 0; s < scanComponents.Length; s++)
                    {
                        Component component = scanComponents[s];
                        HuffmanTable dc = scanDc[s];
                        HuffmanTable ac = scanAc[s];
                        byte[] quant = quantTables[component.QuantTable] ?? throw new InvalidDataException("Missing JPEG quantization table.");
                        for (int blockY = 0; blockY < component.Vertical; blockY++)
                        {
                            for (int blockX = 0; blockX < component.Horizontal; blockX++)
                            {
                                DecodeBlock(reader, dc, ac, quant, component, block);
                                InverseDct(block, blockPixels);
                                int destX = ((mcuX * component.Horizontal) + blockX) * 8;
                                int destY = ((mcuY * component.Vertical) + blockY) * 8;
                                WriteBlock(component, blockPixels, destX, destY);
                            }
                        }
                    }

                    mcuCount++;
                    if (restartInterval > 0 && (mcuCount % restartInterval) == 0 && (mcuY < mcusY - 1 || mcuX < mcusX - 1))
                    {
                        reader.ConsumeRestartMarker();
                        for (int i = 0; i < scanComponents.Length; i++)
                        {
                            scanComponents[i].DcPrediction = 0;
                        }
                    }
                }
            }

            byte[] rgba = new byte[width * height * 4];
            Component yComp = components[0];
            Component cbComp = components.Count >= 3 ? components[1] : null;
            Component crComp = components.Count >= 3 ? components[2] : null;
            int yH = Math.Max(1, yComp.Horizontal);
            int yV = Math.Max(1, yComp.Vertical);
            int cbH = cbComp != null ? Math.Max(1, cbComp.Horizontal) : 1;
            int cbV = cbComp != null ? Math.Max(1, cbComp.Vertical) : 1;
            int crH = crComp != null ? Math.Max(1, crComp.Horizontal) : 1;
            int crV = crComp != null ? Math.Max(1, crComp.Vertical) : 1;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int yIndex = (y * yV / maxV) * yComp.PlaneWidth + (x * yH / maxH);
                    float yValue = yComp.Plane[yIndex];
                    int output = ((y * width) + x) * 4;
                    if (components.Count >= 3)
                    {
                        int cbIndex = (y * cbV / maxV) * cbComp.PlaneWidth + (x * cbH / maxH);
                        int crIndex = (y * crV / maxV) * crComp.PlaneWidth + (x * crH / maxH);
                        float cb = cbComp.Plane[cbIndex] - 128f;
                        float cr = crComp.Plane[crIndex] - 128f;
                        int r = ClampToByte(yValue + 1.402f * cr);
                        int g = ClampToByte(yValue - 0.344136f * cb - 0.714136f * cr);
                        int b = ClampToByte(yValue + 1.772f * cb);
                        rgba[output] = (byte) r;
                        rgba[output + 1] = (byte) g;
                        rgba[output + 2] = (byte) b;
                        rgba[output + 3] = 255;
                    }
                    else
                    {
                        byte gray = (byte) ClampToByte(yValue);
                        rgba[output] = gray;
                        rgba[output + 1] = gray;
                        rgba[output + 2] = gray;
                        rgba[output + 3] = 255;
                    }
                }
            }

            return Image.FromRgba(width, height, rgba);
        }

        /// <summary>
        /// Reads the quantization tables using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="start">The start</param>
        /// <param name="end">The end</param>
        /// <param name="tables">The tables</param>
        /// <exception cref="InvalidDataException">Invalid JPEG quantization precision.</exception>
        /// <exception cref="InvalidDataException">Invalid JPEG quantization table id.</exception>
        /// <exception cref="InvalidDataException">Truncated JPEG quantization table.</exception>
        /// <exception cref="InvalidDataException">Truncated JPEG quantization table.</exception>
        private static void ReadQuantizationTables(byte[] data, int start, int end, byte[][] tables)
        {
            int position = start;
            while (position < end)
            {
                int info = data[position++];
                int precision = info >> 4;
                int tableId = info & 0x0F;
                if (tableId > 3)
                {
                    throw new InvalidDataException("Invalid JPEG quantization table id.");
                }

                byte[] table = new byte[64];
                if (precision == 0)
                {
                    if (position + 64 > end)
                    {
                        throw new InvalidDataException("Truncated JPEG quantization table.");
                    }

                    Buffer.BlockCopy(data, position, table, 0, 64);
                    position += 64;
                }
                else if (precision == 1)
                {
                    if (position + 128 > end)
                    {
                        throw new InvalidDataException("Truncated JPEG quantization table.");
                    }

                    for (int i = 0; i < 64; i++)
                    {
                        table[i] = (byte) Math.Min(255, Math.Max(1, ReadUInt16(data, position + (i * 2))));
                    }

                    position += 128;
                }
                else
                {
                    throw new InvalidDataException("Invalid JPEG quantization precision.");
                }

                tables[tableId] = table;
            }
        }

        /// <summary>
        /// Reads the huffman tables using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="start">The start</param>
        /// <param name="end">The end</param>
        /// <param name="dcTables">The dc tables</param>
        /// <param name="acTables">The ac tables</param>
        /// <exception cref="InvalidDataException">Invalid JPEG Huffman table.</exception>
        /// <exception cref="InvalidDataException">Truncated JPEG Huffman table.</exception>
        private static void ReadHuffmanTables(byte[] data, int start, int end, HuffmanTable[] dcTables, HuffmanTable[] acTables)
        {
            int position = start;
            while (position < end)
            {
                int info = data[position++];
                int tableClass = info >> 4;
                int tableId = info & 0x0F;
                if (tableId > 3 || position + 16 > end)
                {
                    throw new InvalidDataException("Invalid JPEG Huffman table.");
                }

                ReadOnlySpan<byte> counts = data.AsSpan(position, 16);
                position += 16;
                int total = 0;
                for (int i = 0; i < 16; i++)
                {
                    total += counts[i];
                }

                if (position + total > end)
                {
                    throw new InvalidDataException("Truncated JPEG Huffman table.");
                }

                ReadOnlySpan<byte> values = data.AsSpan(position, total);
                position += total;
                HuffmanTable table = new HuffmanTable();
                table.Build(counts, values);
                if (tableClass == 0)
                {
                    dcTables[tableId] = table;
                }
                else
                {
                    acTables[tableId] = table;
                }
            }
        }

        /// <summary>
        /// Reads the frame using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="start">The start</param>
        /// <param name="end">The end</param>
        /// <param name="components">The components</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <exception cref="InvalidDataException">Invalid JPEG component count.</exception>
        /// <exception cref="InvalidDataException">Invalid JPEG sampling or quantization table.</exception>
        /// <exception cref="NotSupportedException">Only 8-bit JPEG images are supported.</exception>
        /// <exception cref="InvalidDataException">Truncated JPEG frame header.</exception>
        private static void ReadFrame(byte[] data, int start, int end, List<Component> components, out int width, out int height)
        {
            if (start + 6 > end)
            {
                throw new InvalidDataException("Truncated JPEG frame header.");
            }

            int precision = data[start];
            if (precision != 8)
            {
                throw new NotSupportedException("Only 8-bit JPEG images are supported.");
            }

            height = ReadUInt16(data, start + 1);
            width = ReadUInt16(data, start + 3);
            int count = data[start + 5];
            if (count < 1 || count > 4 || start + 6 + (count * 3) > end)
            {
                throw new InvalidDataException("Invalid JPEG component count.");
            }

            components.Clear();
            int position = start + 6;
            for (int i = 0; i < count; i++)
            {
                Component component = new Component
                {
                    Id = data[position],
                    Horizontal = data[position + 1] >> 4,
                    Vertical = data[position + 1] & 0x0F,
                    QuantTable = data[position + 2]
                };
                if (component.Horizontal < 1 || component.Horizontal > 4 ||
                    component.Vertical < 1 || component.Vertical > 4 || component.QuantTable > 3)
                {
                    throw new InvalidDataException("Invalid JPEG sampling or quantization table.");
                }

                components.Add(component);
                position += 3;
            }
        }

        /// <summary>
        /// Reads the scan using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="start">The start</param>
        /// <param name="end">The end</param>
        /// <param name="components">The components</param>
        /// <param name="dcTables">The dc tables</param>
        /// <param name="acTables">The ac tables</param>
        /// <param name="scanComponents">The scan components</param>
        /// <param name="scanDc">The scan dc</param>
        /// <param name="scanAc">The scan ac</param>
        /// <exception cref="InvalidDataException">Invalid JPEG scan component count.</exception>
        /// <exception cref="InvalidDataException">JPEG scan references a missing Huffman table.</exception>
        /// <exception cref="InvalidDataException">JPEG scan references an unknown component.</exception>
        /// <exception cref="NotSupportedException">Only baseline sequential JPEG scans are supported.</exception>
        /// <exception cref="InvalidDataException">Truncated JPEG scan header.</exception>
        private static void ReadScan(byte[] data, int start, int end, List<Component> components, HuffmanTable[] dcTables,
            HuffmanTable[] acTables, out Component[] scanComponents, out HuffmanTable[] scanDc, out HuffmanTable[] scanAc)
        {
            if (start >= end)
            {
                throw new InvalidDataException("Truncated JPEG scan header.");
            }

            int count = data[start];
            if (count < 1 || count > 4 || start + 1 + (count * 2) + 3 > end)
            {
                throw new InvalidDataException("Invalid JPEG scan component count.");
            }

            scanComponents = new Component[count];
            scanDc = new HuffmanTable[count];
            scanAc = new HuffmanTable[count];
            int position = start + 1;
            for (int i = 0; i < count; i++)
            {
                int id = data[position++];
                int tables = data[position++];
                Component component = null;
                for (int c = 0; c < components.Count; c++)
                {
                    if (components[c].Id == id)
                    {
                        component = components[c];
                        break;
                    }
                }

                if (component == null)
                {
                    throw new InvalidDataException("JPEG scan references an unknown component.");
                }

                int dcId = tables >> 4;
                int acId = tables & 0x0F;
                if (dcId > 3 || acId > 3 || dcTables[dcId] == null || acTables[acId] == null)
                {
                    throw new InvalidDataException("JPEG scan references a missing Huffman table.");
                }

                component.DcTable = dcTables[dcId];
                component.AcTable = acTables[acId];
                scanComponents[i] = component;
                scanDc[i] = component.DcTable;
                scanAc[i] = component.AcTable;
            }

            int spectralStart = data[position];
            int spectralEnd = data[position + 1];
            int successive = data[position + 2];
            if (spectralStart != 0 || spectralEnd != 63 || successive != 0)
            {
                throw new NotSupportedException("Only baseline sequential JPEG scans are supported.");
            }
        }

        /// <summary>
        /// Decodes the block using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <param name="dcTable">The dc table</param>
        /// <param name="acTable">The ac table</param>
        /// <param name="quant">The quant</param>
        /// <param name="component">The component</param>
        /// <param name="block">The block</param>
        /// <exception cref="InvalidDataException">Invalid JPEG DC coefficient.</exception>
        private static void DecodeBlock(BitReader reader, HuffmanTable dcTable, HuffmanTable acTable, byte[] quant, Component component, int[] block)
        {
            Array.Clear(block, 0, block.Length);
            int dcSize = reader.DecodeHuffman(dcTable);
            if (dcSize < 0 || dcSize > 15)
            {
                throw new InvalidDataException("Invalid JPEG DC coefficient.");
            }

            int dcValue = dcSize == 0 ? 0 : ReceiveExtend(reader, dcSize);
            component.DcPrediction += dcValue;
            block[0] = component.DcPrediction * quant[0];

            int k = 1;
            while (k < 64)
            {
                int rs = reader.DecodeHuffman(acTable);
                int run = rs >> 4;
                int size = rs & 0x0F;
                if (size == 0)
                {
                    if (run == 15)
                    {
                        k += 16;
                        continue;
                    }

                    break;
                }

                k += run;
                if (k >= 64)
                {
                    break;
                }

                int acValue = ReceiveExtend(reader, size);
                block[ZigZag[k]] = acValue * quant[k];
                k++;
            }
        }

        /// <summary>
        /// Receives the extend using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <param name="size">The size</param>
        /// <returns>The value</returns>
        private static int ReceiveExtend(BitReader reader, int size)
        {
            int value = reader.ReadBits(size);
            if (value < (1 << (size - 1)))
            {
                value -= (1 << size) - 1;
            }

            return value;
        }

        /// <summary>
        /// Inverses the dct using the specified block
        /// </summary>
        /// <param name="block">The block</param>
        /// <param name="output">The output</param>
        private static void InverseDct(int[] block, byte[] output)
        {
            float[] temp = new float[64];
            for (int row = 0; row < 8; row++)
            {
                int rowOffset = row * 8;
                for (int x = 0; x < 8; x++)
                {
                    float sum = 0f;
                    for (int u = 0; u < 8; u++)
                    {
                        sum += block[rowOffset + u] * IdctCos[x, u];
                    }

                    temp[rowOffset + x] = sum;
                }
            }

            for (int x = 0; x < 8; x++)
            {
                for (int y = 0; y < 8; y++)
                {
                    float sum = 0f;
                    for (int v = 0; v < 8; v++)
                    {
                        sum += temp[v * 8 + x] * IdctCos[y, v];
                    }

                    output[y * 8 + x] = (byte) ClampToByte(sum + 128f);
                }
            }
        }

        /// <summary>
        /// Writes the block using the specified component
        /// </summary>
        /// <param name="component">The component</param>
        /// <param name="pixels">The pixels</param>
        /// <param name="destX">The dest</param>
        /// <param name="destY">The dest</param>
        private static void WriteBlock(Component component, byte[] pixels, int destX, int destY)
        {
            for (int y = 0; y < 8; y++)
            {
                int py = destY + y;
                if (py < 0 || py >= component.PlaneHeight)
                {
                    continue;
                }

                int rowOffset = py * component.PlaneWidth;
                for (int x = 0; x < 8; x++)
                {
                    int px = destX + x;
                    if (px >= 0 && px < component.PlaneWidth)
                    {
                        component.Plane[rowOffset + px] = pixels[y * 8 + x];
                    }
                }
            }
        }

        /// <summary>
        /// Clamps the to byte using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The int</returns>
        private static int ClampToByte(float value)
        {
            int rounded = (int) (value + 0.5f);
            if (rounded < 0)
            {
                return 0;
            }

            return rounded > 255 ? 255 : rounded;
        }

        /// <summary>
        /// Reads the u int 16 using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="offset">The offset</param>
        /// <returns>The int</returns>
        private static int ReadUInt16(byte[] data, int offset)
        {
            return (data[offset] << 8) | data[offset + 1];
        }
    }
}
