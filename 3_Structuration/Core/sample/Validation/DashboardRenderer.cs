using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Backends;
using Alis.Core.Sample.Validation;

namespace Alis.Core.Sample.Validation
{
    /// <summary>
    ///     Renders a headless software-framebuffer summary of the validation report and writes it as a BMP file.
    /// </summary>
    internal static class DashboardRenderer
    {
        /// <summary>
        ///     Renders a dashboard image for the supplied report.
        /// </summary>
        /// <param name="report">Validation report to visualize.</param>
        /// <param name="modules">Modules that were part of the run.</param>
        /// <param name="width">Image width in pixels.</param>
        /// <param name="height">Image height in pixels.</param>
        /// <returns>The rendered framebuffer.</returns>
        internal static SoftwareFramebuffer Render(ValidationReport report, IReadOnlyList<ValidationModule> modules,
            int width = 960, int height = 540)
        {
            SoftwareFramebuffer framebuffer = new SoftwareFramebuffer(width, height);
            DrawBackdrop(framebuffer, width, height);
            DrawHeader(framebuffer, width, height);
            DrawModules(framebuffer, report, modules, width, height);
            DrawFooter(framebuffer, report, width, height);
            framebuffer.ApplyColorGrading(1.04f, 1.06f, 1.04f, 1f, 0.28f);
            return framebuffer;
        }

        /// <summary>
        ///     Renders the dashboard and writes it as a 32-bit BGRA BMP file.
        /// </summary>
        internal static string Export(string filePath, ValidationReport report, IReadOnlyList<ValidationModule> modules,
            int width = 960, int height = 540)
        {
            SoftwareFramebuffer framebuffer = Render(report, modules, width, height);
            WriteBmp(filePath, framebuffer);
            return filePath;
        }

        /// <summary>
        /// Draws the backdrop using the specified framebuffer
        /// </summary>
        /// <param name="framebuffer">The framebuffer</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        private static void DrawBackdrop(SoftwareFramebuffer framebuffer, int width, int height)
        {
            for (int y = 0; y < height; y++)
            {
                float t = y / (float) Math.Max(1, height - 1);
                Vector4F color = new Vector4F(
                    0.045f + 0.05f * t,
                    0.07f + 0.04f * t,
                    0.13f + 0.08f * (1f - t),
                    1f);
                framebuffer.FillRect(0, y, width, 1, color);
            }

            framebuffer.FillRect(0, 0, 6, height, new Vector4F(1f, 0.78f, 0.3f, 1f));
            framebuffer.FillRect(width - 6, 0, 6, height, new Vector4F(1f, 0.78f, 0.3f, 1f));
            framebuffer.FillRect(0, 0, width, 4, new Vector4F(1f, 0.78f, 0.3f, 1f));
            framebuffer.FillRect(0, height - 4, width, 4, new Vector4F(1f, 0.78f, 0.3f, 1f));

            for (int i = 0; i < 70; i++)
            {
                int x = (i * 137 + 41) % Math.Max(1, width - 20) + 10;
                int y = (i * 89 + 17) % Math.Max(1, height - 20) + 10;
                float alpha = 0.08f + (i % 5) * 0.025f;
                framebuffer.FillCircle(x, y, 1f + (i % 3), new Vector4F(0.7f, 0.82f, 1f, alpha));
            }
        }

