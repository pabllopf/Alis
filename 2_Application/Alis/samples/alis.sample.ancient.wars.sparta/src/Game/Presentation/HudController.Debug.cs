//  --------------------------------------------------------------------------
//  File:HudController.Debug.cs
//  Alis Sample RTS - Debug-only validation panel with feature checks and actions
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Graphic.Ui;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    /// The hud controller class
    /// </summary>
    public sealed partial class HudController
    {
        /// <summary>
        ///     Draws the Debug-only validation panel over the current screen. The left column lists
        ///     every feature check, the right column exposes quick actions that unlock content,
        ///     jump to any screen, complete progress, resolve a battle or start the testing grounds.
        /// </summary>
        /// <param name="ui">Overlay batch to append commands to.</param>
        /// <param name="frame">Per-frame state.</param>
        private void DrawDebugPanel(UiBatch ui, HudFrame frame)
        {
#if DEBUG
            if (!GameBuild.IsDebug || !_game.DebugPanelVisible)
            {
                return;
            }

            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            UiTheme.DrawModalScrim(ui, w, h, 236);
            _regions.Add(new Region { X = 0f, Y = 0f, W = w, H = h, OnClick = _game.CloseDebugPanel });
            float pw = MathF.Min(920f, MathF.Max(640f, w - 32f));
            float ph = MathF.Min(624f, MathF.Max(420f, h - 32f));
            float x = (w - pw) * 0.5f;
            float y = (h - ph) * 0.5f;
            UiTheme.DrawPanel(ui, x, y, pw, ph, true);
            _regions.Add(new Region { X = x, Y = y, W = pw, H = ph, OnClick = () => { } });
            ui.Text(Loc.T("debug.panel.title"), x + pw * 0.5f, y + 14f, UiTheme.GoldBright, 1.35f,
                UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, x + 40f, y + 40f, pw - 80f, UiTheme.GoldDim);

            IReadOnlyList<DebugCheckResult> checks = _game.DebugChecks;
            int passed = 0;
            for (int i = 0; i < checks.Count; i++)
            {
                if (checks[i].Passed)
                {
                    passed++;
                }
            }

            string status = Loc.T("debug.panel.summary", passed, checks.Count);
            if (!string.IsNullOrEmpty(_game.DebugStatus))
            {
                status += "  |  " + _game.DebugStatus;
            }

            bool allPassed = checks.Count > 0 && passed == checks.Count;
            string statusText = UiTheme.FitTextExact(status, pw - 72f, 0.86f);
            float statusChipW = MathF.Min(pw - 56f, MathF.Max(160f, statusText.Length * BitmapFont.Advance * 0.86f + 26f));
            UiTheme.DrawChip(ui, x + (pw - statusChipW) * 0.5f, y + 43f, statusChipW, 22f, statusText,
                allPassed ? UiTheme.Good : UiTheme.Gold, 0.86f);

            float leftX = x + 22f;
            float leftW = 404f;
            ui.Text(Loc.T("debug.panel.checks"), leftX, y + 74f, UiTheme.Gold, 1f, UiTextAlign.Left, true);
            float checkY = y + 96f;
            float rowStep = 20f;
            if (checks.Count == 0)
            {
                ui.Text(Loc.T("debug.status.ready"), leftX, checkY, UiTheme.Dim, 0.92f, UiTextAlign.Left, false);
            }
            else
            {
                for (int i = 0; i < checks.Count; i++)
                {
                    DebugCheckResult check = checks[i];
                    float ry = checkY + i * rowStep;
                    if (ry + 13f > y + ph - 16f)
                    {
                        break;
                    }

                    string marker = check.Passed ? "[OK]" : "[X]";
                    string name = Loc.T("debug.check." + check.Id);
                    ui.Text(marker + "  " + UiTheme.FitTextExact(name, leftW - 52f, 0.94f), leftX, ry,
                        check.Passed ? UiTheme.Good : UiTheme.Danger, 0.94f, UiTextAlign.Left, false);
                    _regions.Add(new Region
                    {
                        X = leftX, Y = ry - 2f, W = leftW, H = rowStep - 2f,
                        Tooltip = check.Detail, OnClick = () => { }
                    });
                }
            }

            float rightX = x + 448f;
            float rightW = pw - 470f;
            ui.Text(Loc.T("debug.panel.actions"), rightX, y + 74f, UiTheme.Gold, 1f, UiTextAlign.Left, true);
            bool hasWorld = _game.World != null;
            bool activeWorld = hasWorld && !_game.World.Ended;
            string[] labels =
            {
                Loc.T("debug.panel.run"), Loc.T("debug.panel.unlock"), Loc.T("debug.panel.campaign"),
                Loc.T("debug.panel.testing"), Loc.T("debug.panel.win"), Loc.T("debug.panel.lose"),
                Loc.T("debug.panel.reveal"), Loc.T("debug.panel.overlay"), Loc.T("debug.panel.options"),
                Loc.T("debug.panel.wiki"), Loc.T("debug.panel.custom"), Loc.T("debug.panel.load"),
                Loc.T("debug.panel.quality"), Loc.T("debug.panel.fps"), Loc.T("debug.panel.close")
            };
            Action[] actions =
            {
                _game.RunDebugValidation,
                _game.DebugApplyFullContent,
                _game.DebugCompleteCampaignProgress,
                () => { _game.DebugStartTestingGrounds(); _game.CloseDebugPanel(); },
                () => { _game.DebugFinishBattle(true); _game.CloseDebugPanel(); },
                () => { _game.DebugFinishBattle(false); _game.CloseDebugPanel(); },
                _game.DebugRevealMap,
                _game.ToggleDebug,
                () => { _game.CloseDebugPanel(); _game.OpenOptions(); },
                () => { _game.CloseDebugPanel(); _game.OpenWiki(); },
                () => { _game.CloseDebugPanel(); _game.OpenCustomGame(); },
                () => { _game.CloseDebugPanel(); _game.OpenLoadGame(); },
                _game.CycleQuality,
                () => _game.CycleFpsLimit(1),
                _game.CloseDebugPanel
            };
            bool[] enabled =
            {
                true, activeWorld, _game.Profile != null, _game.Database != null, activeWorld, activeWorld,
                activeWorld, true, true, true, true, true, _game.Profile != null, _game.Profile != null, true
            };

            float gap = 6f;
            int rows = (labels.Length + 1) / 2;
            float bh = MathF.Max(22f, MathF.Min(28f, (ph - 116f) / rows - gap));
            float bw = (rightW - 8f) * 0.5f;
            for (int i = 0; i < labels.Length; i++)
            {
                float bx = rightX + (i % 2) * (bw + 8f);
                float by = checkY + (i / 2) * (bh + gap);
                MenuButton(ui, bx, by, bw, bh, labels[i], actions[i], null, false, enabled[i], labels[i], 0.86f);
            }
#endif
        }
    }
}
