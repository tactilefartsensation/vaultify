using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WindowsFormsApp1.Controls
{
    public static class VaultifyTheme
    {
        public static readonly Color PageBg = Color.FromArgb(245, 247, 247);
        public static readonly Color CardBg = Color.White;
        public static readonly Color CardBorder = Color.FromArgb(226, 232, 234);
        public static readonly Color DarkHeroBg = Color.FromArgb(15, 56, 64);
        public static readonly Color PrimaryTeal = Color.FromArgb(13, 122, 111);
        public static readonly Color PrimaryTealHover = Color.FromArgb(10, 102, 92);
        public static readonly Color SoftMintBg = Color.FromArgb(230, 244, 241);
        public static readonly Color BannerMintBg = Color.FromArgb(235, 247, 244);
        public static readonly Color BannerMintBorder = Color.FromArgb(203, 234, 226);
        public static readonly Color SoftSageBar = Color.FromArgb(178, 216, 206);
        public static readonly Color TrackBg = Color.FromArgb(233, 239, 240);
        public static readonly Color AmberBg = Color.FromArgb(250, 245, 235);
        public static readonly Color AmberBorder = Color.FromArgb(235, 224, 197);
        public static readonly Color AmberPillBg = Color.FromArgb(253, 243, 220);
        public static readonly Color AmberText = Color.FromArgb(161, 104, 14);
        public static readonly Color TextPrimary = Color.FromArgb(15, 41, 51);
        public static readonly Color TextSecondary = Color.FromArgb(92, 112, 120);
        public static readonly Color TextMuted = Color.FromArgb(124, 142, 149);
        public static readonly Color TableHeaderBg = Color.FromArgb(246, 249, 250);
        public static readonly Color RowDivider = Color.FromArgb(237, 241, 243);
        public static readonly Color RowHoverBg = Color.FromArgb(249, 252, 252);

        public static GraphicsPath CreateRoundRectPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius <= 0)
            {
                path.AddRectangle(rect);
                return path;
            }

            int d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
            if (d <= 0)
            {
                path.AddRectangle(rect);
                return path;
            }

            Rectangle arc = new Rectangle(rect.X, rect.Y, d, d);
            path.AddArc(arc, 180, 90);
            arc.X = rect.Right - d;
            path.AddArc(arc, 270, 90);
            arc.Y = rect.Bottom - d;
            path.AddArc(arc, 0, 90);
            arc.X = rect.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public static class VectorIcons
    {
        public static void DrawVaultifyLogo(Graphics g, Rectangle bounds)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath bg = VaultifyTheme.CreateRoundRectPath(bounds, 8))
            using (Brush b = new SolidBrush(VaultifyTheme.PrimaryTeal))
            {
                g.FillPath(b, bg);
            }

            float cx = bounds.X + bounds.Width / 2f;
            float cy = bounds.Y + bounds.Height / 2f;
            using (Pen p = new Pen(Color.White, 2f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawEllipse(p, cx - 7f, cy - 7f, 14f, 14f);
                g.DrawLine(p, cx - 3f, cy, cx - 0.5f, cy + 2.5f);
                g.DrawLine(p, cx - 0.5f, cy + 2.5f, cx + 4f, cy - 2.5f);
            }
        }

        public static void DrawIcon(Graphics g, string kind, Rectangle bounds, Color color)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = bounds.X + bounds.Width / 2f;
            float cy = bounds.Y + bounds.Height / 2f;
            using (Pen pen = new Pen(color, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                switch ((kind ?? "").ToLowerInvariant())
                {
                    case "fingerprint":
                        g.DrawArc(pen, cx - 7, cy - 7, 14, 14, 195, 150);
                        g.DrawArc(pen, cx - 4.5f, cy - 4.5f, 9, 9, 185, 170);
                        g.DrawArc(pen, cx - 2, cy - 2, 4, 6, 180, 180);
                        g.DrawLine(pen, cx, cy + 1, cx, cy + 7);
                        g.DrawLine(pen, cx - 4.5f, cy + 1, cx - 3.5f, cy + 6);
                        g.DrawLine(pen, cx + 4.5f, cy + 1, cx + 3.5f, cy + 6);
                        break;

                    case "shield":
                        PointF[] shield = new PointF[]
                        {
                            new PointF(cx, cy - 7.5f),
                            new PointF(cx + 6.5f, cy - 4.5f),
                            new PointF(cx + 5.5f, cy + 2f),
                            new PointF(cx, cy + 7.5f),
                            new PointF(cx - 5.5f, cy + 2f),
                            new PointF(cx - 6.5f, cy - 4.5f)
                        };
                        g.DrawPolygon(pen, shield);
                        g.DrawLine(pen, cx - 2.5f, cy, cx - 0.5f, cy + 2f);
                        g.DrawLine(pen, cx - 0.5f, cy + 2f, cx + 3f, cy - 2f);
                        break;

                    case "wallet":
                        g.DrawRectangle(pen, cx - 7, cy - 5, 14, 10);
                        g.DrawLine(pen, cx - 7, cy - 1.5f, cx + 7, cy - 1.5f);
                        g.DrawLine(pen, cx + 2, cy + 2, cx + 4.5f, cy + 2);
                        break;

                    case "receipt":
                    case "document":
                    case "report":
                        g.DrawRectangle(pen, cx - 5.5f, cy - 7, 11, 14);
                        g.DrawLine(pen, cx - 3, cy - 3, cx + 3, cy - 3);
                        g.DrawLine(pen, cx - 3, cy, cx + 3, cy);
                        g.DrawLine(pen, cx - 3, cy + 3, cx + 1.5f, cy + 3);
                        break;

                    case "house":
                        g.DrawLine(pen, cx - 7, cy - 1, cx, cy - 7);
                        g.DrawLine(pen, cx, cy - 7, cx + 7, cy - 1);
                        g.DrawRectangle(pen, cx - 5, cy - 1, 10, 8);
                        g.DrawRectangle(pen, cx - 1.5f, cy + 2.5f, 3, 4.5f);
                        break;

                    case "calendar":
                        g.DrawRectangle(pen, cx - 6.5f, cy - 5, 13, 11.5f);
                        g.DrawLine(pen, cx - 6.5f, cy - 1.5f, cx + 6.5f, cy - 1.5f);
                        g.DrawLine(pen, cx - 3, cy - 7, cx - 3, cy - 4);
                        g.DrawLine(pen, cx + 3, cy - 7, cx + 3, cy - 4);
                        break;

                    case "search":
                        g.DrawEllipse(pen, cx - 6, cy - 6, 9.5f, 9.5f);
                        g.DrawLine(pen, cx + 2, cy + 2, cx + 6.5f, cy + 6.5f);
                        break;

                    case "bell":
                        g.DrawArc(pen, cx - 5, cy - 6, 10, 10, 180, 180);
                        g.DrawLine(pen, cx - 5, cy - 1, cx - 6.5f, cy + 4);
                        g.DrawLine(pen, cx + 5, cy - 1, cx + 6.5f, cy + 4);
                        g.DrawLine(pen, cx - 6.5f, cy + 4, cx + 6.5f, cy + 4);
                        g.DrawArc(pen, cx - 2, cy + 4, 4, 3, 0, 180);
                        break;

                    case "logout":
                        g.DrawLine(pen, cx - 1, cy - 6, cx - 6, cy - 6);
                        g.DrawLine(pen, cx - 6, cy - 6, cx - 6, cy + 6);
                        g.DrawLine(pen, cx - 6, cy + 6, cx - 1, cy + 6);
                        g.DrawLine(pen, cx - 2, cy, cx + 6, cy);
                        g.DrawLine(pen, cx + 3, cy - 3, cx + 6, cy);
                        g.DrawLine(pen, cx + 3, cy + 3, cx + 6, cy);
                        break;

                    case "warning":
                        g.DrawEllipse(pen, cx - 7, cy - 7, 14, 14);
                        g.DrawLine(pen, cx, cy - 3.5f, cx, cy + 1f);
                        g.DrawLine(pen, cx, cy + 3.5f, cx, cy + 4f);
                        break;

                    case "flag":
                        g.DrawLine(pen, cx - 4, cy - 7, cx - 4, cy + 7);
                        g.DrawRectangle(pen, cx - 4, cy - 7, 9, 6);
                        break;

                    case "edit":
                        g.DrawLine(pen, cx - 5, cy + 5, cx - 4, cy + 1);
                        g.DrawLine(pen, cx - 4, cy + 1, cx + 3, cy - 6);
                        g.DrawLine(pen, cx + 3, cy - 6, cx + 6, cy - 3);
                        g.DrawLine(pen, cx + 6, cy - 3, cx - 1, cy + 4);
                        g.DrawLine(pen, cx - 1, cy + 4, cx - 5, cy + 5);
                        break;

                    case "clock":
                        g.DrawEllipse(pen, cx - 6.5f, cy - 6.5f, 13, 13);
                        g.DrawLine(pen, cx, cy - 3.5f, cx, cy + 0.5f);
                        g.DrawLine(pen, cx, cy + 0.5f, cx + 3, cy + 2);
                        break;

                    case "check":
                        g.DrawRectangle(pen, cx - 6, cy - 6, 12, 12);
                        g.DrawLine(pen, cx - 3, cy, cx - 0.5f, cy + 2.5f);
                        g.DrawLine(pen, cx - 0.5f, cy + 2.5f, cx + 3.5f, cy - 2.5f);
                        break;

                    case "lock":
                        g.DrawArc(pen, cx - 3.5f, cy - 7, 7, 7, 180, 180);
                        g.DrawRectangle(pen, cx - 5, cy - 3, 10, 8.5f);
                        break;

                    case "barchart":
                    case "chart":
                        g.DrawRectangle(pen, cx - 6.5f, cy - 6.5f, 13, 13);
                        g.DrawLine(pen, cx - 3.5f, cy + 3.5f, cx - 3.5f, cy + 0.5f);
                        g.DrawLine(pen, cx, cy + 3.5f, cx, cy - 2.5f);
                        g.DrawLine(pen, cx + 3.5f, cy + 3.5f, cx + 3.5f, cy - 0.5f);
                        break;

                    case "server":
                    case "system":
                        g.DrawRectangle(pen, cx - 6.5f, cy - 6, 13, 5);
                        g.DrawRectangle(pen, cx - 6.5f, cy + 1, 13, 5);
                        g.DrawLine(pen, cx - 4, cy - 3.5f, cx - 2.5f, cy - 3.5f);
                        g.DrawLine(pen, cx - 4, cy + 3.5f, cx - 2.5f, cy + 3.5f);
                        break;
                }
            }
        }
    }

    public class RoundedPanel : Panel
    {
        public Color FillColor { get; set; } = Color.White;
        public Color BorderColor { get; set; } = VaultifyTheme.CardBorder;
        public int CornerRadius { get; set; } = 12;
        public float BorderWidth { get; set; } = 1f;

        public RoundedPanel()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true
            );
            BackColor = Color.Transparent;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));

            using (GraphicsPath path = VaultifyTheme.CreateRoundRectPath(rect, CornerRadius))
            {
                using (Brush fill = new SolidBrush(FillColor))
                {
                    e.Graphics.FillPath(fill, path);
                }

                if (BorderWidth > 0f && BorderColor.A > 0)
                {
                    using (Pen pen = new Pen(BorderColor, BorderWidth))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            }

            base.OnPaint(e);
        }
    }

    public enum PillButtonStyle
    {
        PrimaryTeal,
        Outlined,
        SoftMint,
        Ghost
    }

    public class PillButton : Control
    {
        private bool isHovered = false;
        private bool isPressed = false;

        public PillButtonStyle Style { get; set; } = PillButtonStyle.PrimaryTeal;
        public int CornerRadius { get; set; } = 8;
        public string LeadingIcon { get; set; }
        public string TrailingText { get; set; }
        public ContentAlignment TextAlign { get; set; } = ContentAlignment.MiddleCenter;

        public PillButton()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true
            );
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            Size = new Size(140, 36);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            isHovered = false;
            isPressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            isPressed = true;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            isPressed = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));

            Color fill = VaultifyTheme.PrimaryTeal;
            Color border = Color.Transparent;
            Color fore = Color.White;

            switch (Style)
            {
                case PillButtonStyle.PrimaryTeal:
                    fill = isPressed ? Color.FromArgb(8, 86, 77) : (isHovered ? VaultifyTheme.PrimaryTealHover : VaultifyTheme.PrimaryTeal);
                    fore = Color.White;
                    break;
                case PillButtonStyle.Outlined:
                    fill = isPressed ? Color.FromArgb(238, 243, 244) : (isHovered ? Color.FromArgb(247, 250, 250) : Color.White);
                    border = VaultifyTheme.CardBorder;
                    fore = VaultifyTheme.TextPrimary;
                    break;
                case PillButtonStyle.SoftMint:
                    fill = VaultifyTheme.SoftMintBg;
                    fore = VaultifyTheme.PrimaryTeal;
                    break;
                case PillButtonStyle.Ghost:
                    fill = isHovered ? Color.FromArgb(241, 245, 246) : Color.Transparent;
                    fore = VaultifyTheme.TextSecondary;
                    break;
            }

            using (GraphicsPath path = VaultifyTheme.CreateRoundRectPath(rect, CornerRadius))
            {
                if (fill != Color.Transparent)
                {
                    using (Brush b = new SolidBrush(fill))
                    {
                        e.Graphics.FillPath(b, path);
                    }
                }
                if (border != Color.Transparent)
                {
                    using (Pen p = new Pen(border, 1f))
                    {
                        e.Graphics.DrawPath(p, path);
                    }
                }
            }

            int leftPad = 14;
            if (!string.IsNullOrEmpty(LeadingIcon))
            {
                Rectangle iconRect = new Rectangle(11, (Height - 16) / 2, 16, 16);
                VectorIcons.DrawIcon(e.Graphics, LeadingIcon, iconRect, fore);
                leftPad = 32;
            }

            if (!string.IsNullOrEmpty(TrailingText))
            {
                TextRenderer.DrawText(
                    e.Graphics,
                    TrailingText,
                    Font,
                    new Rectangle(Width - 30, 0, 18, Height),
                    fore,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter
                );
            }

            Rectangle textRect = TextAlign == ContentAlignment.MiddleLeft
                ? new Rectangle(leftPad, 0, Width - leftPad - (string.IsNullOrEmpty(TrailingText) ? 10 : 32), Height)
                : new Rectangle(string.IsNullOrEmpty(LeadingIcon) ? 6 : leftPad, 0, Width - (string.IsNullOrEmpty(LeadingIcon) ? 12 : leftPad + 8), Height);

            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            flags |= (TextAlign == ContentAlignment.MiddleLeft ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter);

            TextRenderer.DrawText(e.Graphics, Text, Font, textRect, fore, flags);
        }
    }

    public class SegmentedToggle : Control
    {
        private string[] items = new string[0];
        private int selectedIndex = 0;

        public event EventHandler SelectedIndexChanged;

        public string[] Items
        {
            get { return items; }
            set
            {
                items = value ?? new string[0];
                if (selectedIndex >= items.Length) selectedIndex = 0;
                Invalidate();
            }
        }

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                if (items.Length == 0) return;
                int clamped = Math.Max(0, Math.Min(items.Length - 1, value));
                if (clamped != selectedIndex)
                {
                    selectedIndex = clamped;
                    Invalidate();
                    SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public SegmentedToggle()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true
            );
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            Size = new Size(180, 28);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (items.Length == 0) return;
            float segWidth = Width / (float)items.Length;
            int idx = (int)(e.X / segWidth);
            SelectedIndex = idx;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle outer = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = VaultifyTheme.CreateRoundRectPath(outer, 7))
            using (Brush bg = new SolidBrush(Color.FromArgb(241, 245, 246)))
            using (Pen border = new Pen(VaultifyTheme.CardBorder, 1f))
            {
                e.Graphics.FillPath(bg, path);
                e.Graphics.DrawPath(border, path);
            }

            if (items.Length == 0) return;
            float segW = (Width - 4f) / items.Length;

            for (int i = 0; i < items.Length; i++)
            {
                Rectangle segRect = new Rectangle((int)(2 + i * segW), 2, (int)segW, Height - 4);
                bool active = i == selectedIndex;

                if (active)
                {
                    using (GraphicsPath segPath = VaultifyTheme.CreateRoundRectPath(segRect, 5))
                    using (Brush activeBg = new SolidBrush(Color.White))
                    using (Pen activeBorder = new Pen(Color.FromArgb(216, 224, 227), 1f))
                    {
                        e.Graphics.FillPath(activeBg, segPath);
                        e.Graphics.DrawPath(activeBorder, segPath);
                    }
                }

                using (Font f = new Font("Segoe UI", 8.25f, active ? FontStyle.Bold : FontStyle.Regular))
                {
                    TextRenderer.DrawText(
                        e.Graphics,
                        items[i],
                        f,
                        segRect,
                        active ? VaultifyTheme.TextPrimary : VaultifyTheme.TextSecondary,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    );
                }
            }
        }
    }

    public class BarChartControl : Control
    {
        private List<Models.TrendBarPoint> dataPoints = new List<Models.TrendBarPoint>();
        private string yPrefix = "₱";
        private bool formatAsCurrencyK = true;
        private decimal yMin = 0m;
        private decimal yMax = 30000m;
        private int ySteps = 3;

        public List<Models.TrendBarPoint> DataPoints
        {
            get { return dataPoints; }
            set
            {
                dataPoints = value ?? new List<Models.TrendBarPoint>();
                Invalidate();
            }
        }

        public string YPrefix
        {
            get { return yPrefix; }
            set { yPrefix = value ?? ""; Invalidate(); }
        }

        public bool FormatAsCurrencyK
        {
            get { return formatAsCurrencyK; }
            set { formatAsCurrencyK = value; Invalidate(); }
        }

        public decimal YMin
        {
            get { return yMin; }
            set { yMin = value; Invalidate(); }
        }

        public decimal YMax
        {
            get { return yMax; }
            set { yMax = value; Invalidate(); }
        }

        public int YSteps
        {
            get { return ySteps; }
            set { ySteps = Math.Max(1, value); Invalidate(); }
        }

        public BarChartControl()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true
            );
            BackColor = Color.White;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(BackColor);

            int leftMargin = 44;
            int rightMargin = 14;
            int topMargin = 22;
            int bottomMargin = 26;

            Rectangle plot = new Rectangle(
                leftMargin,
                topMargin,
                Math.Max(20, Width - leftMargin - rightMargin),
                Math.Max(20, Height - topMargin - bottomMargin)
            );

            decimal maxVal = yMax;
            if (dataPoints.Count > 0)
            {
                decimal dataMax = 0m;
                foreach (var p in dataPoints)
                {
                    if (p.Value > dataMax) dataMax = p.Value;
                }
                if (dataMax > maxVal)
                {
                    maxVal = Math.Ceiling(dataMax * 1.15m);
                }
            }
            if (maxVal <= yMin) maxVal = yMin + 100m;

            using (Pen gridPen = new Pen(Color.FromArgb(236, 241, 243), 1f))
            using (Font axisFont = new Font("Segoe UI", 7.75f))
            {
                for (int i = 0; i <= ySteps; i++)
                {
                    float ratio = i / (float)ySteps;
                    int y = plot.Bottom - (int)(plot.Height * ratio);
                    e.Graphics.DrawLine(gridPen, plot.Left, y, plot.Right, y);

                    decimal tickVal = yMin + (maxVal - yMin) * (decimal)ratio;
                    string label;
                    if (formatAsCurrencyK)
                    {
                        if (tickVal == 0m) label = yPrefix + "0";
                        else if (tickVal >= 1000m) label = yPrefix + (tickVal / 1000m).ToString("0.#") + "k";
                        else label = yPrefix + tickVal.ToString("0");
                    }
                    else
                    {
                        label = tickVal.ToString("0");
                    }

                    TextRenderer.DrawText(
                        e.Graphics,
                        label,
                        axisFont,
                        new Rectangle(0, y - 9, leftMargin - 8, 18),
                        VaultifyTheme.TextMuted,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter
                    );
                }
            }

            if (dataPoints.Count == 0) return;

            float slotW = plot.Width / (float)dataPoints.Count;
            int barW = Math.Max(14, Math.Min(32, (int)(slotW * 0.44f)));

            using (Font xFont = new Font("Segoe UI", 7.75f, FontStyle.Regular))
            using (Font xBoldFont = new Font("Segoe UI", 7.75f, FontStyle.Bold))
            using (Font valFont = new Font("Segoe UI", 7.75f, FontStyle.Bold))
            {
                for (int i = 0; i < dataPoints.Count; i++)
                {
                    var pt = dataPoints[i];
                    float cx = plot.Left + slotW * i + slotW / 2f;
                    float norm = (float)Math.Max(0.0, Math.Min(1.0, (double)((pt.Value - yMin) / (maxVal - yMin))));
                    int barH = Math.Max(4, (int)(plot.Height * norm));

                    Rectangle barRect = new Rectangle((int)(cx - barW / 2f), plot.Bottom - barH, barW, barH);
                    Color barColor = pt.IsHighlighted ? VaultifyTheme.PrimaryTeal : VaultifyTheme.SoftSageBar;

                    using (GraphicsPath barPath = VaultifyTheme.CreateRoundRectPath(barRect, 5))
                    using (Brush b = new SolidBrush(barColor))
                    {
                        e.Graphics.FillPath(b, barPath);
                    }

                    if (pt.IsHighlighted && !string.IsNullOrEmpty(pt.HighlightLabel))
                    {
                        TextRenderer.DrawText(
                            e.Graphics,
                            pt.HighlightLabel,
                            valFont,
                            new Rectangle((int)(cx - 38), Math.Max(0, barRect.Top - 18), 76, 16),
                            VaultifyTheme.PrimaryTeal,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                        );
                    }

                    TextRenderer.DrawText(
                        e.Graphics,
                        pt.Label,
                        pt.IsHighlighted ? xBoldFont : xFont,
                        new Rectangle((int)(cx - slotW / 2f), plot.Bottom + 5, (int)slotW, 18),
                        pt.IsHighlighted ? VaultifyTheme.TextPrimary : VaultifyTheme.TextMuted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    );
                }
            }
        }
    }

    public class BreakdownProgressControl : Control
    {
        private List<Models.BreakdownItem> items = new List<Models.BreakdownItem>();

        public List<Models.BreakdownItem> Items
        {
            get { return items; }
            set
            {
                items = value ?? new List<Models.BreakdownItem>();
                Invalidate();
            }
        }

        public BreakdownProgressControl()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true
            );
            BackColor = Color.White;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(BackColor);

            if (items.Count == 0) return;

            int rowHeight = Math.Max(36, Height / Math.Max(1, items.Count));
            using (Font titleFont = new Font("Segoe UI", 8.75f, FontStyle.Bold))
            using (Font subFont = new Font("Segoe UI", 7.75f))
            using (Brush trackBrush = new SolidBrush(VaultifyTheme.TrackBg))
            using (Brush fillBrush = new SolidBrush(VaultifyTheme.PrimaryTeal))
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var item = items[i];
                    int y = i * rowHeight;

                    TextRenderer.DrawText(
                        e.Graphics,
                        item.Title,
                        titleFont,
                        new Rectangle(0, y, Width - 115, 18),
                        VaultifyTheme.TextPrimary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                    );

                    TextRenderer.DrawText(
                        e.Graphics,
                        item.RightValueText,
                        (string.IsNullOrEmpty(item.SubLabel) && !item.BoldRightValue) ? subFont : titleFont,
                        new Rectangle(Width - 115, y, 115, 18),
                        (string.IsNullOrEmpty(item.SubLabel) && !item.BoldRightValue) ? VaultifyTheme.TextSecondary : VaultifyTheme.TextPrimary,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter
                    );

                    bool hasSub = !string.IsNullOrEmpty(item.SubLabel);
                    int barRight = hasSub ? Width - 42 : Width;
                    int barW = Math.Max(30, barRight);
                    Rectangle track = new Rectangle(0, y + 22, barW, 6);

                    using (GraphicsPath tp = VaultifyTheme.CreateRoundRectPath(track, 3))
                    {
                        e.Graphics.FillPath(trackBrush, tp);
                    }

                    int fillW = Math.Max(6, (int)(barW * Math.Max(0.02, Math.Min(1.0, item.Ratio))));
                    Rectangle fillRect = new Rectangle(0, y + 22, fillW, 6);
                    Color barColor = VaultifyTheme.PrimaryTeal;
                    if (!string.IsNullOrWhiteSpace(item.BarColorHex))
                    {
                        try { barColor = ColorTranslator.FromHtml(item.BarColorHex); } catch { }
                    }
                    using (GraphicsPath fp = VaultifyTheme.CreateRoundRectPath(fillRect, 3))
                    using (Brush customFill = new SolidBrush(barColor))
                    {
                        e.Graphics.FillPath(item.BarColorHex == null ? fillBrush : customFill, fp);
                    }

                    if (hasSub)
                    {
                        TextRenderer.DrawText(
                            e.Graphics,
                            item.SubLabel,
                            subFont,
                            new Rectangle(Width - 40, y + 16, 40, 16),
                            VaultifyTheme.TextMuted,
                            TextFormatFlags.Right | TextFormatFlags.VerticalCenter
                        );
                    }
                }
            }
        }
    }

    public class TableColumnDef
    {
        public string Header { get; set; }
        public float Weight { get; set; }
        public bool RightAlign { get; set; }
        public bool IsBold { get; set; }
        public bool IsStatusPill { get; set; }
    }

    public class TableRowData
    {
        public string[] Cells { get; set; }
        public object Tag { get; set; }
    }

    public class DashboardTableControl : Control
    {
        private List<TableColumnDef> columns = new List<TableColumnDef>();
        private List<TableRowData> rows = new List<TableRowData>();
        private int hoveredRow = -1;

        public event EventHandler<TableRowData> RowClicked;

        public List<TableColumnDef> Columns
        {
            get { return columns; }
            set { columns = value ?? new List<TableColumnDef>(); Invalidate(); }
        }

        public List<TableRowData> Rows
        {
            get { return rows; }
            set { rows = value ?? new List<TableRowData>(); hoveredRow = -1; Invalidate(); }
        }

        public int HeaderHeight { get; set; } = 32;
        public int RowHeight { get; set; } = 42;

        public DashboardTableControl()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true
            );
            BackColor = Color.White;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = -1;
            if (e.Y >= HeaderHeight)
            {
                int cand = (e.Y - HeaderHeight) / RowHeight;
                if (cand >= 0 && cand < rows.Count) idx = cand;
            }
            if (idx != hoveredRow)
            {
                hoveredRow = idx;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoveredRow != -1)
            {
                hoveredRow = -1;
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Y >= HeaderHeight)
            {
                int idx = (e.Y - HeaderHeight) / RowHeight;
                if (idx >= 0 && idx < rows.Count)
                {
                    RowClicked?.Invoke(this, rows[idx]);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(BackColor);

            if (columns.Count == 0) return;

            float totalWeight = 0f;
            foreach (var c in columns) totalWeight += c.Weight;
            if (totalWeight <= 0f) totalWeight = columns.Count;

            int[] colX = new int[columns.Count];
            int[] colW = new int[columns.Count];
            float curX = 0f;
            for (int i = 0; i < columns.Count; i++)
            {
                colX[i] = (int)curX;
                float w = (columns[i].Weight / totalWeight) * Width;
                colW[i] = (i == columns.Count - 1) ? Width - colX[i] : (int)w;
                curX += w;
            }

            // Header bar
            Rectangle headerRect = new Rectangle(0, 0, Width, HeaderHeight);
            using (GraphicsPath hp = VaultifyTheme.CreateRoundRectPath(headerRect, 6))
            using (Brush hb = new SolidBrush(VaultifyTheme.TableHeaderBg))
            {
                e.Graphics.FillPath(hb, hp);
            }

            using (Font hFont = new Font("Segoe UI", 8f, FontStyle.Regular))
            {
                for (int i = 0; i < columns.Count; i++)
                {
                    Rectangle cr = new Rectangle(colX[i] + 10, 0, Math.Max(10, colW[i] - 20), HeaderHeight);
                    TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
                    flags |= columns[i].RightAlign ? TextFormatFlags.Right : TextFormatFlags.Left;
                    TextRenderer.DrawText(e.Graphics, columns[i].Header, hFont, cr, VaultifyTheme.TextMuted, flags);
                }
            }

            if (rows.Count == 0)
            {
                using (Font emptyFont = new Font("Segoe UI", 9f))
                {
                    TextRenderer.DrawText(
                        e.Graphics,
                        "No matching records found.",
                        emptyFont,
                        new Rectangle(0, HeaderHeight, Width, Math.Max(40, Height - HeaderHeight)),
                        VaultifyTheme.TextMuted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    );
                }
                return;
            }

            using (Font cellFont = new Font("Segoe UI", 8.75f))
            using (Font cellBoldFont = new Font("Segoe UI", 8.75f, FontStyle.Bold))
            using (Font pillFont = new Font("Segoe UI", 7.75f, FontStyle.Bold))
            using (Pen divPen = new Pen(VaultifyTheme.RowDivider, 1f))
            {
                for (int r = 0; r < rows.Count; r++)
                {
                    int y = HeaderHeight + r * RowHeight;
                    if (y >= Height) break;

                    if (r == hoveredRow)
                    {
                        using (Brush hoverB = new SolidBrush(VaultifyTheme.RowHoverBg))
                        {
                            e.Graphics.FillRectangle(hoverB, 0, y, Width, RowHeight);
                        }
                    }

                    if (r > 0)
                    {
                        e.Graphics.DrawLine(divPen, 0, y, Width, y);
                    }

                    var rowData = rows[r];
                    for (int c = 0; c < columns.Count && c < rowData.Cells.Length; c++)
                    {
                        var col = columns[c];
                        string val = rowData.Cells[c] ?? "";
                        Rectangle cr = new Rectangle(colX[c] + 10, y, Math.Max(10, colW[c] - 20), RowHeight);

                        if (col.IsStatusPill)
                        {
                            bool isAmber = (val.IndexOf("review", StringComparison.OrdinalIgnoreCase) >= 0 &&
                                            !val.Equals("Reviewed", StringComparison.OrdinalIgnoreCase)) ||
                                           val.Equals("Inactive", StringComparison.OrdinalIgnoreCase);
                            Color pillBg = isAmber ? VaultifyTheme.AmberPillBg : VaultifyTheme.SoftMintBg;
                            Color pillFg = isAmber ? VaultifyTheme.AmberText : VaultifyTheme.PrimaryTeal;

                            Size txtSize = TextRenderer.MeasureText(val, pillFont);
                            int pillW = Math.Min(cr.Width, txtSize.Width + 14);
                            int pillH = 22;
                            Rectangle pillRect = new Rectangle(cr.Left, y + (RowHeight - pillH) / 2, pillW, pillH);

                            using (GraphicsPath pp = VaultifyTheme.CreateRoundRectPath(pillRect, 6))
                            using (Brush pb = new SolidBrush(pillBg))
                            {
                                e.Graphics.FillPath(pb, pp);
                            }

                            TextRenderer.DrawText(
                                e.Graphics,
                                val,
                                pillFont,
                                pillRect,
                                pillFg,
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                            );
                        }
                        else
                        {
                            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
                            flags |= col.RightAlign ? TextFormatFlags.Right : TextFormatFlags.Left;
                            TextRenderer.DrawText(
                                e.Graphics,
                                val,
                                col.IsBold ? cellBoldFont : cellFont,
                                cr,
                                VaultifyTheme.TextPrimary,
                                flags
                            );
                        }
                    }
                }
            }
        }
    }

    public class SearchBoxPanel : RoundedPanel
    {
        private TextBox innerBox;
        private string placeholder = "Search...";
        private bool isPlaceholder = true;

        public event EventHandler SearchTextChanged;

        public string Placeholder
        {
            get { return placeholder; }
            set
            {
                placeholder = value ?? "";
                if (isPlaceholder)
                {
                    innerBox.Text = placeholder;
                }
            }
        }

        public string SearchText
        {
            get { return isPlaceholder ? "" : innerBox.Text.Trim(); }
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    isPlaceholder = true;
                    innerBox.ForeColor = VaultifyTheme.TextMuted;
                    innerBox.Text = placeholder;
                }
                else
                {
                    isPlaceholder = false;
                    innerBox.ForeColor = VaultifyTheme.TextPrimary;
                    innerBox.Text = value;
                }
            }
        }

        public void FocusInput()
        {
            innerBox.Focus();
        }

        public SearchBoxPanel()
        {
            FillColor = Color.FromArgb(247, 249, 250);
            BorderColor = VaultifyTheme.CardBorder;
            CornerRadius = 8;
            Size = new Size(400, 34);

            innerBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(247, 249, 250),
                ForeColor = VaultifyTheme.TextMuted,
                Font = new Font("Segoe UI", 9f),
                Location = new Point(34, 8),
                Width = Width - 44,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                Text = placeholder
            };

            innerBox.GotFocus += (s, e) =>
            {
                if (isPlaceholder)
                {
                    isPlaceholder = false;
                    innerBox.Text = "";
                    innerBox.ForeColor = VaultifyTheme.TextPrimary;
                }
            };

            innerBox.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(innerBox.Text))
                {
                    isPlaceholder = true;
                    innerBox.Text = placeholder;
                    innerBox.ForeColor = VaultifyTheme.TextMuted;
                }
            };

            innerBox.TextChanged += (s, e) =>
            {
                if (!isPlaceholder)
                {
                    SearchTextChanged?.Invoke(this, EventArgs.Empty);
                }
                else if (innerBox.Focused)
                {
                    SearchTextChanged?.Invoke(this, EventArgs.Empty);
                }
            };

            Controls.Add(innerBox);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            VectorIcons.DrawIcon(e.Graphics, "search", new Rectangle(11, (Height - 14) / 2, 14, 14), VaultifyTheme.TextMuted);
        }
    }
}
