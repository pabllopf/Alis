using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Alis.App.Engine.Agent;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Shortcut;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Ai.Agent;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Regression coverage for the editor/core reliability phase: atomic persistence, locked
    ///     object protection, scene switching, asset containment, shortcut validation, background
    ///     automation dispatch, MCP symlink containment and UTF-8 safe editor buffers.
    /// </summary>
    public class EngineReliabilityTests
    {
        /// <summary>
        ///     AtomicFile preserves existing files on failed writes and cleans temporary siblings;
        ///     ScriptStorage preserves existing BOM and CRLF style when saving.
        /// </summary>
        [Fact]
        public void AtomicWrites_AndScriptStylePreservation()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis_atomic_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                string file = Path.Combine(root, "data.txt");
                AtomicFile.WriteAllText(file, "first");
                Assert.Equal("first", File.ReadAllText(file));
                AtomicFile.WriteAllText(file, "second");
                Assert.Equal("second", File.ReadAllText(file));

                // Destination is a directory: the move fails, no temp file remains and the directory survives.
                string directoryDestination = Path.Combine(root, "blocked");
                Directory.CreateDirectory(directoryDestination);
                Assert.ThrowsAny<Exception>(() => AtomicFile.WriteAllText(directoryDestination, "nope"));
                Assert.True(Directory.Exists(directoryDestination));
                Assert.Empty(Directory.GetFiles(root, "*.tmp-*"));

                string project = Path.Combine(root, "Project");
                string script = Path.Combine(project, "Assets", "Scripts", "Style.cs");
                Directory.CreateDirectory(Path.GetDirectoryName(script));
                byte[] bom = {0xEF, 0xBB, 0xBF};
                byte[] body = Encoding.UTF8.GetBytes("class Style {}\r\n");
                byte[] initial = new byte[bom.Length + body.Length];
                Buffer.BlockCopy(bom, 0, initial, 0, bom.Length);
                Buffer.BlockCopy(body, 0, initial, bom.Length, body.Length);
                File.WriteAllBytes(script, initial);

                Assert.True(ScriptStorage.SaveScript(project, "Assets/Scripts/Style.cs",
                    "class Style {}\nclass Next {}\n", out string saveError), saveError);
                byte[] saved = File.ReadAllBytes(script);
                Assert.True(saved.Length >= 3 && saved[0] == 0xEF && saved[1] == 0xBB && saved[2] == 0xBF);
                string savedText = Encoding.UTF8.GetString(saved, 3, saved.Length - 3);
                Assert.Contains("\r\n", savedText);
                Assert.DoesNotContain("\n", savedText.Replace("\r\n", string.Empty, StringComparison.Ordinal));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        ///     Locked objects and locked descendants reject delete/rename/move-alignment without
        ///     consuming undo; scene switches update the revert target and do not silently fall back.
        /// </summary>
        [Fact]
        public void EditorState_LockedObjectsAndSceneSwitchBehavior()
        {
            EditorState editor = new EditorState();
            editor.Scene.Objects.Clear();
            SceneObject rootObject = new SceneObject {Id = 1, Name = "Root"};
            SceneObject lockedParent = new SceneObject {Id = 2, Name = "LockedParent", Locked = true};
            SceneObject lockedChild = new SceneObject {Id = 3, Name = "LockedChild", ParentId = 2};
            SceneObject editable = new SceneObject {Id = 4, Name = "Editable", Order = 5};
            editor.Scene.Objects.Add(rootObject);
            editor.Scene.Objects.Add(lockedParent);
            editor.Scene.Objects.Add(lockedChild);
            editor.Scene.Objects.Add(editable);
            editor.ClearHistory();

            editor.SelectObject(2);
            Assert.False(editor.DeleteSelected());
            Assert.False(editor.RenameObject(2, "Renamed"));
            Assert.False(editor.RenameObject(3, "RenamedChild"));
            Assert.Equal(4, editor.Scene.Objects.Count);
            Assert.Equal(0, editor.UndoCount);
            editor.MoveSelectedOrder(1);
            Assert.Equal(0, editor.UndoCount);

            editor.SelectObject(4);
            editor.ToggleSelection(2);
            editor.MoveSelectedOrder(2);
            Assert.Equal(7, editor.Scene.FindObject(4).Order);
            Assert.Equal(0, editor.Scene.FindObject(2).Order);
            Assert.Equal(1, editor.UndoCount);

            editor.SelectObject(2);
            Assert.False(editor.AlignSelectedToView());
            Assert.False(editor.MoveSelectedToView());
            Assert.Equal(1, editor.UndoCount);

            string project = Path.Combine(Path.GetTempPath(), "alis_scene_switch_" + Guid.NewGuid().ToString("N"));
            try
            {
                EditorState scenes = new EditorState();
                scenes.Scene.Name = "LevelA";
                Assert.True(scenes.SaveScene(project));
                Assert.Equal("LevelA", scenes.LastSavedSceneName);

                scenes.Scene.Name = "LevelB";
                Assert.True(scenes.SaveScene(project));
                Assert.True(scenes.LoadScene(project, "LevelB"));
                Assert.Equal("LevelB", scenes.LastSavedSceneName);
                scenes.NewScene();
                Assert.Equal(string.Empty, scenes.LastSavedSceneName);
                scenes.Scene.Name = "New Scene";
                Assert.False(scenes.LoadScene(project, "Missing Level"));
                Assert.Equal("New Scene", scenes.Scene.Name);
            }
            finally
            {
                if (Directory.Exists(project))
                {
                    Directory.Delete(project, true);
                }
            }
        }

        /// <summary>
        ///     Asset placement, reveal and preview paths reject traversal/absolute paths while valid
        ///     nested assets remain reachable.
        /// </summary>
        [NativeImGuiFact]
        public void AssetPaths_RejectTraversalInPlacementAndReveal()
        {
            string parent = Path.Combine(Path.GetTempPath(), "alis_asset_paths_" + Guid.NewGuid().ToString("N"));
            string project = Path.Combine(parent, "Project");
            Directory.CreateDirectory(Path.Combine(project, "Assets", "Data"));
            Directory.CreateDirectory(Path.Combine(project, "Settings"));
            File.WriteAllText(Path.Combine(project, "Settings", "editor-layout.json"), "{\"secret\":true}");
            File.WriteAllText(Path.Combine(project, "Assets", "Data", "note.txt"), "hello");
            try
            {
                EditorState editor = new EditorState();
                Assert.Null(editor.PlaceAsset("../Settings/editor-layout.json", Vector2F.Zero, project));
                Assert.Null(editor.PlaceAsset("Assets/../Settings/editor-layout.json", Vector2F.Zero, project));
                Assert.Null(editor.PlaceAsset("/absolute/file.txt", Vector2F.Zero, project));
                Assert.Equal(string.Empty, AssetDragDrop.NormalizePath("../outside.png"));
                Assert.NotNull(editor.PlaceAsset("Data/note.txt", Vector2F.Zero, project));

                NativeImGuiSession session = NativeImGuiSession.Create();
                try
                {
                    SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                    spaceWork.Project = new Alis.App.Engine.Entity.Project("Paths", project, "Local", "now", "1");
                    Alis.App.Engine.Windows.AssetsWindow assets = new Alis.App.Engine.Windows.AssetsWindow(spaceWork);
                    Assert.False(assets.RevealAsset("../Settings/editor-layout.json", false, false));
                    Assert.False(assets.RevealAsset("Assets/../Settings/editor-layout.json", false, false));
                    Assert.False(assets.RevealAsset("/etc/hosts", false, false));
                    Assert.True(assets.RevealAsset("Assets/Data/note.txt", false, false));
                }
                finally
                {
                    session.Dispose();
                }
            }
            finally
            {
                if (Directory.Exists(parent))
                {
                    Directory.Delete(parent, true);
                }
            }
        }

        /// <summary>
        ///     Shortcut parsing rejects multi-key chords and ImportAll rejects invalid/conflicting
        ///     presets without mutating existing overrides.
        /// </summary>
        [Fact]
        public void Shortcuts_ValidateChordsAndImportPresetsAtomically()
        {
            ShortcutManager.ResetDefaults();
            try
            {
                Assert.False(ShortcutBinding.TryParse("Ctrl+A+B", out _));
                Assert.True(ShortcutManager.SetShortcut("New Scene", "F9", out _, out string error), error);
                Assert.False(ShortcutManager.ImportAll("{}", out string emptyError));
                Assert.False(string.IsNullOrEmpty(emptyError));
                Assert.False(ShortcutManager.ImportAll("{\"Save\":\"F9\",\"New Scene\":\"F9\"}",
                    out string conflictError));
                Assert.Contains("conflict", conflictError, StringComparison.OrdinalIgnoreCase);
                Assert.False(ShortcutManager.ImportAll("{\"Save\":\"NotAKey\"}", out _));
                Assert.False(ShortcutManager.ImportAll("{\"Unknown\":\"F8\"}", out _));
                // Failed imports must keep the previous override intact.
                Assert.Equal("F9", ShortcutManager.GetShortcut("New Scene"));
            }
            finally
            {
                ShortcutManager.ResetDefaults();
            }
        }

        /// <summary>
        ///     Background automation calls queue until the UI thread drains them and run on that
        ///     UI thread; disposal releases waiting callers promptly.
        /// </summary>
        [NativeImGuiFact]
        public void EditorAutomation_QueuesBackgroundCallsUntilProcessed()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            EditorAutomationController automation = new EditorAutomationController(spaceWork);
            try
            {
                int uiThread = Environment.CurrentManagedThreadId;
                bool postedRan = false;
                Task producer = Task.Run(() =>
                {
                    automation.Post(() =>
                    {
                        postedRan = true;
                        Assert.Equal(uiThread, Environment.CurrentManagedThreadId);
                    });
                });
                Assert.True(producer.Wait(TimeSpan.FromSeconds(5)));
                Assert.False(postedRan);
                automation.ProcessPending();
                Assert.True(postedRan);

                bool getStateRan = false;
                Task<bool> query = Task.Run(() =>
                {
                    automation.Post(() => getStateRan = true);
                    return automation.GetEditorState() != null;
                });
                Assert.True(SpinWait.SpinUntil(() => automation.PendingQueueCount >= 2, TimeSpan.FromSeconds(5)));
                Assert.False(getStateRan);
                automation.ProcessPending();
                Assert.True(query.Wait(TimeSpan.FromSeconds(5)));
                Assert.True(query.Result);
                Assert.True(getStateRan);
            }
            finally
            {
                automation.Dispose();
            }
        }

        /// <summary>
        ///     MCP file tools reject symlink escapes and do not recurse into directory symlinks.
        /// </summary>
        [Fact]
        public void McpTools_RejectSymlinkEscapesAndLoops()
        {
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            string parent = Path.Combine(Path.GetTempPath(), "alis_mcp_symlink_" + Guid.NewGuid().ToString("N"));
            string project = Path.Combine(parent, "Project");
            string outside = Path.Combine(parent, "Outside");
            Directory.CreateDirectory(Path.Combine(project, "Assets", "Sub"));
            Directory.CreateDirectory(outside);
            File.WriteAllText(Path.Combine(outside, "secret.txt"), "secret");
            try
            {
                Directory.CreateSymbolicLink(Path.Combine(project, "Assets", "escape"), outside);
                Directory.CreateSymbolicLink(Path.Combine(project, "Assets", "Sub", "loop"),
                    Path.Combine(project, "Assets", "Sub"));

                AlisMcpToolProvider provider = new AlisMcpToolProvider(project, new AgentSettings());
                McpToolRegistry registry = provider.CreateRegistry();
                McpToolResult escapedRead = registry.Call("read_file",
                    new Dictionary<string, object> {["path"] = "Assets/escape/secret.txt"});
                Assert.True(escapedRead.IsError);
                McpToolResult escapedWrite = registry.Call("write_file", new Dictionary<string, object>
                {
                    ["path"] = "Assets/escape/secret.txt",
                    ["content"] = "changed"
                });
                Assert.True(escapedWrite.IsError);
                Assert.Equal("secret", File.ReadAllText(Path.Combine(outside, "secret.txt")));

                McpToolResult listed = registry.Call("list_files", new Dictionary<string, object>
                {
                    ["path"] = "Assets",
                    ["recursive"] = true
                });
                Assert.False(listed.IsError, listed.Text);
                Assert.DoesNotContain("escape", listed.Text);
                Assert.DoesNotContain("secret.txt", listed.Text);
            }
            finally
            {
                if (Directory.Exists(parent))
                {
                    Directory.Delete(parent, true);
                }
            }
        }

        /// <summary>
        ///     Editor UTF-8 buffers never split multi-byte characters when truncating.
        /// </summary>
        [Fact]
        public void UiTextBuffer_TruncatesAtUtf8CharacterBoundaries()
        {
            using UiTextBuffer buffer = new UiTextBuffer(16);
            buffer.Write(new string('a', 14) + "é");
            Assert.Equal(new string('a', 14), buffer.Text);

            buffer.Write(new string('a', 12) + "日本語");
            string text = buffer.Text;
            Assert.StartsWith(new string('a', 12), text, StringComparison.Ordinal);
            Assert.DoesNotContain('\uFFFD', text);
        }
    }
}
