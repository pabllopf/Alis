//  --------------------------------------------------------------------------
//  File:HudController.Confirm.cs
//  Alis Sample RTS - modal confirmation dialog for destructive or interrupting actions
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    /// The hud controller class
    /// </summary>
    public sealed partial class HudController
    {
        /// <summary>Draws the top-most yes/no confirmation dialog and blocks every underlying region.</summary>
        private void DrawConfirmDialog(UiBatch ui, HudFrame frame)
        {
            if (!_game.ConfirmDialogVisible)
            {
                return;
            }

            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            List<string> lines = Wrap(_game.ConfirmDialogMessage, 66).ToList();
            float pw = MathF.Min(560f, w - 48f);
            float ph = MathF.Min(h - 40f, 126f + lines.Count * 16f);
            float x = (w - pw) * 0.5f;
            float y = (h - ph) * 0.5f;

            _regions.Clear();
            UiTheme.DrawModalScrim(ui, w, h, 230);
            BlockRegion(w, h, _game.CancelConfirmation);
            UiTheme.DrawPanel(ui, x, y, pw, ph, true);
            _regions.Add(new Region { X = x, Y = y, W = pw, H = ph, OnClick = () => { } });

            string title = UiTheme.FitTextExact(_game.ConfirmDialogTitle, pw - 64f, 1.25f);
            ui.Text(title, x + pw * 0.5f, y + 18f, UiTheme.GoldBright, 1.25f, UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, x + 40f, y + 44f, pw - 80f, UiTheme.GoldDim);
            for (int i = 0; i < lines.Count; i++)
            {
                ui.Text(UiTheme.FitTextExact(lines[i], pw - 56f, 0.94f), x + pw * 0.5f, y + 58f + i * 16f,
                    UiTheme.Parchment, 0.94f, UiTextAlign.Center, true);
            }

            float gap = 16f;
            float buttonW = MathF.Min(220f, (pw - 72f - gap) * 0.5f);
            float buttonH = 36f;
            float buttonY = y + ph - buttonH - 18f;
            float leftX = x + (pw - (buttonW * 2f + gap)) * 0.5f;
            MenuButton(ui, leftX, buttonY, buttonW, buttonH, _game.ConfirmDialogCancelLabel,
                _game.CancelConfirmation, "back", false, true, _game.ConfirmDialogCancelLabel, 0.86f);
            MenuButton(ui, leftX + buttonW + gap, buttonY, buttonW, buttonH, _game.ConfirmDialogAcceptLabel,
                _game.AcceptConfirmation, "ok", true, true, _game.ConfirmDialogAcceptLabel, 0.86f);
        }
    }
}
