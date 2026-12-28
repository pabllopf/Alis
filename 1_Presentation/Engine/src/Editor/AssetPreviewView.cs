using System;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;

using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Shared asset preview panels rendered by the dedicated Preview, Audio Player and Video Player windows.
    /// </summary>
    public sealed class AssetPreviewView
    {
        /// <summary>
        /// The show checker
        /// </summary>
        private bool _showChecker = true;
        /// <summary>
        /// The show sprite grid
        /// </summary>
        private bool _showSpriteGrid = true;
        /// <summary>
        /// The image zoom
        /// </summary>
        private float _imageZoom = 1f;

        /// <summary>
        ///     Initializes a view over the space work's shared asset preview controller.
        /// </summary>
        public AssetPreviewView(SpaceWork spaceWork)
        {
            SpaceWork = spaceWork;
        }

        /// <summary>Gets the owning space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>
        /// Gets the value of the preview
        /// </summary>
        private AssetPreviewController Preview => SpaceWork?.AssetPreview;

        /// <summary>
        ///     Renders the image/sprite preview panel or a helpful placeholder.
        /// </summary>
        public void RenderImagePanel()
        {
            AssetPreviewController preview = Preview;
            if (preview == null || preview.Kind != AssetPreviewKind.Image)
            {
                RenderPlaceholder(EditorIconKind.Camera, Loc.T("Preview"),
                    Loc.T("Select an image or sprite sheet in Assets to preview it here. Double-click opens this window."));
                return;
            }

            RenderHeader(preview);
            RenderError(preview);
            RenderImagePreview(preview);
        }

        /// <summary>
        ///     Renders the audio preview panel or a helpful placeholder.
        /// </summary>
        public void RenderAudioPanel()
        {
            AssetPreviewController preview = Preview;
            if (preview == null || preview.Kind != AssetPreviewKind.Audio)
            {
                RenderPlaceholder(EditorIconKind.Audio, Loc.T("Audio Player"),
                    Loc.T("Select an audio asset in Assets or double-click it to play it here."));
                return;
            }

            RenderHeader(preview);
            RenderError(preview);
            RenderAudioPreview(preview);
        }

        /// <summary>
        ///     Renders the video preview panel or a helpful placeholder.
        /// </summary>
        public void RenderVideoPanel()
        {
            AssetPreviewController preview = Preview;
            if (preview == null || preview.Kind != AssetPreviewKind.Video)
            {
                RenderPlaceholder(EditorIconKind.Video, Loc.T("Video Player"),
                    Loc.T("Select a video in Assets or double-click it to play it here."));
                return;
            }

            RenderHeader(preview);
            RenderError(preview);
            RenderVideoPreview(preview);
        }

        /// <summary>
        /// Renders the placeholder using the specified icon
        /// </summary>
        /// <param name="icon">The icon</param>
        /// <param name="title">The title</param>
        /// <param name="message">The message</param>
        private void RenderPlaceholder(EditorIconKind icon, string title, string message)
        {
            ImGui.Spacing();
            Vector2F cursor = ImGui.GetCursorScreenPos();
            float width = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            Vector2F iconMin = new Vector2F(cursor.X + ((width - 56f) * 0.5f), cursor.Y + 12f);
            Vector2F iconMax = new Vector2F(iconMin.X + 56f, iconMin.Y + 56f);
            EditorIcons.Draw(drawList, icon, iconMin, iconMax, ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.TextMuted, 0.8f)));
            ImGui.Dummy(new Vector2F(2f, 92f));
            EditorUi.DrawTextCentered(drawList, title, new Vector2F(cursor.X, cursor.Y + 62f),
                new Vector2F(cursor.X + width, cursor.Y + 84f), ImGui.GetColorU32(EditorTheme.TextSecondary));
            ImGui.TextWrapped(message);
        }

        /// <summary>
        /// Renders the error using the specified preview
        /// </summary>
        /// <param name="preview">The preview</param>
        private static void RenderError(AssetPreviewController preview)
        {
            if (string.IsNullOrEmpty(preview.Error))
            {
                return;
            }

            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
            ImGui.TextWrapped(preview.Error);
            ImGui.PopStyleColor();
        }

        /// <summary>
        /// Renders the header using the specified preview
        /// </summary>
        /// <param name="preview">The preview</param>
        private static void RenderHeader(AssetPreviewController preview)
        {
            EditorIconKind kind = preview.Kind == AssetPreviewKind.Image
                ? EditorIcons.ForPath(preview.RelativePath)
                : preview.Kind == AssetPreviewKind.Audio ? EditorIconKind.Audio : EditorIconKind.Video;
            Vector2F cursor = ImGui.GetCursorScreenPos();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            Vector2F iconMin = new Vector2F(cursor.X + 1f, cursor.Y + 2f);
            Vector2F iconMax = new Vector2F(cursor.X + 25f, cursor.Y + 26f);
            EditorIcons.Draw(drawList, kind, iconMin, iconMax);
            ImGui.Dummy(new Vector2F(2f, 28f));
            float headerWidth = MathF.Max(40f, ImGui.GetContentRegionAvail().X - 4f);
            string name = Path.GetFileName(preview.RelativePath);
            EditorUi.DrawTextEllipsized(drawList, name, new Vector2F(cursor.X + 30f, cursor.Y + 1f), headerWidth,
                ImGui.GetColorU32(EditorTheme.TextPrimary));
            string typeLine = preview.Kind == AssetPreviewKind.Audio ? Loc.T("Audio") : preview.Kind == AssetPreviewKind.Video ? Loc.T("Video") : Loc.T("Image");
            EditorUi.DrawTextEllipsized(drawList, typeLine + "  ·  " + preview.RelativePath.Replace('\\', '/'),
                new Vector2F(cursor.X + 30f, cursor.Y + 15f), headerWidth,
                ImGui.GetColorU32(EditorTheme.TextMuted));
            if (!string.IsNullOrEmpty(preview.Format))
            {
                string formatLine = preview.Format;
                if (preview.DurationSeconds > 0.01 && preview.HasTransport)
                {
                    formatLine += "  ·  " + FormatTime(preview.DurationSeconds);
                }

                ImGui.TextDisabled(formatLine);
            }

            ImGui.Separator();
        }

        /// <summary>
        /// Renders the image preview using the specified preview
        /// </summary>
        /// <param name="preview">The preview</param>
        private void RenderImagePreview(AssetPreviewController preview)
        {
            float width = MathF.Max(160f, ImGui.GetContentRegionAvail().X);
            float remainingHeight = ImGui.GetContentRegionAvail().Y;
            float height = Math.Clamp(width * 0.68f, 110f, MathF.Max(110f, MathF.Min(520f, remainingHeight - 110f)));
            Vector2F viewportMin = ImGui.GetCursorScreenPos();
            Vector2F viewportMax = new Vector2F(viewportMin.X + width, viewportMin.Y + height);
            ImGui.InvisibleButton("##imagePreviewViewport", new Vector2F(width, height));
            viewportMin = ImGui.GetItemRectMin();
            viewportMax = ImGui.GetItemRectMax();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(viewportMin, viewportMax, ImGui.GetColorU32(EditorTheme.Canvas), 4f);
            if (_showChecker)
            {
                DrawCheckerboard(drawList, viewportMin, viewportMax, 10f, true);
            }

            if (preview.ImageTexture != IntPtr.Zero && preview.ImageWidth > 0 && preview.ImageHeight > 0)
            {
                drawList.PushClipRect(viewportMin, viewportMax, true);
                float availW = MathF.Max(1f, viewportMax.X - viewportMin.X - 12f);
                float availH = MathF.Max(1f, viewportMax.Y - viewportMin.Y - 12f);
                float fit = MathF.Min(availW / preview.ImageWidth, availH / preview.ImageHeight);
                float scale = fit * Math.Clamp(_imageZoom, 0.25f, 8f);
                float drawW = preview.ImageWidth * scale;
                float drawH = preview.ImageHeight * scale;
                Vector2F center = new Vector2F((viewportMin.X + viewportMax.X) * 0.5f, (viewportMin.Y + viewportMax.Y) * 0.5f);
                Vector2F imageMin = new Vector2F(center.X - (drawW * 0.5f), center.Y - (drawH * 0.5f));
                Vector2F imageMax = new Vector2F(center.X + (drawW * 0.5f), center.Y + (drawH * 0.5f));
                DrawPreviewTexture(drawList, preview.ImageTexture, imageMin, imageMax);
                if (preview.IsSpriteSheet && _showSpriteGrid && preview.SpriteColumns > 0 && preview.SpriteRows > 0)
                {
                    int totalFrames = preview.SpriteColumns * preview.SpriteRows;
                    if (totalFrames > 0 && (preview.SpriteFrame < 0 || preview.SpriteFrame >= totalFrames))
                    {
                        preview.SpriteFrame = 0;
                    }

                    uint gridColor = ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.TextPrimary, 0.62f));
                    for (int c = 1; c < preview.SpriteColumns; c++)
                    {
                        float x = imageMin.X + (drawW * c / preview.SpriteColumns);
                        drawList.AddLine(new Vector2F(x, imageMin.Y), new Vector2F(x, imageMax.Y), gridColor, 1f);
                    }

                    for (int r = 1; r < preview.SpriteRows; r++)
                    {
                        float y = imageMin.Y + (drawH * r / preview.SpriteRows);
                        drawList.AddLine(new Vector2F(imageMin.X, y), new Vector2F(imageMax.X, y), gridColor, 1f);
                    }

                    int frame = Math.Clamp(preview.SpriteFrame, 0, Math.Max(0, totalFrames - 1));
                    int frameCol = frame % preview.SpriteColumns;
                    int frameRow = frame / preview.SpriteColumns;
                    float cellW = drawW / preview.SpriteColumns;
                    float cellH = drawH / preview.SpriteRows;
                    Vector2F cellMin = new Vector2F(imageMin.X + (frameCol * cellW), imageMin.Y + (frameRow * cellH));
                    Vector2F cellMax = new Vector2F(cellMin.X + cellW, cellMin.Y + cellH);
                    drawList.AddRect(cellMin, cellMax, ImGui.GetColorU32(EditorTheme.Warning), 0f, ImDrawFlags.None, 2f);
                }

                drawList.AddRect(imageMin, imageMax, ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.BorderStrong, 0.9f)));
                drawList.PopClipRect();
            }

            ImGui.TextDisabled(Loc.F("{0} x {1} px  ·  Zoom {2:0}%", preview.ImageWidth, preview.ImageHeight, _imageZoom * 100f));
            if (EditorIcons.Button("imageZoomOut", EditorIconKind.ZoomOut, Loc.T("Zoom out")))
            {
                _imageZoom = MathF.Max(0.25f, _imageZoom / 1.25f);
            }

            ImGui.SameLine();
            if (EditorIcons.Button("imageZoomIn", EditorIconKind.ZoomIn, Loc.T("Zoom in")))
            {
                _imageZoom = MathF.Min(8f, _imageZoom * 1.25f);
            }

            ImGui.SameLine();
            if (EditorIcons.Button("imageFit", EditorIconKind.Fit, Loc.T("Fit to panel")))
            {
                _imageZoom = 1f;
            }

            ImGui.SameLine();
            if (EditorIcons.Button("imageChecker", EditorIconKind.Checker, Loc.T("Toggle transparency checkerboard"), _showChecker))
            {
                _showChecker = !_showChecker;
            }

            ImGui.SameLine();
            if (EditorIcons.Button("imageGrid", EditorIconKind.Grid, Loc.T("Toggle sprite-sheet grid"), _showSpriteGrid))
            {
                _showSpriteGrid = !_showSpriteGrid;
            }

            if (preview.IsSpriteSheet)
            {
                EditorUi.Section(Loc.T("Sprite Sheet"));
                int columns = Math.Max(1, preview.SpriteColumns);
                int rows = Math.Max(1, preview.SpriteRows);
                ImGui.SetNextItemWidth(90f);
                if (ImGui.DragInt(Loc.T("Columns") + "##spriteCols", ref columns, 0.15f, 1, 32))
                {
                    preview.SpriteColumns = Math.Max(1, columns);
                }

                ImGui.SameLine();
                ImGui.SetNextItemWidth(90f);
                if (ImGui.DragInt(Loc.T("Rows") + "##spriteRows", ref rows, 0.15f, 1, 32))
                {
                    preview.SpriteRows = Math.Max(1, rows);
                }

                int total = Math.Max(1, preview.SpriteColumns * preview.SpriteRows);
                int frame = Math.Clamp(preview.SpriteFrame, 0, total - 1);
                if (EditorIcons.Button("spritePrev", EditorIconKind.Previous, Loc.T("Previous frame")))
                {
                    frame = (frame - 1 + total) % total;
                    preview.SpriteFrame = frame;
                }

                ImGui.SameLine();
                if (EditorIcons.Button("spriteNext", EditorIconKind.Next, Loc.T("Next frame")))
                {
                    frame = (frame + 1) % total;
                    preview.SpriteFrame = frame;
                }

                ImGui.SameLine();
                ImGui.SetNextItemWidth(100f);
                if (ImGui.DragInt(Loc.T("Frame") + "##spriteFrame", ref frame, 0.1f, 0, total - 1))
                {
                    preview.SpriteFrame = Math.Clamp(frame, 0, total - 1);
                }

                ImGui.SameLine();
                ImGui.TextDisabled($"{(preview.SpriteFrame % total) + 1}/{total}");
            }

            ImGui.Separator();
            if (ImGui.Button(Loc.T("Assign Texture to Selection")))
            {
                AssignImageAsset(preview);
            }

            ImGui.TextDisabled(Loc.T("The texture is applied to the selected scene object."));
        }

        /// <summary>
        /// Renders the audio preview using the specified preview
        /// </summary>
        /// <param name="preview">The preview</param>
        private void RenderAudioPreview(AssetPreviewController preview)
        {
            float width = MathF.Max(160f, ImGui.GetContentRegionAvail().X);
            float remainingHeight = ImGui.GetContentRegionAvail().Y;
            float height = Math.Clamp(width * 0.24f, 90f, MathF.Max(90f, MathF.Min(220f, remainingHeight - 90f)));
            Vector2F min = ImGui.GetCursorScreenPos();
            Vector2F max = new Vector2F(min.X + width, min.Y + height);
            bool visualizerClicked = ImGui.InvisibleButton("##audioVisualizer", new Vector2F(width, height));
            if (visualizerClicked)
            {
                preview.TogglePlayPause();
            }

            min = ImGui.GetItemRectMin();
            max = ImGui.GetItemRectMax();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.Canvas), 5f);
            drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.BorderStrong, 0.9f)), 5f);

            double duration = preview.DurationSeconds;
            double position = duration > 0.0 ? Math.Clamp(preview.PositionSeconds / duration, 0.0, 1.0) : 0.0;
            int bars = Math.Max(14, (int) (width / 9f));
            float padding = 10f;
            float usableW = MathF.Max(20f, width - (padding * 2f));
            float barStep = usableW / bars;
            int seed = 17;
            string relative = preview.RelativePath ?? string.Empty;
            for (int i = 0; i < relative.Length; i++)
            {
                seed = ((seed * 31) + relative[i]) & 0x7FFFFFFF;
            }

            for (int i = 0; i < bars; i++)
            {
                float normalized = (i + 0.5f) / bars;
                int value = ((seed >> ((i * 5) % 24)) ^ (i * 73)) & 0xFF;
                float wave = 0.18f + (value / 255f) * 0.62f;
                float barHeight = wave * (height - 26f);
                float x = min.X + padding + (i * barStep);
                float y0 = min.Y + height - 12f;
                uint barColor = ImGui.GetColorU32(normalized <= position
                    ? EditorTheme.WithAlpha(EditorTheme.Success, 0.95f)
                    : EditorTheme.WithAlpha(EditorTheme.SurfacePressed, 0.85f));
                drawList.AddRectFilled(new Vector2F(x, y0 - barHeight), new Vector2F(x + MathF.Max(2f, barStep - 2f), y0), barColor, 1f);
            }

            Vector2F playIconMin = new Vector2F((min.X + max.X) * 0.5f - 20f, min.Y + (height * 0.5f) - 26f);
            Vector2F playIconMax = new Vector2F(playIconMin.X + 40f, playIconMin.Y + 40f);
            drawList.AddCircleFilled(new Vector2F((playIconMin.X + playIconMax.X) * 0.5f, (playIconMin.Y + playIconMax.Y) * 0.5f), 23f,
                ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Background, 0.78f)));
            EditorIcons.Draw(drawList, preview.IsPlaying ? EditorIconKind.Pause : EditorIconKind.Audio, playIconMin, playIconMax,
                ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.TextPrimary, 0.95f)));

            RenderTransport(preview, false);
            ImGui.Separator();
            if (ImGui.Button(Loc.T("Assign Audio to Selection")))
            {
                AssignAudioAsset(preview);
            }

            ImGui.TextDisabled(Loc.T("Double-click an asset in Assets to play it here."));
        }

        /// <summary>
        /// Renders the video preview using the specified preview
        /// </summary>
        /// <param name="preview">The preview</param>
        private void RenderVideoPreview(AssetPreviewController preview)
        {
            float width = MathF.Max(180f, ImGui.GetContentRegionAvail().X);
            float remainingHeight = ImGui.GetContentRegionAvail().Y;
            float height = Math.Clamp(width * 0.56f, 110f, MathF.Max(110f, MathF.Min(460f, remainingHeight - 110f)));
            Vector2F min = ImGui.GetCursorScreenPos();
            Vector2F max = new Vector2F(min.X + width, min.Y + height);
            bool toggle = ImGui.InvisibleButton("##videoViewport", new Vector2F(width, height));
            min = ImGui.GetItemRectMin();
            max = ImGui.GetItemRectMax();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.Background), 5f);

            if (preview.VideoTexture != IntPtr.Zero && preview.VideoWidth > 0 && preview.VideoHeight > 0)
            {
                drawList.PushClipRect(min, max, true);
                Vector2F innerMin = new Vector2F(min.X + 4f, min.Y + 4f);
                Vector2F innerMax = new Vector2F(max.X - 4f, max.Y - 4f);
                FitTexture(drawList, preview.VideoTexture, innerMin, innerMax);
                drawList.PopClipRect();
            }
            else
            {
                Vector2F iconMin = new Vector2F((min.X + max.X) * 0.5f - 28f, (min.Y + max.Y) * 0.5f - 34f);
                Vector2F iconMax = new Vector2F(iconMin.X + 56f, iconMin.Y + 56f);
                EditorIcons.Draw(drawList, EditorIconKind.Video, iconMin, iconMax,
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.TextMuted, 0.85f)));
                EditorUi.DrawTextCentered(drawList, string.IsNullOrEmpty(preview.Error) ? Loc.T("Loading video...") : Loc.T("Preview unavailable"),
                    new Vector2F(min.X + 8f, max.Y - 34f), new Vector2F(max.X - 8f, max.Y - 10f),
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.TextMuted, 0.9f)));
            }

            drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.BorderStrong, 0.9f)), 5f);
            if (toggle)
            {
                preview.TogglePlayPause();
            }

            RenderTransport(preview, true);
            ImGui.TextDisabled(Loc.T("Video is decoded inside the editor; no external player is opened."));
        }

        /// <summary>
        /// Renders the transport using the specified preview
        /// </summary>
        /// <param name="preview">The preview</param>
        /// <param name="video">The video</param>
        private static void RenderTransport(AssetPreviewController preview, bool video)
        {
            string idPrefix = video ? "video" : "audio";
            if (EditorIcons.Button(idPrefix + "PlayPause", preview.IsPlaying ? EditorIconKind.Pause : EditorIconKind.Play,
                    preview.IsPlaying ? Loc.T("Pause") : Loc.T("Play")))
            {
                preview.TogglePlayPause();
            }

            ImGui.SameLine();
            if (EditorIcons.Button(idPrefix + "Stop", EditorIconKind.Stop, Loc.T("Stop")))
            {
                preview.Stop();
            }

            ImGui.SameLine();
            if (EditorIcons.Button(idPrefix + "Loop", EditorIconKind.Loop, Loc.T("Loop playback"), preview.Loop, true, 28f))
            {
                preview.SetLoop(!preview.Loop);
            }

            ImGui.SameLine();
            if (EditorIcons.Button(idPrefix + "Mute", preview.Muted ? EditorIconKind.Mute : EditorIconKind.Volume,
                    preview.Muted ? Loc.T("Unmute") : Loc.T("Mute"), preview.Muted))
            {
                preview.SetMuted(!preview.Muted);
            }

            ImGui.SameLine();
            float volumePercent = preview.Volume * 100f;
            float avail = ImGui.GetContentRegionAvail().X;
            ImGui.SetNextItemWidth(MathF.Max(48f, MathF.Min(130f, avail - 4f)));
            if (ImGui.SliderFloat(("##" + idPrefix + "Volume"), ref volumePercent, 0f, 100f, "%.0f%%"))
            {
                preview.SetVolume(volumePercent / 100f);
            }

            double duration = preview.DurationSeconds;
            double position = preview.PositionSeconds;
            if (preview.CanSeek && duration > 0.001)
            {
                float seekValue = (float) Math.Clamp(position, 0.0, duration);
                ImGui.SetNextItemWidth(MathF.Max(80f, ImGui.GetContentRegionAvail().X));
                if (ImGui.SliderFloat(("##" + idPrefix + "Seek"), ref seekValue, 0f, (float) duration, "%.1f s"))
                {
                    preview.Seek(seekValue);
                }
            }
            else
            {
                float progress = duration > 0.001 ? (float) Math.Clamp(position / duration, 0.0, 1.0) : 0f;
                ImGui.ProgressBar(progress, new Vector2F(-1f, 6f), string.Empty);
            }

            ImGui.TextUnformatted($"{FormatTime(position)} / {FormatTime(duration)}");
            ImGui.SameLine();
            if (preview.IsEnded && !preview.IsPlaying)
            {
                ImGui.TextDisabled(Loc.T("Finished"));
            }
            else if (preview.IsPlaying)
            {
                ImGui.TextDisabled(Loc.T("Playing"));
            }
            else
            {
                ImGui.TextDisabled(Loc.T("Stopped"));
            }
        }

        /// <summary>
        /// Assigns the image asset using the specified preview
        /// </summary>
        /// <param name="preview">The preview</param>
        private void AssignImageAsset(AssetPreviewController preview)
        {
            EditorState editor = SpaceWork?.Editor;
            if (editor == null || editor.IsPlaying)
            {
                editor?.SetStatus(Loc.T("Stop play mode to assign textures"));
                return;
            }

            SceneObject selected = editor.GetSelectedObject();
            if (selected == null)
            {
                editor.SetStatus(Loc.T("Select a scene object before assigning this texture"));
                return;
            }

            string relative = preview.RelativePath.Replace('\\', '/').TrimStart('/');
            if (string.IsNullOrEmpty(relative))
            {
                return;
            }

            editor.BeforeChange();
            selected.TexturePath = relative;
            editor.SetStatus(Loc.F("Assigned texture: {0}", relative));
        }

        /// <summary>
        /// Assigns the audio asset using the specified preview
        /// </summary>
        /// <param name="preview">The preview</param>
        private void AssignAudioAsset(AssetPreviewController preview)
        {
            EditorState editor = SpaceWork?.Editor;
            if (editor == null || editor.IsPlaying)
            {
                editor?.SetStatus(Loc.T("Stop play mode to assign audio clips"));
                return;
            }

            SceneObject selected = editor.GetSelectedObject();
            if (selected == null)
            {
                editor.SetStatus(Loc.T("Select a scene object before assigning this audio clip"));
                return;
            }

            string relative = preview.RelativePath.Replace('\\', '/').TrimStart('/');
            if (string.IsNullOrEmpty(relative))
            {
                return;
            }

            SceneAudioClip clip = editor.Scene.FindAudioClip(selected.AudioClipId);
            if (clip == null)
            {
                clip = editor.AddAudioClip(selected);
            }
            else
            {
                editor.BeforeChange();
            }

            if (clip != null)
            {
                clip.Resource = relative;
                clip.Name = Path.GetFileNameWithoutExtension(relative);
                clip.Loop = false;
                editor.SetStatus(Loc.F("Assigned audio clip: {0}", relative));
            }
        }

        /// <summary>
        /// Formats the time using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The string</returns>
        private static string FormatTime(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0.0)
            {
                seconds = 0.0;
            }

            int totalSeconds = (int) seconds;
            int minutes = totalSeconds / 60;
            int remaining = totalSeconds % 60;
            return $"{minutes:00}:{remaining:00}";
        }

        /// <summary>
        /// Draws the checkerboard using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="cellSize">The cell size</param>
        /// <param name="dark">The dark</param>
        private static void DrawCheckerboard(ImDrawListPtr drawList, Vector2F min, Vector2F max, float cellSize, bool dark = false)
        {
            uint colorA = ImGui.GetColorU32(dark ? EditorTheme.Background : EditorTheme.PanelAlt);
            uint colorB = ImGui.GetColorU32(dark ? EditorTheme.Panel : EditorTheme.SurfaceHover);
            float width = max.X - min.X;
            float height = max.Y - min.Y;
            int cols = Math.Max(1, (int) MathF.Ceiling(width / cellSize));
            int rows = Math.Max(1, (int) MathF.Ceiling(height / cellSize));
            drawList.PushClipRect(min, max, true);
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    Vector2F cellMin = new Vector2F(min.X + (x * cellSize), min.Y + (y * cellSize));
                    Vector2F cellMax = new Vector2F(MathF.Min(max.X, cellMin.X + cellSize), MathF.Min(max.Y, cellMin.Y + cellSize));
                    drawList.AddRectFilled(cellMin, cellMax, ((x + y) & 1) == 0 ? colorA : colorB);
                }
            }

            drawList.PopClipRect();
        }

        /// <summary>
        /// Fits the texture using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="texture">The texture</param>
        /// <param name="boxMin">The box min</param>
        /// <param name="boxMax">The box max</param>
        private static void FitTexture(ImDrawListPtr drawList, IntPtr texture, Vector2F boxMin, Vector2F boxMax)
        {
            float boxWidth = MathF.Max(1f, boxMax.X - boxMin.X);
            float boxHeight = MathF.Max(1f, boxMax.Y - boxMin.Y);
            Vector2F center = new Vector2F((boxMin.X + boxMax.X) * 0.5f, (boxMin.Y + boxMax.Y) * 0.5f);
            Vector2F drawMin = new Vector2F(center.X - (boxWidth * 0.48f), center.Y - (boxHeight * 0.48f));
            Vector2F drawMax = new Vector2F(center.X + (boxWidth * 0.48f), center.Y + (boxHeight * 0.48f));
            DrawPreviewTexture(drawList, texture, drawMin, drawMax);
        }

        /// <summary>
        ///     Draws a decoded preview texture upright. Texture row zero is the image top on the
        ///     OpenGL/macOS path; using v=0 at the top avoids the previous Y-axis inversion.
        /// </summary>
        internal static void DrawPreviewTexture(ImDrawListPtr drawList, IntPtr texture, Vector2F pMin, Vector2F pMax)
        {
            drawList.AddImage(texture, pMin, pMax, new Vector2F(0f, 0f), new Vector2F(1f, 1f));
        }
    }
}
