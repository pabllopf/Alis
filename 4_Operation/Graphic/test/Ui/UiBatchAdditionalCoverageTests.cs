using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Branch coverage for UiBatch command validation, translator hook and transforms.
    /// </summary>
    public class UiBatchAdditionalCoverageTests
    {
        /// <summary>Verifies rectangle, outline and line commands reject degenerate or transparent inputs.</summary>
        [Fact]
        public void RectOutlineAndLine_RejectInvalidArguments()
        {
            UiBatch batch = new UiBatch();
            batch.Rect(0f, 0f, 0f, 10f, Color.White);
            batch.Rect(0f, 0f, 10f, -1f, Color.White);
            batch.Rect(0f, 0f, 10f, 10f, Color.Transparent);
            batch.Line(0f, 0f, 10f, 10f, 0f, Color.White);
            batch.Line(0f, 0f, 10f, 10f, 2f, Color.Transparent);
            batch.Outline(0f, 0f, 0f, 10f, 1f, Color.White);
            batch.Outline(0f, 0f, 10f, 10f, 0f, Color.White);
            Assert.Equal(0, batch.Count);

            batch.Panel(1f, 2f, 100f, 50f, Color.White, Color.Black, 2f);
            Assert.Equal(5, batch.Rects.Count);
            Assert.Equal(100f, batch.Rects[0].Width);
            Assert.Equal(2f, batch.Rects[1].Height);
            Assert.True(batch.Rects[2].Y > batch.Rects[0].Y);

            batch.Line(1f, 2f, 3f, 4f, 5f, Color.Red);
            Assert.Single(batch.Lines);
            Assert.Equal(5f, batch.Lines[0].Thickness);
        }

        /// <summary>Verifies text commands validate inputs and apply the static localization hook safely.</summary>
        [Fact]
        public void Text_ValidationAndTranslatorHook_BehaveDeterministically()
        {
            UiBatch batch = new UiBatch();
            Func<string, string> previous = UiBatch.TextTranslator;
            try
            {
                UiBatch.TextTranslator = null;
                batch.Text(null, 0f, 0f, Color.White);
                batch.Text(string.Empty, 0f, 0f, Color.White);
                batch.Text("hidden", 0f, 0f, Color.Transparent);
                batch.Text("scaled", 0f, 0f, Color.White, 0f);
                Assert.Equal(0, batch.Count);

                UiBatch.TextTranslator = text => "[" + text + "]";
                batch.Text("hello", 5f, 6f, Color.Green, 2f, UiTextAlign.Right, false);
                Assert.Single(batch.Texts);
                Assert.Equal("[hello]", batch.Texts[0].Text);
                Assert.Equal(2f, batch.Texts[0].Scale);
                Assert.Equal(UiTextAlign.Right, batch.Texts[0].Align);
                Assert.False(batch.Texts[0].Shadow);

                UiBatch.TextTranslator = _ => string.Empty;
                batch.Text("removed", 0f, 0f, Color.White);
                Assert.Single(batch.Texts);
            }
            finally
            {
                UiBatch.TextTranslator = previous;
            }
        }

        /// <summary>Verifies image commands validate dimensions, tint and source rectangles, clamping overflow and negatives.</summary>
        [Fact]
        public void ImageCommands_ValidateAndClampSourceRectangles()
        {
            byte[] pixels = new byte[16 * 8 * 4];
            Image image = Image.FromRgba(16, 8, pixels);
            UiBatch batch = new UiBatch();
            batch.Image(null, 0f, 0f, 10f, 10f);
            batch.Image(image, 0f, 0f, 0f, 10f);
            batch.Image(image, 0f, 0f, 10f, 10f, Color.Transparent);
            batch.BackgroundImage(image, 0f, 0f, 10f, 10f, new Color(0, 0, 0, 0));
            Assert.Equal(0, batch.Count);

            batch.BackgroundImage(image, 1f, 2f, 16f, 8f);
            Assert.Single(batch.Images);
            Assert.True(batch.Images[0].Background);
            Assert.Equal(0f, batch.Images[0].SourceX);
            Assert.Equal(16f, batch.Images[0].SourceWidth);
            Assert.Equal(8f, batch.Images[0].SourceHeight);

            batch.Image(image, 2f, 3f, 10f, 5f, Color.White, 30f);
            Assert.False(batch.Images[1].Background);
            Assert.Equal(30f, batch.Images[1].RotationDegrees);

            batch.ImageRegion(image, 0f, 0f, 16f, 8f, -4f, -2f, 100f, 100f);
            UiImage clamped = batch.Images[2];
            Assert.Equal(0f, clamped.SourceX);
            Assert.Equal(0f, clamped.SourceY);
            Assert.Equal(16f, clamped.SourceWidth);
            Assert.Equal(8f, clamped.SourceHeight);

            batch.ImageRegion(image, 0f, 0f, 16f, 8f, 16f, 0f, 4f, 4f);
            batch.ImageRegion(image, 0f, 0f, 16f, 8f, 0f, 8f, 4f, 4f);
            batch.ImageRegion(image, 0f, 0f, 16f, 8f, 2f, 2f, 0f, -3f);
            Assert.Equal(4, batch.Images.Count);
            UiImage defaults = batch.Images[3];
            Assert.Equal(2f, defaults.SourceX);
            Assert.Equal(2f, defaults.SourceY);
            Assert.Equal(14f, defaults.SourceWidth);
            Assert.Equal(6f, defaults.SourceHeight);
        }

        /// <summary>Verifies transformed commands scale all geometry, text and image metadata consistently.</summary>
        [Fact]
        public void Transform_ScalesAndTranslatesAllCommandTypes()
        {
            byte[] pixels = new byte[8 * 4 * 4];
            Image image = Image.FromRgba(8, 4, pixels);
            UiBatch batch = new UiBatch();
            batch.Rect(10f, 20f, 30f, 40f, Color.White);
            batch.Line(1f, 2f, 3f, 4f, 2f, Color.Red);
            batch.Text("A", 5f, 6f, Color.Green, 1.5f, UiTextAlign.Center, true);
            batch.ImageRegion(image, 7f, 8f, 9f, 10f, 1f, 2f, 3f, 4f, Color.White, 45f);

            batch.Transform(0f, 100f, 200f);
            Assert.Equal(10f, batch.Rects[0].X);
            Assert.Equal(5f, batch.Texts[0].X);
            batch.Scale(1f);
            Assert.Equal(10f, batch.Rects[0].X);

            batch.Transform(2f, 1f, -1f);
            UiRect rect = batch.Rects[0];
            Assert.Equal(21f, rect.X);
            Assert.Equal(39f, rect.Y);
            Assert.Equal(60f, rect.Width);
            Assert.Equal(80f, rect.Height);
            UiLine line = batch.Lines[0];
            Assert.Equal(3f, line.X1);
            Assert.Equal(3f, line.Y1);
            Assert.Equal(7f, line.X2);
            Assert.Equal(7f, line.Y2);
            Assert.Equal(4f, line.Thickness);
            UiText text = batch.Texts[0];
            Assert.Equal(11f, text.X);
            Assert.Equal(11f, text.Y);
            Assert.Equal(3f, text.Scale);
            UiImage img = batch.Images[0];
            Assert.Equal(15f, img.X);
            Assert.Equal(15f, img.Y);
            Assert.Equal(18f, img.Width);
            Assert.Equal(20f, img.Height);
            Assert.Equal(1f, img.SourceX);
            Assert.Equal(45f, img.RotationDegrees);
            Assert.Equal(image, img.Image);

            batch.Clear();
            Assert.Equal(0, batch.Count);
            Assert.Empty(batch.Rects);
            Assert.Empty(batch.Lines);
            Assert.Empty(batch.Texts);
            Assert.Empty(batch.Images);
        }

        /// <summary>Verifies the simple image constructor copies default source rectangle and zero rotation.</summary>
        [Fact]
        public void UiImage_SimpleConstructor_CopiesImageDimensions()
        {
            byte[] pixels = new byte[12 * 6 * 4];
            Image image = Image.FromRgba(12, 6, pixels);
            UiImage command = new UiImage(image, 1f, 2f, 24f, 12f, Color.White, false);
            Assert.Equal(image, command.Image);
            Assert.Equal(0f, command.SourceX);
            Assert.Equal(0f, command.SourceY);
            Assert.Equal(12f, command.SourceWidth);
            Assert.Equal(6f, command.SourceHeight);
            Assert.Equal(0f, command.RotationDegrees);
            Assert.False(command.Background);

            UiImage nullImage = new UiImage(null, 0f, 0f, 0f, 0f, Color.Transparent, true);
            Assert.Null(nullImage.Image);
            Assert.Equal(0f, nullImage.SourceWidth);
            Assert.Equal(0f, nullImage.SourceHeight);
            Assert.True(nullImage.Background);
        }
    }
}
