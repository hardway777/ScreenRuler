using System;
using System.Drawing;
using System.Windows.Forms;
using ScreenRuler.State;

namespace ScreenRuler
{
    /// <summary>
    /// The mode panel. Folded, it is a small square with the key of the current mode. When the mouse
    /// comes over it, it unfolds into buttons for all modes, a help button and a button that keeps it
    /// unfolded. The header at the top of the unfolded panel moves it.
    /// It is painted by the form itself, like the rulers.
    /// </summary>
    public partial class RulerForm
    {
        private sealed class PanelLayout
        {
            /// <summary>False while the panel is folded up to the square with the key of the current mode.</summary>
            public bool Expanded;

            /// <summary>
            /// True when the unfolded panel is a vertical list. A window too small for the list gets a row instead.
            /// </summary>
            public bool Vertical;

            /// <summary>The whole panel; the square while it is folded.</summary>
            public Rectangle Bounds;

            /// <summary>The top-left corner of the square.</summary>
            public Point Origin;

            /// <summary>The part of the unfolded panel that moves it: the key and the name of the current mode.</summary>
            public Rectangle Header;

            /// <summary>One button per mode, in the order of <see cref="ModeCatalog.Modes"/>.</summary>
            public Rectangle[] ModeButtons = Array.Empty<Rectangle>();

            public Rectangle HelpButton;

            public Rectangle PinButton;
        }

        private const int PanelPad = 5;

        /// <summary>How solid the panel is while the mouse is away, on a scale of 0 to 255.</summary>
        private const int InactiveAlpha = 150;

        private static readonly Color PanelColor = Color.FromArgb(32, 32, 38);
        private static readonly Color PanelAccent = Color.FromArgb(52, 152, 219);

        private PanelLayout? _panelLayout;

        /// <summary>Where the user moved the panel. Null means the default place.</summary>
        private Point? _panelLocation;

        // Measured while painting and needed to lay the panel out between paintings
        private int _panelLine;
        private int _panelNameWidth;

        private bool _panelExpanded;
        private bool _panelPinned;
        private bool _panelDragging;
        private Size _panelDragOffset;
        private bool _panelHovered;
        private int _hoveredModeIndex = -1;
        private bool _hoveredHelp;
        private bool _hoveredPin;

        private bool _modeHelpShown;
        private bool _generalHelpShown;
        private HelpCardForm? _helpCard;

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            this.LocationChanged += (sender, args) => _helpCard?.MoveTo(GetHelpCardAnchor());
            this.FormClosed += (sender, args) => _helpCard?.Dispose();
            alwaysOnTopMenuItem.Click += (sender, args) =>
            {
                if (_helpCard != null) _helpCard.TopMost = this.TopMost;
            };
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);

            _hoveredModeIndex = -1;
            _hoveredHelp = false;
            _hoveredPin = false;
            _panelHovered = false;

            // Away from the panel it folds up, unless it is pinned or being moved
            bool fold = _panelExpanded && !_panelPinned && !_panelDragging;
            _panelExpanded = _panelExpanded && (_panelPinned || _panelDragging);

