using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Core.Graphic.Backends
{
    /// <summary>Packed 8-bit RGBA pixel.</summary>
    public struct Rgba32 : IEquatable<Rgba32>
    {
        /// <summary>Initializes a pixel.</summary>
        public Rgba32(byte r, byte g, byte b, byte a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        /// <summary>Gets or sets the red channel.</summary>
        public byte R { get; set; }

        /// <summary>Gets or sets the green channel.</summary>
        public byte G { get; set; }

        /// <summary>Gets or sets the blue channel.</summary>
        public byte B { get; set; }

        /// <summary>Gets or sets the alpha channel.</summary>
        public byte A { get; set; }

        /// <summary>Converts a normalized RGBA vector to an 8-bit pixel.</summary>
        public static Rgba32 FromVector(Vector4F color)
        {
            return new Rgba32(
                ToByte(color.X),
                ToByte(color.Y),
                ToByte(color.Z),
                ToByte(color.W));
        }

        /// <inheritdoc />
        public override string ToString() => "RGBA(" + R + "," + G + "," + B + "," + A + ")";

        /// <summary>Converts this pixel to normalized RGBA floats.</summary>
        public Vector4F ToVector() => new Vector4F(R / 255f, G / 255f, B / 255f, A / 255f);

        /// <inheritdoc />
        public bool Equals(Rgba32 other) => R == other.R && G == other.G && B == other.B && A == other.A;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is Rgba32 other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => (R << 24) | (G << 16) | (B << 8) | A;

        /// <summary>Compares two pixels for equality.</summary>
        public static bool operator ==(Rgba32 left, Rgba32 right) => left.Equals(right);

        /// <summary>Compares two pixels for inequality.</summary>
        public static bool operator !=(Rgba32 left, Rgba32 right) => !left.Equals(right);

        /// <summary>
        /// Returns the byte using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The byte</returns>
        private static byte ToByte(float value)
        {
            float clamped = value;
            if (clamped < 0f)
            {
                clamped = 0f;
            }
            else if (clamped > 1f)
            {
                clamped = 1f;
            }

            return (byte)Math.Round(clamped * 255f);
        }
    }

    /// <summary>CPU texture used by the managed software 2D renderer.</summary>
    public sealed class SoftwareTexture
    {
        /// <summary>Initializes a texture from an RGBA byte buffer.</summary>
        public SoftwareTexture(int width, int height, byte[] rgba)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "Texture dimensions must be positive.");
            }

            if (rgba == null || rgba.Length < width * height * 4)
            {
                throw new ArgumentException("Texture RGBA buffer is smaller than width * height * 4.", nameof(rgba));
            }

            Width = width;
            Height = height;
            Pixels = new byte[width * height * 4];
            Array.Copy(rgba, Pixels, Pixels.Length);
        }

        /// <summary>Gets the texture width in pixels.</summary>
        public int Width { get; }

        /// <summary>Gets the texture height in pixels.</summary>
        public int Height { get; }

        /// <summary>Gets the tightly packed RGBA pixel buffer.</summary>
        public byte[] Pixels { get; }

        /// <summary>Creates a solid color texture.</summary>
        public static SoftwareTexture Solid(int width, int height, Vector4F color)
        {
            Rgba32 pixel = Rgba32.FromVector(color);
            byte[] data = new byte[width * height * 4];
            for (int i = 0; i < data.Length; i += 4)
            {
                data[i] = pixel.R;
                data[i + 1] = pixel.G;
                data[i + 2] = pixel.B;
                data[i + 3] = pixel.A;
            }

            return new SoftwareTexture(width, height, data);
        }

        /// <summary>Creates a software texture from an <see cref="Image" />.</summary>
        public static SoftwareTexture FromImage(Image image)
        {
            if (image == null)
            {
                throw new ArgumentNullException(nameof(image));
            }

            return new SoftwareTexture(image.Width, image.Height, image.Data);
        }

        /// <summary>Reads a pixel at the given integer coordinate.</summary>
        public Rgba32 GetPixel(int x, int y)
        {
            int index = (y * Width + x) * 4;
            return new Rgba32(Pixels[index], Pixels[index + 1], Pixels[index + 2], Pixels[index + 3]);
        }
    }

    /// <summary>
    ///     Deterministic managed 2D software framebuffer implementing clear, clipping, alpha blending,
    ///     flat primitives and textured/rotated sprite quads using only C# and BCL math.
    /// </summary>
    public sealed class SoftwareFramebuffer
    {
        /// <summary>Hard maximum supported dimension to keep allocation bounded on 32-bit hosts.</summary>
        public const int MaxDimension = 4096;

        /// <summary>
        /// The pixels
        /// </summary>
        private byte[] _pixels;

        /// <summary>Initializes an RGBA framebuffer of the given size.</summary>
        public SoftwareFramebuffer(int width, int height)
        {
            ValidateDimensions(width, height);
            Width = width;
            Height = height;
            _pixels = new byte[checked(width * height * 4)];
        }

        /// <summary>Gets the framebuffer width in pixels.</summary>
        public int Width { get; private set; }

        /// <summary>Gets the framebuffer height in pixels.</summary>
        public int Height { get; private set; }

        /// <summary>Gets the tightly packed RGBA pixel buffer.</summary>
        public byte[] Pixels => _pixels;

        /// <summary>Gets the number of primitives drawn since creation.</summary>
        public int DrawCalls { get; private set; }

        /// <summary>Gets the number of pixels written by primitives since creation.</summary>
        public long PixelsWritten { get; private set; }

        /// <summary>Resizes the framebuffer, allocating a fresh transparent buffer.</summary>
        public void Resize(int width, int height)
        {
            ValidateDimensions(width, height);
            if (width == Width && height == Height)
            {
                return;
            }

            byte[] buffer = new byte[checked(width * height * 4)];
            Width = width;
            Height = height;
            _pixels = buffer;
        }

        /// <summary>Clears the entire framebuffer to the supplied RGBA color without blending.</summary>
        public void Clear(Vector4F color)
        {
            Rgba32 pixel = Rgba32.FromVector(color);
            for (int i = 0; i < _pixels.Length; i += 4)
            {
                _pixels[i] = pixel.R;
                _pixels[i + 1] = pixel.G;
                _pixels[i + 2] = pixel.B;
                _pixels[i + 3] = pixel.A;
            }
        }

        /// <summary>Gets a pixel as packed 8-bit RGBA.</summary>
        public Rgba32 GetPixel(int x, int y)
        {
            ValidateCoordinate(x, y);
            int index = (y * Width + x) * 4;
            return new Rgba32(_pixels[index], _pixels[index + 1], _pixels[index + 2], _pixels[index + 3]);
        }

        /// <summary>Reads the pixel at a coordinate or returns transparent black when out of bounds.</summary>
        public Rgba32 SamplePixel(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
            {
                return new Rgba32(0, 0, 0, 0);
            }

            return GetPixel(x, y);
        }

        /// <summary>Blends one source-over pixel at an integer coordinate with clipping.</summary>
        public void BlendPixel(int x, int y, Rgba32 source)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height || source.A == 0)
            {
                return;
            }

            int index = (y * Width + x) * 4;
            if (source.A == 255)
            {
                _pixels[index] = source.R;
                _pixels[index + 1] = source.G;
                _pixels[index + 2] = source.B;
                _pixels[index + 3] = 255;
                PixelsWritten++;
                return;
            }

            float sa = source.A / 255f;
            float da = _pixels[index + 3] / 255f;
            float outAlpha = sa + da * (1f - sa);
            if (outAlpha <= 0.00001f)
            {
                _pixels[index] = 0;
                _pixels[index + 1] = 0;
                _pixels[index + 2] = 0;
                _pixels[index + 3] = 0;
                PixelsWritten++;
                return;
            }

            _pixels[index] = BlendChannel(source.R, _pixels[index], sa, da, outAlpha);
            _pixels[index + 1] = BlendChannel(source.G, _pixels[index + 1], sa, da, outAlpha);
            _pixels[index + 2] = BlendChannel(source.B, _pixels[index + 2], sa, da, outAlpha);
            _pixels[index + 3] = (byte)Math.Round(outAlpha * 255f);
            PixelsWritten++;
        }

        /// <summary>Fills an axis-aligned rectangle clipped to the framebuffer.</summary>
        public void FillRect(float x, float y, float width, float height, Vector4F color)
        {
            if (width <= 0f || height <= 0f)
            {
                return;
            }

            Rgba32 pixel = Rgba32.FromVector(color);
            int minX = (int)Math.Floor(x);
            int minY = (int)Math.Floor(y);
            int maxX = (int)Math.Ceiling(x + width) - 1;
            int maxY = (int)Math.Ceiling(y + height) - 1;
            if (maxX < 0 || maxY < 0 || minX >= Width || minY >= Height)
            {
                return;
            }

            int clipMinX = Math.Max(0, minX);
            int clipMinY = Math.Max(0, minY);
            int clipMaxX = Math.Min(Width - 1, maxX);
            int clipMaxY = Math.Min(Height - 1, maxY);
            DrawCalls++;
            for (int py = clipMinY; py <= clipMaxY; py++)
            {
                for (int px = clipMinX; px <= clipMaxX; px++)
                {
                    BlendPixel(px, py, pixel);
                }
            }
        }

        /// <summary>Fills a circle clipped to the framebuffer with a deterministic 1-pixel edge test.</summary>
        public void FillCircle(float centerX, float centerY, float radius, Vector4F color)
        {
            if (radius <= 0f)
            {
                return;
            }

            Rgba32 pixel = Rgba32.FromVector(color);
            int minX = Math.Max(0, (int)Math.Floor(centerX - radius));
            int maxX = Math.Min(Width - 1, (int)Math.Ceiling(centerX + radius));
            int minY = Math.Max(0, (int)Math.Floor(centerY - radius));
            int maxY = Math.Min(Height - 1, (int)Math.Ceiling(centerY + radius));
            if (minX > maxX || minY > maxY)
            {
                return;
            }

            float radiusSquared = radius * radius;
            DrawCalls++;
            for (int py = minY; py <= maxY; py++)
            {
                float dy = py + 0.5f - centerY;
                for (int px = minX; px <= maxX; px++)
                {
                    float dx = px + 0.5f - centerX;
                    if (dx * dx + dy * dy <= radiusSquared)
                    {
                        BlendPixel(px, py, pixel);
                    }
                }
            }
        }

        /// <summary>Fills a rotated rectangle centered at the supplied world/screen point.</summary>
        public void FillRotatedRect(Vector2F center, Vector2F size, float rotationDegrees, Vector4F color)
        {
            if (size.X <= 0f || size.Y <= 0f)
            {
                return;
            }

            float radians = rotationDegrees * ((float)Math.PI / 180f);
            float cos = (float)Math.Cos(radians);
            float sin = (float)Math.Sin(radians);
            float halfW = size.X * 0.5f;
            float halfH = size.Y * 0.5f;
            float extentX = Math.Abs(cos) * halfW + Math.Abs(sin) * halfH;
            float extentY = Math.Abs(sin) * halfW + Math.Abs(cos) * halfH;
            int minX = Math.Max(0, (int)Math.Floor(center.X - extentX));
            int maxX = Math.Min(Width - 1, (int)Math.Ceiling(center.X + extentX));
            int minY = Math.Max(0, (int)Math.Floor(center.Y - extentY));
            int maxY = Math.Min(Height - 1, (int)Math.Ceiling(center.Y + extentY));
            if (minX > maxX || minY > maxY)
            {
                return;
            }

            Rgba32 pixel = Rgba32.FromVector(color);
            DrawCalls++;
            for (int py = minY; py <= maxY; py++)
            {
                float dy = py + 0.5f - center.Y;
                for (int px = minX; px <= maxX; px++)
                {
                    float dx = px + 0.5f - center.X;
                    float localX = dx * cos + dy * sin;
                    float localY = -dx * sin + dy * cos;
                    if (Math.Abs(localX) <= halfW && Math.Abs(localY) <= halfH)
                    {
                        BlendPixel(px, py, pixel);
                    }
                }
            }
        }

        /// <summary>
        ///     Applies brightness, contrast, saturation, gamma and optional vignette to every pixel
        ///     in-place. The identity values leave the buffer untouched.
        /// </summary>
        public void ApplyColorGrading(float brightness, float contrast, float saturation, float gamma, float vignette)
        {
            if (float.IsNaN(brightness) || float.IsNaN(contrast) || float.IsNaN(saturation) ||
                float.IsNaN(gamma) || float.IsNaN(vignette))
            {
                return;
            }

            if (Math.Abs(brightness - 1f) < 0.0001f && Math.Abs(contrast - 1f) < 0.0001f &&
                Math.Abs(saturation - 1f) < 0.0001f && Math.Abs(gamma - 1f) < 0.0001f &&
                vignette <= 0.0001f)
            {
                return;
            }

            float safeGamma = Math.Max(0.01f, gamma);
            float invGamma = 1f / safeGamma;
            float widthScale = Width > 1 ? 2f / (Width - 1) : 0f;
            float heightScale = Height > 1 ? 2f / (Height - 1) : 0f;
            for (int y = 0; y < Height; y++)
            {
                float ny = y * heightScale - 1f;
                int row = y * Width * 4;
                for (int x = 0; x < Width; x++)
                {
                    int index = row + x * 4;
                    float r = _pixels[index] / 255f;
                    float g = _pixels[index + 1] / 255f;
                    float b = _pixels[index + 2] / 255f;
                    r *= brightness;
                    g *= brightness;
                    b *= brightness;
                    r = (r - 0.5f) * contrast + 0.5f;
                    g = (g - 0.5f) * contrast + 0.5f;
                    b = (b - 0.5f) * contrast + 0.5f;
                    float luma = 0.2126f * r + 0.7152f * g + 0.0722f * b;
                    r = luma + (r - luma) * saturation;
                    g = luma + (g - luma) * saturation;
                    b = luma + (b - luma) * saturation;
                    r = Clamp01(r);
                    g = Clamp01(g);
                    b = Clamp01(b);
                    if (Math.Abs(gamma - 1f) > 0.0001f)
                    {
                        r = (float)Math.Pow(r, invGamma);
                        g = (float)Math.Pow(g, invGamma);
                        b = (float)Math.Pow(b, invGamma);
                    }

                    if (vignette > 0.0001f)
                    {
                        float nx = x * widthScale - 1f;
                        float distanceSquared = (nx * nx + ny * ny) * 0.5f;
                        float shade = 1f - vignette * Clamp01(distanceSquared);
                        r *= shade;
                        g *= shade;
                        b *= shade;
                    }

                    _pixels[index] = ToByte(r);
                    _pixels[index + 1] = ToByte(g);
                    _pixels[index + 2] = ToByte(b);
                }
            }
        }

        /// <summary>
        ///     Draws a textured sprite with tint, flip, rotation and nearest-neighbor sampling, clipped to the viewport.
        /// </summary>
        public void DrawSprite(SoftwareTexture texture, Vector2F center, Vector2F size, float rotationDegrees,
            Vector4F tint, bool flipX = false, bool flipY = false,
            GraphicsTextureFilter filter = GraphicsTextureFilter.Nearest)
        {
            if (texture == null)
            {
                throw new ArgumentNullException(nameof(texture));
            }

            if (size.X <= 0f || size.Y <= 0f)
            {
                return;
            }

            float radians = rotationDegrees * ((float)Math.PI / 180f);
            float cos = (float)Math.Cos(radians);
            float sin = (float)Math.Sin(radians);
            float halfW = size.X * 0.5f;
            float halfH = size.Y * 0.5f;
            float extentX = Math.Abs(cos) * halfW + Math.Abs(sin) * halfH;
            float extentY = Math.Abs(sin) * halfW + Math.Abs(cos) * halfH;
            int minX = Math.Max(0, (int)Math.Floor(center.X - extentX));
            int maxX = Math.Min(Width - 1, (int)Math.Ceiling(center.X + extentX));
            int minY = Math.Max(0, (int)Math.Floor(center.Y - extentY));
            int maxY = Math.Min(Height - 1, (int)Math.Ceiling(center.Y + extentY));
            if (minX > maxX || minY > maxY)
            {
                return;
            }

            SpriteDrawState state = new SpriteDrawState
            {
                Center = center,
                Size = size,
                Cos = cos,
                Sin = sin,
                FlipX = flipX,
                FlipY = flipY,
                Filter = filter,
                TintR = Clamp01(tint.X),
                TintG = Clamp01(tint.Y),
                TintB = Clamp01(tint.Z),
                TintA = Clamp01(tint.W)
            };
            DrawCalls++;
            for (int py = minY; py <= maxY; py++)
            {
                for (int px = minX; px <= maxX; px++)
                {
                    DrawSpritePixel(texture, px, py, ref state);
                }
            }
        }

        /// <summary>Draws one clipped, tinted sprite sample at a pixel coordinate.</summary>
        private void DrawSpritePixel(SoftwareTexture texture, int px, int py, ref SpriteDrawState state)
        {
            float halfW = state.Size.X * 0.5f;
            float halfH = state.Size.Y * 0.5f;
            float dx = px + 0.5f - state.Center.X;
            float dy = py + 0.5f - state.Center.Y;
            float localX = dx * state.Cos + dy * state.Sin;
            float localY = (-dx * state.Sin) + (dy * state.Cos);
            if (Math.Abs(localX) > halfW || Math.Abs(localY) > halfH)
            {
                return;
            }

            float u = (localX / state.Size.X) + 0.5f;
            float v = (localY / state.Size.Y) + 0.5f;
            if (state.FlipX)
            {
                u = 1f - u;
            }

            if (state.FlipY)
            {
                v = 1f - v;
            }

            Rgba32 texel = SampleSpriteTexel(texture, u, v, state.Filter);
            Rgba32 source = new Rgba32(
                (byte)Math.Round(texel.R * state.TintR),
                (byte)Math.Round(texel.G * state.TintG),
                (byte)Math.Round(texel.B * state.TintB),
                (byte)Math.Round(texel.A * state.TintA));
            BlendPixel(px, py, source);
        }

        /// <summary>Per-sprite values reused by pixel sampling and blending.</summary>
        private struct SpriteDrawState
        {
            /// <summary>Gets or sets the sprite center.</summary>
            public Vector2F Center;

            /// <summary>Gets or sets the sprite size.</summary>
            public Vector2F Size;

            /// <summary>Gets or sets the rotation cosine.</summary>
            public float Cos;

            /// <summary>Gets or sets the rotation sine.</summary>
            public float Sin;

            /// <summary>Gets or sets whether horizontal flipping is enabled.</summary>
            public bool FlipX;

            /// <summary>Gets or sets whether vertical flipping is enabled.</summary>
            public bool FlipY;

            /// <summary>Gets or sets the texture filter.</summary>
            public GraphicsTextureFilter Filter;

            /// <summary>Gets or sets the red tint multiplier.</summary>
            public float TintR;

            /// <summary>Gets or sets the green tint multiplier.</summary>
            public float TintG;

            /// <summary>Gets or sets the blue tint multiplier.</summary>
            public float TintB;

            /// <summary>Gets or sets the alpha tint multiplier.</summary>
            public float TintA;
        }

        /// <summary>Samples a sprite texture with nearest or bilinear filtering.</summary>
        private static Rgba32 SampleSpriteTexel(SoftwareTexture texture, float u, float v,
            GraphicsTextureFilter filter)
        {
            if (filter == GraphicsTextureFilter.Nearest)
            {
                int tx = (int)(Clamp01(u) * texture.Width);
                int ty = (int)(Clamp01(v) * texture.Height);
                tx = Math.Min(tx, texture.Width - 1);
                ty = Math.Min(ty, texture.Height - 1);
                return texture.GetPixel(tx, ty);
            }

            return SampleBilinear(texture, Clamp01(u), Clamp01(v));
        }

        /// <summary>Draws a line as a rotated filled quad between two screen points.</summary>
        public void DrawLine(Vector2F from, Vector2F to, float thickness, Vector4F color)
        {
            float dx = to.X - from.X;
            float dy = to.Y - from.Y;
            float length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length <= 0.0001f || thickness <= 0f)
            {
                return;
            }

            Vector2F center = new Vector2F((from.X + to.X) * 0.5f, (from.Y + to.Y) * 0.5f);
            float angle = (float)(Math.Atan2(dy, dx) * (180.0 / Math.PI));
            FillRotatedRect(center, new Vector2F(length, thickness), angle, color);
        }

        /// <summary>
        /// Samples the bilinear using the specified texture
        /// </summary>
        /// <param name="texture">The texture</param>
        /// <param name="u">The </param>
        /// <param name="v">The </param>
        /// <returns>The rgba 32</returns>
        private static Rgba32 SampleBilinear(SoftwareTexture texture, float u, float v)
        {
            float fx = u * texture.Width - 0.5f;
            float fy = v * texture.Height - 0.5f;
            int x0 = (int)Math.Floor(fx);
            int y0 = (int)Math.Floor(fy);
            float tx = fx - x0;
            float ty = fy - y0;
            int x1 = Math.Min(texture.Width - 1, Math.Max(0, x0 + 1));
            int y1 = Math.Min(texture.Height - 1, Math.Max(0, y0 + 1));
            x0 = Math.Min(texture.Width - 1, Math.Max(0, x0));
            y0 = Math.Min(texture.Height - 1, Math.Max(0, y0));
            Rgba32 p00 = texture.GetPixel(x0, y0);
            Rgba32 p10 = texture.GetPixel(x1, y0);
            Rgba32 p01 = texture.GetPixel(x0, y1);
            Rgba32 p11 = texture.GetPixel(x1, y1);
            return new Rgba32(
                BlendBilinear(p00.R, p10.R, p01.R, p11.R, tx, ty),
                BlendBilinear(p00.G, p10.G, p01.G, p11.G, tx, ty),
                BlendBilinear(p00.B, p10.B, p01.B, p11.B, tx, ty),
                BlendBilinear(p00.A, p10.A, p01.A, p11.A, tx, ty));
        }

        /// <summary>
        /// Blends the bilinear using the specified c 00
        /// </summary>
        /// <param name="c00">The 00</param>
        /// <param name="c10">The 10</param>
        /// <param name="c01">The 01</param>
        /// <param name="c11">The 11</param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <returns>The byte</returns>
        private static byte BlendBilinear(byte c00, byte c10, byte c01, byte c11, float tx, float ty)
        {
            float top = c00 + (c10 - c00) * tx;
            float bottom = c01 + (c11 - c01) * tx;
            return ToByte((top + (bottom - top) * ty) / 255f);
        }

        /// <summary>
        /// Returns the byte using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The byte</returns>
        private static byte ToByte(float value) => (byte)Math.Round(Clamp01(value) * 255f);

        /// <summary>
        /// Blends the channel using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        /// <param name="destination">The destination</param>
        /// <param name="sa">The sa</param>
        /// <param name="da">The da</param>
        /// <param name="outAlpha">The out alpha</param>
        /// <returns>The byte</returns>
        private static byte BlendChannel(byte source, byte destination, float sa, float da, float outAlpha)
        {
            float value = (source / 255f * sa + destination / 255f * da * (1f - sa)) / outAlpha;
            return (byte)Math.Round(Clamp01(value) * 255f);
        }

        /// <summary>
        /// Clamps the 01 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        private static float Clamp01(float value)
        {
            if (value < 0f)
            {
                return 0f;
            }

            return value > 1f ? 1f : value;
        }

        /// <summary>
        /// Validates the dimensions using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        private static void ValidateDimensions(int width, int height)
        {
            if (width <= 0 || height <= 0 || width > MaxDimension || height > MaxDimension)
            {
                throw new ArgumentOutOfRangeException(nameof(width),
                    "Framebuffer dimensions must be between 1 and " + MaxDimension + ".");
            }
        }

        /// <summary>
        /// Validates the coordinate using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <exception cref="ArgumentOutOfRangeException">Pixel coordinate is outside the framebuffer.</exception>
        private void ValidateCoordinate(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
            {
                throw new ArgumentOutOfRangeException(nameof(x), "Pixel coordinate is outside the framebuffer.");
            }
        }
    }
}