        /// <summary>
        /// Draws the header using the specified framebuffer
        /// </summary>
        /// <param name="framebuffer">The framebuffer</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        private static void DrawHeader(SoftwareFramebuffer framebuffer, int width, int height)
        {
            framebuffer.FillRect(18, 18, width - 36, 98, new Vector4F(0.07f, 0.11f, 0.2f, 0.92f));
            framebuffer.FillRect(18, 18, width - 36, 2, new Vector4F(0.55f, 0.7f, 0.95f, 1f));
            framebuffer.FillRect(18, 114, width - 36, 2, new Vector4F(0.55f, 0.7f, 0.95f, 1f));

            try
            {
                Image logo = Image.LoadImageFromResources("logo.bmp");
                SoftwareTexture texture = SoftwareTexture.FromImage(logo);
                framebuffer.DrawSprite(texture, new Vector2F(78f, 67f), new Vector2F(74f, 74f), -6f,
                    new Vector4F(1f, 1f, 1f, 1f), false, false, GraphicsTextureFilter.Linear);
            }
            catch (Exception)
            {
                framebuffer.FillCircle(78f, 67f, 28f, new Vector4F(0.2f, 0.5f, 0.9f, 1f));
            }

            try
            {
                Image tile = Image.LoadImageFromResources("tile000.bmp");
                SoftwareTexture sprite = SoftwareTexture.FromImage(tile);
                framebuffer.DrawSprite(sprite, new Vector2F(138f, 66f), new Vector2F(30f, 60f), 0f,
                    new Vector4F(1f, 1f, 1f, 1f), false, false, GraphicsTextureFilter.Nearest);
                framebuffer.DrawSprite(sprite, new Vector2F(width - 84f, 66f), new Vector2F(30f, 60f), 0f,
                    new Vector4F(0.65f, 0.85f, 1f, 1f), true, false, GraphicsTextureFilter.Nearest);
            }
            catch (Exception)
            {
                // Decorative header sprites are optional if assets are unavailable.
            }

            framebuffer.FillRect(176, 38, width - 360, 10, new Vector4F(0.25f, 0.4f, 0.68f, 1f));
            framebuffer.FillRect(176, 58, Math.Max(80, width - 460), 8, new Vector4F(0.2f, 0.32f, 0.55f, 1f));
            framebuffer.FillRect(176, 76, Math.Max(120, width - 560), 8, new Vector4F(0.55f, 0.68f, 0.9f, 1f));
            framebuffer.FillRect(176, 94, Math.Max(60, width - 700), 6, new Vector4F(0.25f, 0.85f, 0.65f, 1f));
        }

        /// <summary>
        /// Draws the modules using the specified framebuffer
        /// </summary>
        /// <param name="framebuffer">The framebuffer</param>
        /// <param name="report">The report</param>
        /// <param name="modules">The modules</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        private static void DrawModules(SoftwareFramebuffer framebuffer, ValidationReport report,
            IReadOnlyList<ValidationModule> modules, int width, int height)
        {
            int columns = modules.Count <= 4 ? Math.Max(1, modules.Count) : 4;
            int rows = Math.Max(1, (modules.Count + columns - 1) / columns);
            float areaX = 24f;
            float areaY = 128f;
            float areaWidth = width - 48f;
            float areaHeight = height - 128f - 60f;
            float gap = 12f;
            float tileWidth = (areaWidth - gap * (columns - 1)) / columns;
            float tileHeight = (areaHeight - gap * (rows - 1)) / rows;

            for (int i = 0; i < modules.Count; i++)
            {
                ValidationModule module = modules[i];
                int passed = 0;
                int total = 0;
                for (int r = 0; r < report.Results.Count; r++)
                {
                    ValidationCheckResult result = report.Results[r];
                    if (!ReferenceEquals(result.Module, module))
                    {
                        continue;
                    }

                    total++;
                    if (result.Passed)
                    {
                        passed++;
                    }
                }

                bool modulePassed = total > 0 && passed == total;
                int column = i % columns;
                int row = i / columns;
                float x = areaX + column * (tileWidth + gap);
                float y = areaY + row * (tileHeight + gap);
                Vector4F baseColor = modulePassed
                    ? new Vector4F(0.09f, 0.22f, 0.22f, 1f)
                    : new Vector4F(0.26f, 0.11f, 0.12f, 1f);
                Vector4F borderColor = modulePassed
                    ? new Vector4F(0.25f, 0.82f, 0.62f, 1f)
                    : new Vector4F(0.95f, 0.38f, 0.36f, 1f);

                framebuffer.FillRect(x, y, tileWidth, tileHeight, baseColor);
                framebuffer.FillRect(x, y, tileWidth, 3f, borderColor);
                framebuffer.FillRect(x, y + tileHeight - 3f, tileWidth, 3f, borderColor);
                framebuffer.FillRect(x, y, 3f, tileHeight, borderColor);
                framebuffer.FillRect(x + tileWidth - 3f, y, 3f, tileHeight, borderColor);

                framebuffer.FillCircle(x + 26f, y + 28f, 11f, borderColor);
                framebuffer.FillCircle(x + 26f, y + 28f, 5f, new Vector4F(0.04f, 0.07f, 0.12f, 1f));

                int barCount = Math.Max(1, total);
                float barArea = tileWidth - 30f;
                float barX = x + 15f;
                float barY = y + 58f;
                for (int c = 0; c < barCount; c++)
                {
                    bool checkPassed = c < passed;
                    float barWidth = barArea / barCount;
                    framebuffer.FillRect(barX + c * barWidth, barY, Math.Max(2f, barWidth - 2f), 12f,
                        checkPassed ? new Vector4F(0.3f, 0.86f, 0.62f, 1f) : new Vector4F(0.93f, 0.34f, 0.32f, 1f));
                }

                framebuffer.FillRect(barX, barY + 28f, barArea * (passed / (float) barCount), 10f,
                    modulePassed ? new Vector4F(0.36f, 0.9f, 0.7f, 1f) : new Vector4F(0.7f, 0.3f, 0.3f, 1f));
                framebuffer.FillRect(barX, barY + 28f, barArea, 2f, new Vector4F(0.25f, 0.36f, 0.55f, 1f));
            }
        }

