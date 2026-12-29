// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioPlayerWindow.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     The audio mixer, clip preview and spatial source monitor window.
    /// </summary>
    public class AudioPlayerWindow : IWindow
    {
        /// <summary>
        ///     The music
        /// </summary>
        public static string WindowName => $"{FontAwesome5.Music} {Loc.T("Audio Player")}###AudioPlayerWindow";

        /// <summary>
        ///     The current time (kept for backwards compatibility).
        /// </summary>
        internal readonly TimeSpan currentTime;

        /// <summary>
        ///     The no collapse
        /// </summary>
        internal readonly ImGuiWindowFlags flags = ImGuiWindowFlags.NoCollapse;

        /// <summary>
        ///     The progress (kept for backwards compatibility).
        /// </summary>
        internal readonly float progress;

        /// <summary>
        ///     The total time (kept for backwards compatibility).
        /// </summary>
        internal readonly TimeSpan totalTime;

        /// <summary>
        /// The voices
        /// </summary>
        private static readonly AudioBus[] BusOrder =
        {
            AudioBus.Master,
            AudioBus.Music,
            AudioBus.Ambience,
            AudioBus.Effects,
            AudioBus.Voices
        };

        /// <summary>
        /// The bus names
        /// </summary>
        private static readonly string[] BusNames = {"Master", "Music", "Ambience", "Effects", "Voices"};

        /// <summary>
        /// The asset preview view
        /// </summary>
        private readonly AssetPreviewView _assetPreviewView;

        /// <summary>
        ///     Initializes a new instance of the <see cref="AudioPlayerWindow" /> class
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        public AudioPlayerWindow(SpaceWork spaceWork)
        {
            SpaceWork = spaceWork;
            progress = 1f;
            currentTime = new TimeSpan(0);
            totalTime = new TimeSpan(0, 0, 10);
            _assetPreviewView = new AssetPreviewView(spaceWork);
        }

        /// <summary>
        ///     Gets the value of the space work
        /// </summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>
        ///     Initializes this instance
        /// </summary>
        public void Initialize()
        {
        }

        /// <summary>
        ///     Starts this instance
        /// </summary>
        public void Start()
        {
        }

        /// <summary>
        ///     Renders the runtime mixer, clip preview and spatial source controls.
        /// </summary>
        public void Render()
        {
            bool open = ImGui.Begin(WindowName, flags);
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.AudioPlayer);
            if (!open)
            {
                ImGui.End();
                return;
            }

            _assetPreviewView.RenderAudioPanel();
            ImGui.Separator();

            EditorState editor = SpaceWork?.Editor;
            if (editor == null)
            {
                ImGui.TextDisabled(Loc.T("No editor state available."));
                ImGui.End();
                return;
            }

            SceneRuntime runtime = editor.Runtime;
            if (runtime == null || runtime.Audio == null)
            {
                ImGui.TextDisabled(Loc.T("Audio engine is idle."));
                ImGui.TextWrapped(Loc.T("Press Play in Game View to monitor voices and control the runtime mixer."));
                ImGui.Separator();
                RenderClipCatalog(editor, null);
                ImGui.End();
                return;
            }

            SceneAudioSystem audio = runtime.Audio;
            ImGui.TextUnformatted(Loc.F("Runtime {0:0.00}s  |  {1} voices  |  {2} loops  |  {3} clips", runtime.Time, audio.ActiveVoices, audio.ActiveLoopCount, audio.ClipCount));
            ImGui.Separator();

            EditorUi.Section(Loc.T("Mixer"));
            for (int i = 0; i < BusOrder.Length; i++)
            {
                AudioBus bus = BusOrder[i];
                string busName = Loc.T(BusNames[i]);
                float volume = audio.Mixer.GetVolume(bus);
                ImGui.SetNextItemWidth(150f);
                if (ImGui.DragFloat($"Volume##bus{i}", ref volume, 0.01f, 0f, 1f))
                {
                    audio.Mixer.SetVolume(bus, volume);
                }

                ImGui.SameLine();
                bool muted = audio.Mixer.IsMuted(bus);
                if (ImGui.Checkbox($"Mute##bus{i}", ref muted))
                {
                    audio.Mixer.SetMuted(bus, muted);
                }

                ImGui.SameLine();
                ImGui.TextDisabled(busName);
                ImGui.ProgressBar(audio.Mixer.GetEffectiveVolume(bus), new Vector2F(-1f, 6f), string.Empty);
            }

            if (ImGui.Button(Loc.T("Stop All Voices")))
            {
                audio.StopAll();
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Reset Mixer")))
            {
                audio.Mixer.Reset();
            }

            ImGui.Separator();
            RenderClipCatalog(editor, audio);

            EditorUi.Section(Loc.T("Object Audio Sources"));
            bool anySource = false;
            for (int i = 0; i < editor.Scene.Objects.Count; i++)
            {
                SceneObject sceneObject = editor.Scene.Objects[i];
                if (sceneObject.AudioClipId <= 0)
                {
                    continue;
                }

                anySource = true;
                SceneAudioClip clip = editor.Scene.FindAudioClip(sceneObject.AudioClipId);
                string clipName = clip != null ? clip.Name : "#" + sceneObject.AudioClipId;
                string spatial = sceneObject.AudioSpatial ? Loc.F("spatial r={0:0}", sceneObject.AudioMaxDistance) : Loc.T("2D");
                ImGui.TextUnformatted(Loc.F("{0} -> {1} ({2})", sceneObject.Name, clipName, spatial));
                ImGui.SameLine();
                if (ImGui.SmallButton($"Play##sourcePlay{i}"))
                {
                    audio.PlayObject(sceneObject.Id);
                }

                ImGui.SameLine();
                if (ImGui.SmallButton($"Stop##sourceStop{i}"))
                {
                    audio.StopObject(sceneObject.Id);
                }
            }

            if (!anySource)
            {
                ImGui.TextDisabled(Loc.T("No scene objects have an audio clip assigned."));
            }

            ImGui.End();
        }

        /// <summary>
        /// Renders the clip catalog using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="audio">The audio</param>
        private static void RenderClipCatalog(EditorState editor, SceneAudioSystem audio)
        {
            EditorUi.Section(Loc.T("Scene Audio Clips"));
            if (editor.Scene.AudioClips.Count == 0)
            {
                ImGui.TextDisabled(Loc.T("No audio clips defined in this scene."));
                return;
            }

            for (int i = 0; i < editor.Scene.AudioClips.Count; i++)
            {
                SceneAudioClip clip = editor.Scene.AudioClips[i];
                string loopTag = clip.Loop ? Loc.T("loop") : Loc.T("one-shot");
                ImGui.TextUnformatted($"{clip.Name}  [{clip.Bus}, {loopTag}, {clip.Resource}]");
                ImGui.SameLine();
                ImGui.BeginDisabled(audio == null);
                if (ImGui.SmallButton($"Play##clipPlay{i}"))
                {
                    if (clip.Loop)
                    {
                        audio.PlayLoopClip(clip.Id, 1f);
                    }
                    else
                    {
                        audio.PlayClip(clip.Id, 1f);
                    }
                }

                ImGui.SameLine();
                if (ImGui.SmallButton($"Stop##clipStop{i}"))
                {
                    audio.StopClip(clip.Id);
                }

                ImGui.EndDisabled();
            }
        }
    }
}
