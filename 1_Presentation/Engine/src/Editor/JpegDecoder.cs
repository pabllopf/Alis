using System;
using System.Collections.Generic;
using System.IO;
using Alis.Core.Graphic;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Baseline JPEG decoder implemented with the BCL so photo assets can be previewed
    ///     on every platform without native imaging dependencies.
    /// </summary>
    internal static class JpegDecoder
    {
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

        private static readonly float[,] IdctCos = CreateIdctTable();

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

        private sealed class HuffmanTable
        {
            public readonly int[] MinCode = new int[17];
            public readonly int[] MaxCode = new int[17];
            public readonly int[] ValPtr = new int[17];
            public byte[] Values = Array.Empty<byte>();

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

        private sealed class Component
        {
            public int Id;
            public int Horizontal;
            public int Vertical;
            public int QuantTable;
            public HuffmanTable DcTable;
            public HuffmanTable AcTable;
            public int DcPrediction;
            public byte[] Plane;
            public int PlaneWidth;
            public int PlaneHeight;
        }

        private sealed class BitReader
        {
            private readonly byte[] _data;
            private int _position;
            private int _bitBuffer;
            private int _bitCount;

            public BitReader(byte[] data, int position)
            {
                _data = data;
                _position = position;
            }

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

            public int ReadBits(int count)
            {
                int value = 0;
                for (int i = 0; i < count; i++)
                {
                    value = (value << 1) | ReadBit();
                }

                return value;
            }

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

            public void DiscardBits()
            {
                _bitCount = 0;
            }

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
                        table[i] = (byte) Math.Clamp(ReadUInt16(data, position + (i * 2)) >> 4, 1, 255);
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

        private static int ReceiveExtend(BitReader reader, int size)
        {
            int value = reader.ReadBits(size);
            if (value < (1 << (size - 1)))
            {
                value -= (1 << size) - 1;
            }

            return value;
        }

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

        private static int ClampToByte(float value)
        {
            int rounded = (int) (value + 0.5f);
            if (rounded < 0)
            {
                return 0;
            }

            return rounded > 255 ? 255 : rounded;
        }

        private static int ReadUInt16(byte[] data, int offset)
        {
            return (data[offset] << 8) | data[offset + 1];
        }
    }
}