            this.Invalidate();
            if (fold) UpdateHelpCard();
        }

        private static int ClampToRange(int value, int min, int max) =>
            max < min ? min : Math.Max(min, Math.Min(value, max));

        private PanelLayout LayoutPanel()
        {
            var modes = ModeCatalog.Modes;
            int line = _panelLine, nameWidth = _panelNameWidth;
            int row = line + 9, badge = line + 9, pad = PanelPad;
            Size client = this.ClientSize;
            Point wanted = _panelLocation ?? new Point(40, 5 + line + 4); // clear of the labels of the rulers

            int listWidth = pad + badge + 6 + nameWidth + 8 + badge + pad;
            int listHeight = pad + row + modes.Count * row + 5 + row + pad;

            var layout = new PanelLayout { Expanded = _panelExpanded };
            layout.Vertical = client.Height >= listHeight + 2 * pad && client.Width >= listWidth + 2 * pad;

            if (!layout.Expanded)
            {
                layout.Origin = new Point(
                    ClampToRange(wanted.X, pad, client.Width - badge - pad),
                    ClampToRange(wanted.Y, pad, client.Height - badge - pad));
                layout.Bounds = new Rectangle(layout.Origin, new Size(badge, badge));
                layout.Header = layout.Bounds;
                return layout;
            }

            if (layout.Vertical)
            {
                // The panel opens around the square: its key stays exactly where the folded square was
                int left = ClampToRange(wanted.X - pad, pad, client.Width - listWidth - pad);
                int top = ClampToRange(wanted.Y - pad, pad, client.Height - listHeight - pad);
                layout.Origin = new Point(left + pad, top + pad);
                layout.Bounds = new Rectangle(left, top, listWidth, listHeight);
                layout.Header = new Rectangle(left + pad, top + pad, badge + 4 + nameWidth, row - 2);
                layout.PinButton = new Rectangle(left + listWidth - pad - badge, top + pad, badge, row - 2);
                layout.ModeButtons = new Rectangle[modes.Count];
                for (int i = 0; i < modes.Count; i++)
                    layout.ModeButtons[i] = new Rectangle(left + pad, top + pad + row * (i + 1), listWidth - 2 * pad, row - 2);
                layout.HelpButton = new Rectangle(left + pad, top + pad + row * (modes.Count + 1) + 5, listWidth - 2 * pad, row - 2);
                return layout;
            }

            // A row: the current mode, the keys of all modes, help and the pin button
            int headerWidth = badge + 4 + nameWidth;
            int width = pad + headerWidth + 10 + modes.Count * (badge + 2) - 2 + 8 + badge + 6 + badge + pad;
            int rowLeft = ClampToRange(Math.Min(wanted.X - pad, client.Width - width - pad), pad, client.Width - width - pad);
            int rowTop = ClampToRange(wanted.Y - pad, pad, client.Height - row - 3 * pad);
            layout.Bounds = new Rectangle(rowLeft, rowTop, width, row + 2 * pad);
            layout.Origin = new Point(rowLeft + pad, rowTop + pad);
            layout.Header = new Rectangle(rowLeft + pad, rowTop + pad, headerWidth, row - 2);

            int keysLeft = layout.Header.Right + 10;
            layout.ModeButtons = new Rectangle[modes.Count];
            for (int i = 0; i < modes.Count; i++)
                layout.ModeButtons[i] = new Rectangle(keysLeft + i * (badge + 2), rowTop + pad, badge, row - 2);
            layout.HelpButton = new Rectangle(keysLeft + modes.Count * (badge + 2) + 6, rowTop + pad, badge, row - 2);
            layout.PinButton = new Rectangle(layout.HelpButton.Right + 6, rowTop + pad, badge, row - 2);
            return layout;
        }

        private void DrawModePanel(Graphics g, Font font)
        {
            var modes = ModeCatalog.Modes;
            _panelLine = font.Height;
            int badge = font.Height + 9;

            int nameWidth = 0;
            foreach (ModeInfo info in modes)
                nameWidth = Math.Max(nameWidth, (int)Math.Ceiling(g.MeasureString(info.Name, font).Width) + 2);
            _panelNameWidth = nameWidth;

            PanelLayout layout = _panelLayout = LayoutPanel();
            ModeInfo current = ModeCatalog.Get(_currentMode);

            // Semi-transparent while the mouse is away, solid while it is over the panel
            int alpha = _panelHovered ? 255 : InactiveAlpha;
            Color Mix(Color color) => Color.FromArgb(color.A * alpha / 255, color.R, color.G, color.B);
            Color textColor = Mix(Color.White);
            Color dimColor = Mix(Color.FromArgb(165, 255, 255, 255));

            using var leftAligned = new StringFormat { LineAlignment = StringAlignment.Center };
            using var centered = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var text = new SolidBrush(textColor);
            using var dimText = new SolidBrush(dimColor);

            if (!layout.Expanded)
            {
                FillRoundRect(g, layout.Bounds, 7, Mix(PanelAccent));
                g.DrawString(current.Key, font, text, layout.Bounds, centered);
                return;
            }

            FillRoundRect(g, layout.Bounds, 9, Mix(PanelColor));
            using (var border = new Pen(Mix(Color.FromArgb(70, 255, 255, 255))))
                DrawRoundBorder(g, layout.Bounds, 9, border);

            // The header: the current mode. It is also the handle that moves the panel.
            var keyBox = new Rectangle(layout.Header.Left, layout.Header.Top, badge, layout.Header.Height);
            FillRoundRect(g, keyBox, 5, Mix(PanelAccent));
            g.DrawString(current.Key, font, text, keyBox, centered);
            var nameBox = new Rectangle(keyBox.Right + 4, keyBox.Top, layout.Header.Width - badge - 4, keyBox.Height);
            g.DrawString(current.Name, font, text, nameBox, leftAligned);

            for (int i = 0; i < modes.Count; i++)
            {
                Rectangle button = layout.ModeButtons[i];
                bool active = modes[i].Mode == _currentMode;
                if (active)
                    FillRoundRect(g, button, 5, Mix(PanelAccent));
                else if (i == _hoveredModeIndex)
                    FillRoundRect(g, button, 5, Mix(Color.FromArgb(45, 255, 255, 255)));

                if (!layout.Vertical)
                {
                    g.DrawString(modes[i].Key, font, active ? text : dimText, button, centered);
                    continue;
                }

                var rowKey = new Rectangle(button.Left, button.Top, badge, button.Height);
                var rowName = new Rectangle(rowKey.Right + 4, button.Top, button.Width - badge - 4, button.Height);
                g.DrawString(modes[i].Key, font, active ? text : dimText, rowKey, centered);
                g.DrawString(modes[i].Name, font, text, rowName, leftAligned);
            }

            bool helpOn = _modeHelpShown || _generalHelpShown;
            Rectangle help = layout.HelpButton;
            if (helpOn)
                FillRoundRect(g, help, 5, Mix(PanelAccent));
            else if (_hoveredHelp)
                FillRoundRect(g, help, 5, Mix(Color.FromArgb(45, 255, 255, 255)));
            using (var border = new Pen(Mix(helpOn ? Color.White : Color.FromArgb(90, 255, 255, 255))))
                DrawRoundBorder(g, help, 5, border);

            if (layout.Vertical)
            {
                var helpKey = new Rectangle(help.Left, help.Top, badge, help.Height);
                var helpName = new Rectangle(helpKey.Right + 4, helpKey.Top, help.Width - badge - 4, helpKey.Height);
                g.DrawString("?", font, text, helpKey, centered);
                g.DrawString("Справка", font, text, helpName, leftAligned);
            }
            else
            {
                g.DrawString("?", font, helpOn ? text : dimText, help, centered);
            }

            // The pin button keeps the panel unfolded
            Rectangle pin = layout.PinButton;
            if (_panelPinned)
                FillRoundRect(g, pin, 5, Mix(PanelAccent));
            else if (_hoveredPin)
                FillRoundRect(g, pin, 5, Mix(Color.FromArgb(45, 255, 255, 255)));
            using (var border = new Pen(Mix(_panelPinned ? Color.White : Color.FromArgb(90, 255, 255, 255))))
                DrawRoundBorder(g, pin, 5, border);

            // A pin: a round head on a short needle
            using (var pinBrush = new SolidBrush(_panelPinned ? textColor : dimColor))
            using (var pinPen = new Pen(_panelPinned ? textColor : dimColor, 1.6f))
            {
                float center = pin.Left + pin.Width / 2f, middle = pin.Top + pin.Height / 2f;
                float head = Math.Max(6f, pin.Width / 4f);
                g.FillEllipse(pinBrush, center - head / 2, middle - head / 2 - 2, head, head);
                g.DrawLine(pinPen, center, middle + 1, center, middle + head / 2 + 2);
            }

            // One line about what is under the mouse
            string? tip = null;
            Rectangle target = Rectangle.Empty;
            if (_hoveredPin)
            {
                tip = _panelPinned ? "Открепить панель" : "Закрепить панель";
                target = pin;
            }
            else if (_hoveredHelp)
            {
                tip = "Справка по текущему режиму";
                target = help;
            }
            else if (_hoveredModeIndex >= 0 && _hoveredModeIndex < modes.Count)
            {
                ModeInfo hovered = modes[_hoveredModeIndex];
                // The name starts the sentence, so the purpose continues it in lower case
                string purpose = hovered.Purpose.Length == 0 ? "" : char.ToLowerInvariant(hovered.Purpose[0]) + hovered.Purpose[1..];
                tip = $"{hovered.Name} — {purpose}";
                target = layout.ModeButtons[_hoveredModeIndex];
            }
            if (tip == null) return;

            var tipBounds = new Rectangle(
                layout.Vertical ? layout.Bounds.Right + 8 : target.Left,
                layout.Vertical ? target.Top : layout.Bounds.Bottom + 4,
                (int)Math.Ceiling(g.MeasureString(tip, font).Width) + 14,
                font.Height + 8);
            tipBounds.X = ClampToRange(tipBounds.X, 4, this.ClientSize.Width - tipBounds.Width - 4);
            FillRoundRect(g, tipBounds, 5, Mix(PanelColor));
            g.DrawString(tip, font, text, tipBounds, leftAligned);
        }

        private static void FillRoundRect(Graphics g, Rectangle rect, float radius, Color color)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            using var path = DrawingHelpers.CreateRoundedRectanglePath(
                new RectangleF(rect.X, rect.Y, rect.Width, rect.Height), radius);
            using var brush = new SolidBrush(color);
            g.FillPath(brush, path);
        }

        private static void DrawRoundBorder(Graphics g, Rectangle rect, float radius, Pen pen)
        {
            using var path = DrawingHelpers.CreateRoundedRectanglePath(
                new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1, rect.Height - 1), radius);
            g.DrawPath(pen, path);
        }

        /// <summary>Follows the mouse: the panel unfolds under it, folds up when it leaves, and moves while it is dragged.</summary>
        private void UpdatePanelHover(Point mouse)
        {
            if (_panelDragging)
            {
                _panelLocation = new Point(mouse.X - _panelDragOffset.Width, mouse.Y - _panelDragOffset.Height);
                this.Invalidate();
                return;
            }

            bool wasExpanded = _panelExpanded;
            PanelLayout? layout = _panelLayout;
            bool inside = layout != null && layout.Bounds.Contains(mouse);

            if (inside) _panelExpanded = true;
            else if (!_panelPinned) _panelExpanded = false;

            // The panel has another shape once it has unfolded or folded up
            if (wasExpanded != _panelExpanded)
            {
                layout = _panelLayout = LayoutPanel();
                inside = layout.Bounds.Contains(mouse);
            }

            int mode = -1;
            bool help = false, pin = false, header = false;
            if (inside && layout != null)
            {
                mode = Array.FindIndex(layout.ModeButtons, button => button.Contains(mouse));
                help = layout.HelpButton.Contains(mouse);
                pin = layout.PinButton.Contains(mouse);
                header = layout.Header.Contains(mouse);
            }

            bool changed = inside != _panelHovered || wasExpanded != _panelExpanded
                        || mode != _hoveredModeIndex || help != _hoveredHelp || pin != _hoveredPin;
            _panelHovered = inside;
            _hoveredModeIndex = mode;
            _hoveredHelp = help;
            _hoveredPin = pin;

            this.Cursor = pin || help || mode >= 0 ? Cursors.Hand : header ? Cursors.SizeAll : Cursors.Default;

            if (changed)
            {
                this.Invalidate();
                // The help card makes room for the unfolded panel
                if (wasExpanded != _panelExpanded) UpdateHelpCard();
            }
        }

        /// <summary>
        /// Handles a press on the panel. Returns false when it is outside the panel,
        /// so the caller can treat it as a normal press on the ruler.
        /// </summary>
        private bool TryHandlePanelClick(Point location)
        {
            PanelLayout? layout = _panelLayout;
            if (layout == null) return false;

            // A press on the folded square unfolds the panel
            if (!layout.Expanded)
            {
                if (!layout.Bounds.Contains(location)) return false;
                _panelExpanded = true;
                _panelLayout = LayoutPanel();
                this.Invalidate();
                UpdateHelpCard();
                return true;
            }

            if (layout.PinButton.Contains(location))
            {
                _panelPinned = !_panelPinned;
                this.Invalidate();
                return true;
            }

            if (layout.HelpButton.Contains(location))
            {
                ToggleModeHelp();
                return true;
            }

            int index = Array.FindIndex(layout.ModeButtons, button => button.Contains(location));
            if (index >= 0)
            {
                SelectMode(ModeCatalog.Modes[index].Mode);
                return true;
            }

            if (layout.Header.Contains(location))
            {
                _panelDragging = true;
                _panelDragOffset = new Size(location.X - layout.Origin.X, location.Y - layout.Origin.Y);
                this.Cursor = Cursors.SizeAll;
                return true;
            }

            return false;
        }

        private void EndPanelDrag()
        {
            if (!_panelDragging) return;
            _panelDragging = false;
            this.Cursor = Cursors.Default;
            this.Invalidate();
        }

        private void SelectMode(DrawingMode mode)
        {
            if (mode != _currentMode)
            {
                _currentMode = mode;
                ResetDrawingState();
            }

            // A mode chosen in the panel comes with an explanation of how to use it
            _modeHelpShown = true;
            _generalHelpShown = false;
            UpdateHelpCard();
            this.Invalidate();
        }

        /// <summary>The H key and the help button: help for the current mode.</summary>
        private void ToggleModeHelp()
        {
            _modeHelpShown = !_modeHelpShown;
            _generalHelpShown = false;
            UpdateHelpCard();
        }

        /// <summary>The Help item of the context menu: the general controls.</summary>
        private void ToggleGeneralHelp()
        {
            _generalHelpShown = !_generalHelpShown;
            _modeHelpShown = false;
            UpdateHelpCard();
        }

        private HelpContent BuildModeHelp()
        {
            ModeInfo info = ModeCatalog.Get(_currentMode);
            int current = info.Steps.Length == 0 ? -1 : Math.Min(_previewPoints.Count, info.Steps.Length - 1);
            return new HelpContent(info.Name, info.Purpose, info.Steps, current, info.Notes);
        }

        private HelpContent BuildGeneralHelp()
        {
            return new HelpContent("Управление", "", Array.Empty<string>(), -1, ModeCatalog.GeneralHelp);
        }

        /// <summary>
        /// Brings the help card in line with the current state: hidden, or explaining the current mode
        /// with the step being waited for.
        /// </summary>
        private void UpdateHelpCard()
        {
            if (!_modeHelpShown && !_generalHelpShown)
            {
                _helpCard?.HideCard();
                return;
            }

            if (_helpCard == null || _helpCard.IsDisposed)
            {
                _helpCard = new HelpCardForm { Owner = this };
                _helpCard.ClosedByUser += () =>
                {
                    _modeHelpShown = false;
                    _generalHelpShown = false;
                    this.Invalidate();
                };
            }

            _helpCard.TopMost = this.TopMost;
            _helpCard.ShowCard(_modeHelpShown ? BuildModeHelp() : BuildGeneralHelp(), GetHelpCardAnchor());
        }

        private Point GetHelpCardAnchor()
        {
            PanelLayout? layout = _panelLayout;
            if (layout == null || !layout.Vertical)
            {
                // The panel is a square or a row: the card hangs under the square
                int left = (layout?.Origin.X ?? 45) - PanelPad;
                int top = Math.Max((layout?.Origin.Y ?? 31) + _panelLine + 9 + 7, this.ClientSize.Height + 4);
                return this.PointToScreen(new Point(left, top));
            }

            // The panel is a vertical list: the card stands to the right of it and steps aside when the list unfolds
            return this.PointToScreen(new Point(layout.Bounds.Right + 8, layout.Origin.Y));
        }
    }
}
