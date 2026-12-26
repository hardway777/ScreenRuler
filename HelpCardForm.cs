using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace ScreenRuler
{
    /// <summary>
    /// What the help card explains.
    /// </summary>
    public sealed class HelpContent
    {
        public string Title { get; }

        /// <summary>A line under the title; may be empty.</summary>
        public string Summary { get; }

        public IReadOnlyList<string> Steps { get; }

        /// <summary>The zero-based step being waited for, or -1 when there are no steps.</summary>
        public int CurrentStep { get; }

        public IReadOnlyList<string> Notes { get; }

        public HelpContent(string title, string summary, IReadOnlyList<string> steps, int currentStep, IReadOnlyList<string> notes)
        {
            Title = title;
            Summary = summary;
            Steps = steps;
            CurrentStep = currentStep;
            Notes = notes;
        }
    }

    /// <summary>
    /// A small window next to the mode panel that explains how to use the current mode.
    /// It never takes focus, so the keys of the ruler keep working while it is open.
    /// </summary>
    public sealed class HelpCardForm : Form
    {
        private const int WsExToolWindow = 0x80;
        private const int WsExNoActivate = 0x08000000;
        private const float InactiveOpacity = 0.55f;

        private static readonly Color CardColor = Color.FromArgb(32, 32, 38);
        private static readonly Color AccentColor = Color.FromArgb(52, 152, 219);

        private enum LineKind { Title, Summary, Step, Note, Spacer }

        private sealed class CardLine
        {
            public LineKind Kind;
            public string Text = "";

            // Steps only
            public bool Done;
            public bool Current;

            /// <summary>False on the lines a long step is wrapped to: they carry no marker.</summary>
            public bool HasMarker = true;
        }

        private HelpContent _content = new HelpContent("", "", Array.Empty<string>(), -1, Array.Empty<string>());
        private Rectangle _closeButton;
        private Size _roundedSize = Size.Empty;

        /// <summary>Raised when the card is closed by its own close button.</summary>
        public event Action? ClosedByUser;

        public HelpCardForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = CardColor;
            DoubleBuffered = true;
            Font = new Font("Segoe UI", 9);
            Opacity = InactiveOpacity;
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= WsExToolWindow | WsExNoActivate;
                return parameters;
            }
        }

        /// <summary>
        /// Shows the card with the given content, or updates it when it is already open.
        /// </summary>
        /// <param name="content">What to explain.</param>
        /// <param name="anchor">The preferred position of the top-left corner, in screen coordinates.</param>
        public void ShowCard(HelpContent content, Point anchor)
        {
            _content = content;
            FitSize();
            MoveTo(anchor);
            if (Visible)
            {
                Invalidate();
                return;
            }

            // The mouse is usually elsewhere when the card opens
            Opacity = InactiveOpacity;
            Show();
        }

        /// <summary>Keeps the card next to the panel when the ruler window moves.</summary>
        public void MoveTo(Point anchor)
        {
            Rectangle area = Screen.FromPoint(anchor).WorkingArea;
            int x = Math.Max(area.Left, Math.Min(anchor.X, area.Right - Width));
            int y = Math.Max(area.Top, Math.Min(anchor.Y, area.Bottom - Height));
            Location = new Point(x, y);
        }

        public void HideCard()
        {
            if (Visible) Hide();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            Opacity = 1.0;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Opacity = InactiveOpacity;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && _closeButton.Contains(e.Location))
            {
                Hide();
                ClosedByUser?.Invoke();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Render(e.Graphics);
        }

        private int PaddingSize => Math.Max(6, Font.Height / 2);

        private int CardWidth => Math.Max(260, Font.Height * 24);

        private int LineHeight(CardLine line) => line.Kind == LineKind.Spacer ? PaddingSize : Font.Height + 3;

        private IEnumerable<string> Wrap(Graphics g, string text, int maxWidth)
        {
            string current = "";
            foreach (string word in text.Split(' '))
            {
                if (word.Length == 0) continue;
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (current.Length > 0 && g.MeasureString(candidate, Font).Width > maxWidth)
                {
                    yield return current;
                    current = word;
                }
                else
                {
                    current = candidate;
                }
            }
            if (current.Length > 0) yield return current;
        }

        private List<CardLine> BuildLines(Graphics g)
        {
            int textWidth = CardWidth - 2 * PaddingSize;
            var lines = new List<CardLine>();
            lines.Add(new CardLine { Kind = LineKind.Title, Text = _content.Title });

            foreach (string part in Wrap(g, _content.Summary, textWidth - Font.Height - 8))
                lines.Add(new CardLine { Kind = LineKind.Summary, Text = part });

            if (_content.Steps.Count > 0)
            {
                lines.Add(new CardLine { Kind = LineKind.Spacer });
                for (int i = 0; i < _content.Steps.Count; i++)
                {
                    bool first = true;
                    foreach (string part in Wrap(g, _content.Steps[i], textWidth - 20))
                    {
                        lines.Add(new CardLine
                        {
                            Kind = LineKind.Step,
                            Text = part,
                            Done = i < _content.CurrentStep,
                            Current = i == _content.CurrentStep,
                            HasMarker = first,
                        });
                        first = false;
                    }
                }
            }

            if (_content.Notes.Count > 0)
            {
                lines.Add(new CardLine { Kind = LineKind.Spacer });
                foreach (string note in _content.Notes)
                    foreach (string part in Wrap(g, note, textWidth - 8))
                        lines.Add(new CardLine { Kind = LineKind.Note, Text = part });
            }

            return lines;
        }

        private void FitSize()
        {
            using Graphics g = this.CreateGraphics();
            int height = 2 * PaddingSize + BuildLines(g).Sum(LineHeight);
            Size = new Size(CardWidth, height);

            if (_roundedSize != Size)
            {
                // Rounded corners; the window region only has to be rebuilt when the size changes
                Region = new Region(DrawingHelpers.CreateRoundedRectanglePath(new RectangleF(0, 0, Width, Height), 7));
                _roundedSize = Size;
            }
        }

        private void Render(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            int pad = PaddingSize;
            int line = Font.Height;
            float y = pad;

            using var bold = new Font(Font, FontStyle.Bold);
            using var titleBrush = new SolidBrush(Color.White);
            using var textBrush = new SolidBrush(Color.FromArgb(235, 255, 255, 255));
            using var dimBrush = new SolidBrush(Color.FromArgb(155, 255, 255, 255));
            using var dimPen = new Pen(Color.FromArgb(155, 255, 255, 255), 1.5f);
            using var pendingPen = new Pen(Color.FromArgb(110, 255, 255, 255));
            using var accentBrush = new SolidBrush(AccentColor);

            void DrawText(string text, Font font, Brush brush, float x, float top, float height) =>
                g.DrawString(text, font, brush, x, top + (height - font.Height) / 2);

            foreach (CardLine item in BuildLines(g))
            {
                float height = LineHeight(item);
                float middle = y + height / 2;
                float marker = pad + 5;
                switch (item.Kind)
                {
                    case LineKind.Title:
                        DrawText(item.Text, bold, titleBrush, pad, y, height);
                        break;

                    case LineKind.Summary:
                        DrawText(item.Text, Font, dimBrush, pad, y, height);
                        break;

                    case LineKind.Step:
                        if (item.HasMarker)
                        {
                            if (item.Done)
                            {
                                // A check mark
                                g.DrawLines(dimPen, new[]
                                {
                                    new PointF(marker - 4, middle), new PointF(marker - 1, middle + 3), new PointF(marker + 5, middle - 4),
                                });
                            }
                            else if (item.Current)
                            {
                                g.FillEllipse(accentBrush, marker - 4, middle - 4, 8, 8);
                            }
                            else
                            {
                                g.DrawEllipse(pendingPen, marker - 4, middle - 4, 8, 8);
                            }
                        }
                        DrawText(item.Text, Font, item.Done ? dimBrush : textBrush, pad + 20, y, height);
                        break;

                    case LineKind.Note:
                        DrawText("•  " + item.Text, Font, dimBrush, pad, y, height);
                        break;
                }
                y += height;
            }

            int closeSize = line + 2;
            _closeButton = new Rectangle(ClientSize.Width - pad - closeSize + 2, pad - 3, closeSize, closeSize);
            using var closeFormat = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("×", bold, dimBrush, _closeButton, closeFormat);
        }
    }
}