        /// <summary>
        /// Draws the footer using the specified framebuffer
        /// </summary>
        /// <param name="framebuffer">The framebuffer</param>
        /// <param name="report">The report</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        private static void DrawFooter(SoftwareFramebuffer framebuffer, ValidationReport report, int width, int height)
        {
            float total = Math.Max(1, report.TotalChecks);
            float ratio = report.PassedChecks / total;
            float x = 24f;
            float y = height - 44f;
            float barWidth = width - 48f;
            framebuffer.FillRect(x, y, barWidth, 18f, new Vector4F(0.08f, 0.12f, 0.22f, 1f));
            framebuffer.FillRect(x, y, barWidth * ratio, 18f,
                report.Passed ? new Vector4F(0.25f, 0.82f, 0.58f, 1f) : new Vector4F(0.9f, 0.36f, 0.32f, 1f));
            framebuffer.FillRect(x, y + 20f, barWidth, 2f, new Vector4F(0.55f, 0.7f, 0.95f, 1f));
        }

        /// <summary>
        ///     Writes a framebuffer as an uncompressed 32-bit BGRA Windows BMP file.
        /// </summary>
        internal static void WriteBmp(string filePath, SoftwareFramebuffer framebuffer)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("BMP output path cannot be empty.", nameof(filePath));
            }

            string directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            int pixelBytes = framebuffer.Width * framebuffer.Height * 4;
            using FileStream stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
            using BinaryWriter writer = new BinaryWriter(stream, Encoding.ASCII, false);
            writer.Write((byte) 'B');
            writer.Write((byte) 'M');
            writer.Write(54 + pixelBytes);
            writer.Write(0);
            writer.Write(54);
            writer.Write(40);
            writer.Write(framebuffer.Width);
            writer.Write(framebuffer.Height);
            writer.Write((short) 1);
            writer.Write((short) 32);
            writer.Write(0);
            writer.Write(pixelBytes);
            writer.Write(2835);
            writer.Write(2835);
            writer.Write(0);
            writer.Write(0);

            byte[] pixels = framebuffer.Pixels;
            int rowBytes = framebuffer.Width * 4;
            for (int y = framebuffer.Height - 1; y >= 0; y--)
            {
                int rowOffset = y * rowBytes;
                for (int x = 0; x < framebuffer.Width; x++)
                {
                    int index = rowOffset + x * 4;
                    writer.Write(pixels[index + 2]);
                    writer.Write(pixels[index + 1]);
                    writer.Write(pixels[index]);
                    writer.Write(pixels[index + 3]);
                }
            }
        }
    }
}
