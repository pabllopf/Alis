using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Tests for the in-engine C# code editor model, syntax highlighter, script storage and
    ///     script editor window workflow.
    /// </summary>
    public class ScriptEditorTests
    {
        /// <summary>Document editing, selection, undo/redo and line calculations work correctly.</summary>
        [Fact]
        public void CodeEditorDocument_EditsSelectionUndoAndLines()
        {
            CodeEditorDocument document = CodeEditorDocument.Create("Player.cs", "Assets/Scripts/Player.cs",
                "class A\r\n{\r\n}\r\n");
            Assert.Equal("class A\n{\n}\n", document.Text);
            Assert.Equal(4, document.LineCount);
            Assert.False(document.IsDirty);
            Assert.Equal(1, document.CursorLine);
            Assert.Equal(1, document.CursorColumn);

            document.MoveCursor(document.Text.Length);
            Assert.True(document.InsertText("// tail"));
            Assert.True(document.IsDirty);
            Assert.Contains("// tail", document.Text);
            Assert.True(document.Undo());
            Assert.DoesNotContain("// tail", document.Text);
            Assert.True(document.Redo());
            Assert.Contains("// tail", document.Text);

            document.Select(0, 5);
            Assert.Equal("class", document.Text.Substring(document.SelectionStart, document.SelectionEnd - document.SelectionStart));
            Assert.True(document.Backspace());
            Assert.StartsWith(" A", document.Text);
            Assert.True(document.Undo());
            document.MarkSaved();
            Assert.False(document.IsDirty);
            Assert.Equal(1, document.CountMatches("class", false));
            document.SelectAll();
            Assert.True(document.FindNext("class", true, false, out int matchStart, out int matchLength));
            Assert.Equal(0, matchStart);
            Assert.Equal(5, matchLength);
            Assert.Equal(5, document.Text.Substring(document.SelectionStart, document.SelectionEnd - document.SelectionStart).Length);
        }

        /// <summary>Enter, tab, pairs, word navigation and visual columns preserve C# editing ergonomics.</summary>
        [Fact]
        public void CodeEditorDocument_IndentationPairsAndNavigationWork()
        {
            CodeEditorDocument document = CodeEditorDocument.Create("Test.cs", "Test.cs", "{}");
            document.MoveCursor(1);
            Assert.True(document.InsertNewline());
            Assert.Equal("{\n    \n}", document.Text);
            document.MoveCursor(document.Text.Length);
            Assert.True(document.InsertText("if (x) {"));
            document.MoveCursor(document.Text.IndexOf('}'));
            Assert.True(document.InsertNewline());
            Assert.Contains("    ", document.Text);

            CodeEditorDocument pairs = CodeEditorDocument.Create("Pairs.cs", "Pairs.cs", string.Empty);
            Assert.True(pairs.InsertPair('(', ')'));
            Assert.Equal("()", pairs.Text);
            Assert.Equal(1, pairs.CursorIndex);
            pairs.MoveCursor(0);
            pairs.Select(0, 2);
            Assert.True(pairs.InsertPair('[', ']'));
            Assert.Equal("[()]", pairs.Text);
            pairs.MoveCursor(0);
            Assert.False(pairs.Backspace());
            pairs.MoveCursor(pairs.Text.Length);
            Assert.False(pairs.Delete());
            pairs.MoveCursor(0);
            Assert.True(pairs.Delete());
            CodeEditorDocument pairedDelete = CodeEditorDocument.Create("Pairs.cs", "Pairs.cs", "()");
            pairedDelete.MoveCursor(1);
            Assert.True(pairedDelete.Backspace());
            Assert.Equal(string.Empty, pairedDelete.Text);

            CodeEditorDocument indent = CodeEditorDocument.Create("Indent.cs", "Indent.cs", "a\nb\nc");
            indent.Select(0, indent.Text.Length);
            Assert.True(indent.ApplyTab(false));
            Assert.Equal("    a\n    b\n    c", indent.Text);
            indent.Select(0, indent.Text.Length);
            Assert.True(indent.ApplyTab(true));
            Assert.Equal("a\nb\nc", indent.Text);

            CodeEditorDocument nav = CodeEditorDocument.Create("Nav.cs", "Nav.cs", "\tint value = 12;");
            nav.MoveCursor(nav.Text.Length);
            nav.MoveWordLeft();
            Assert.Equal(nav.Text.IndexOf("12"), nav.CursorIndex);
            nav.MoveWordLeft();
            Assert.Equal(nav.Text.IndexOf("value"), nav.CursorIndex);
            nav.MoveWordRight();
            Assert.Equal(nav.Text.IndexOf("="), nav.CursorIndex);
            nav.MoveHome();
            Assert.Equal(1, nav.CursorIndex);
            nav.MoveEnd();
            Assert.Equal(nav.Text.Length, nav.CursorIndex);
            nav.MoveCursor(nav.Text.Length);
            Assert.Equal(4 + "int value = 12;".Length, nav.GetVisualColumn(nav.CursorIndex));
            Assert.Equal(nav.Text.Length, nav.GetIndexFromVisualColumn(0, 100));
            nav.MoveVertical(-1);
            nav.MoveVertical(1);
            nav.MoveWordLeft();
            nav.SelectWordAtCursor();
            Assert.True(nav.HasSelection);
        }

        /// <summary>Syntax highlighter covers keywords, types, calls, literals, comments and directives.</summary>
        [Fact]
        public void CSharpSyntaxHighlighter_TokenizesCSharpConstructs()
        {
            const string source = "#if DEBUG\npublic sealed class Player : SceneScriptBehaviour\n{\n    // note\n    int value = 0x1F;\n    string text = \"hi\";\n    void OnUpdate() { Logger.Info(text); }\n}\n#endif";
            List<CodeToken> tokens = CSharpSyntaxHighlighter.Tokenize(source);
            string reconstructed = string.Empty;
            foreach (CodeToken token in tokens)
            {
                reconstructed += source.Substring(token.Start, token.Length);
            }

            Assert.Equal(source, reconstructed);
            Assert.Contains(tokens, token => token.Kind == CodeTokenKind.Preprocessor);
            Assert.Contains(tokens, token => token.Kind == CodeTokenKind.Keyword);
            Assert.Contains(tokens, token => token.Kind == CodeTokenKind.TypeName);
            Assert.Contains(tokens, token => token.Kind == CodeTokenKind.Method);
            Assert.Contains(tokens, token => token.Kind == CodeTokenKind.Comment);
            Assert.Contains(tokens, token => token.Kind == CodeTokenKind.Number);
            Assert.Contains(tokens, token => token.Kind == CodeTokenKind.String);
            Assert.Contains(tokens, token => token.Kind == CodeTokenKind.Punctuation);

            List<CodeToken> tricky = CSharpSyntaxHighlighter.Tokenize("@\"verbatim \"\"quote\"\"\" + $\"value {x}\" + 'c' + /* block */ 12.5f");
            Assert.Contains(tricky, token => token.Kind == CodeTokenKind.String);
            Assert.Contains(tricky, token => token.Kind == CodeTokenKind.Comment);
            Assert.Contains(tricky, token => token.Kind == CodeTokenKind.Number);
            Assert.Empty(CSharpSyntaxHighlighter.Tokenize(string.Empty));
        }

        /// <summary>Script storage creates, lists, loads, saves and deletes project C# files safely.</summary>
        [Fact]
        public void ScriptStorage_RoundTripsProjectScriptsAndRejectsTraversal()
        {
            string projectRoot = Path.Combine(Path.GetTempPath(), "alis-script-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(projectRoot);
            try
            {
                Assert.True(ScriptStorage.CreateScript(projectRoot, "Player Controller", null, out string relative, out string error), error);
                Assert.Equal("Assets/Scripts/Player_Controller.cs", relative);
                string fullPath = Path.Combine(projectRoot, "Assets", "Scripts", "Player_Controller.cs");
                Assert.True(File.Exists(fullPath));
                Assert.Contains("class PlayerController", File.ReadAllText(fullPath));
                Assert.Contains(relative, ScriptStorage.ListScripts(projectRoot));
                Assert.False(ScriptStorage.CreateScript(projectRoot, "Player Controller", null, out _, out string duplicateError));
                Assert.Contains("already exists", duplicateError);

                Assert.True(ScriptStorage.SaveScript(projectRoot, relative, "class Updated {}\n", out error), error);
                Assert.True(ScriptStorage.LoadScript(projectRoot, relative, out string loaded, out error), error);
                Assert.Equal("class Updated {}\n", loaded);
                Assert.True(ScriptStorage.TryResolveScriptPath(projectRoot, fullPath, out string resolved));
                Assert.Equal(relative, resolved);
                Assert.True(ScriptStorage.IsCSharpScriptPath(fullPath));
                Assert.Equal("PlayerController", ScriptStorage.GetClassName("player-controller"));
                Assert.Equal("PlayerController", ScriptStorage.GetClassName("Player_Controller"));
                Assert.Equal("Script123", ScriptStorage.GetClassName("123"));
                Assert.Equal("NewScript.cs", ScriptStorage.SanitizeScriptFileName("???"));

                Assert.False(ScriptStorage.SaveScript(projectRoot, "../Outside.cs", "x", out error));
                Assert.Contains("Invalid script path", error);
                Assert.False(ScriptStorage.LoadScript(projectRoot, "Other.cs", out _, out error));
                Assert.Contains("not found", error);
                Assert.True(ScriptStorage.DeleteScript(projectRoot, relative, out error), error);
                Assert.False(ScriptStorage.DeleteScript(projectRoot, relative, out error));
            }
            finally
            {
                if (Directory.Exists(projectRoot))
                {
                    Directory.Delete(projectRoot, true);
                }
            }
        }

        /// <summary>The editor surface accepts typed characters through the ImGui input queue.</summary>
        [NativeImGuiFact]
        public void CodeEditorView_TypesCharactersAndRendersCaret()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            CodeEditorDocument document = CodeEditorDocument.Create("Typing.cs", "Typing.cs", "class A {}");
            CodeEditorView view = new CodeEditorView();
            view.Focus();
            ImGui.GetIo().AddInputCharactersUtf8("x");
            ImDrawData drawData = session.RenderWindow(() =>
            {
                ImGui.Begin("CodeEditorTest");
                view.Draw(document, new Vector2F(500f, 240f));
                ImGui.End();
            });

            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
            Assert.Contains("x", document.Text);
            Assert.True(document.IsDirty);
        }

        /// <summary>The window creates, opens, saves and renders a syntactically colored C# document.</summary>
        [NativeImGuiFact]
        public void ScriptEditorWindow_OpensEditsSavesAndRenders()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            string projectRoot = Path.Combine(Path.GetTempPath(), "alis-script-window-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(projectRoot);
            try
            {
                spaceWork.Project = new Project("Script Test", projectRoot, "Local", "now", "1.0.0");
                using ScriptEditorWindow window = new ScriptEditorWindow(spaceWork);
                ImDrawData emptyData = session.RenderWindow(window.Render);
                Assert.True(emptyData.TotalVtxCount > 0);

                Assert.True(window.CreateNewScript("PlayerController"));
                Assert.NotNull(window.CurrentDocument);
                Assert.Equal(1, window.OpenDocumentCount);
                Assert.Contains("class PlayerController", window.CurrentDocument.Text);
                window.CurrentDocument.MoveCursor(window.CurrentDocument.Text.Length);
                Assert.True(window.CurrentDocument.InsertText("// edited\n"));
                Assert.True(window.CurrentDocument.IsDirty);
                Assert.True(window.SaveCurrent());
                Assert.False(window.CurrentDocument.IsDirty);

                ImDrawData drawData = session.RenderWindow(window.Render);
                Assert.True(drawData.TotalVtxCount > 0);
                Assert.True(window.OpenFromAssetPath(Path.Combine(projectRoot, "Assets", "Scripts", "PlayerController.cs")));
                Assert.True(window.ReloadCurrent());
                Assert.False(window.SaveAll() > 0);
            }
            finally
            {
                if (Directory.Exists(projectRoot))
                {
                    Directory.Delete(projectRoot, true);
                }
            }
        }
    }
}
