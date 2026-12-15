using System.Drawing.Drawing2D;

namespace WXPDA.Ui;

internal enum HmiIcon { Cube, Boxes, Scan, Tag, Bookmark, Rows, Empty, Check, Error, Info, Play, Refresh, History }

internal static class HmiArt
{
    public static GraphicsPath Rounded(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Max(1, Math.Min(2 * radius, Math.Min(r.Width, r.Height)));
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void Draw(Graphics g, HmiIcon icon, Rectangle rect, Color color)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(rect.X, rect.Y);
        g.ScaleTransform(rect.Width / 32f, rect.Height / 32f);
        using var pen = new Pen(color, icon == HmiIcon.Empty ? 1 : 2)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        using var fill = new SolidBrush(color);
        void Line(params Point[] pts) => g.DrawLines(pen, pts);
        void Cube(int x, int y, int s)
        {
            int h = s / 2;
            Line(new(x, y), new(x + s, y + h), new(x + s, y + 3 * h), new(x, y + 4 * h), new(x - s, y + 3 * h), new(x - s, y + h), new(x, y));
            Line(new(x - s, y + h), new(x, y + s), new(x + s, y + h));
            Line(new(x, y + s), new(x, y + 4 * h));
        }
        switch (icon)
        {
            case HmiIcon.Cube: Cube(16, 2, 14); Line(new(9, 6), new(23, 13)); break;
            case HmiIcon.Boxes: Cube(16, 2, 7); Cube(9, 12, 7); Cube(23, 12, 7); break;
            case HmiIcon.Tag:
                Line(new(3, 17), new(17, 3), new(29, 3), new(29, 15), new(15, 29), new(3, 17));
                g.FillEllipse(fill, 21, 7, 5, 5);
                break;
            case HmiIcon.Bookmark:
                Line(new(6, 29), new(6, 3), new(26, 3), new(26, 29), new(16, 21), new(6, 29));
                Line(new(13, 10), new(19, 10)); break;
            case HmiIcon.Scan:
                Line(new(2, 9), new(2, 3), new(9, 3)); Line(new(23, 3), new(30, 3), new(30, 9));
                Line(new(2, 23), new(2, 29), new(9, 29)); Line(new(23, 29), new(30, 29), new(30, 23));
                Line(new(10, 11), new(22, 11)); Line(new(5, 16), new(27, 16)); Line(new(10, 21), new(22, 21)); break;
            case HmiIcon.Rows:
                for (int y = 6; y <= 26; y += 10)
                {
                    g.DrawEllipse(pen, 2, y - 2, 4, 4);
                    Line(new(12, y), new(30, y));
                }
                break;
            case HmiIcon.Empty:
                Line(new(4, 19), new(4, 26), new(16, 30), new(28, 26), new(28, 19));
                Line(new(4, 11), new(16, 8), new(28, 11), new(16, 15), new(4, 11), new(1, 17), new(13, 20), new(16, 15), new(19, 20), new(31, 17), new(28, 11));
                Line(new(16, 19), new(16, 30)); Line(new(16, 1), new(16, 4));
                Line(new(8, 3), new(10, 5)); Line(new(24, 3), new(22, 5)); break;
            case HmiIcon.Play:
                g.FillPolygon(fill, new Point[] { new(6, 2), new(29, 16), new(6, 30) }); break;
            case HmiIcon.History:
                g.DrawEllipse(pen, 3, 3, 26, 26); Line(new(16, 8), new(16, 16), new(22, 19)); break;
            case HmiIcon.Refresh:
                g.DrawArc(pen, 3, 3, 26, 26, 15, 310); Line(new(27, 2), new(27, 10), new(19, 10)); break;
            default:
                g.DrawEllipse(pen, 2, 2, 28, 28);
                if (icon == HmiIcon.Check) Line(new(9, 16), new(14, 21), new(23, 11));
                else if (icon == HmiIcon.Error)
                {
                    Line(new(10, 10), new(22, 22)); Line(new(10, 22), new(22, 10));
                }
                else
                {
                    g.FillEllipse(fill, 14, 7, 4, 4); Line(new(16, 15), new(16, 24));
                }
                break;
        }
        g.Restore(state);
    }
}

internal sealed class HmiFeedback : Label
{
    public HmiIcon Icon { get; set; }

    protected override void OnPaint(PaintEventArgs e)
    {
        var color = Color.FromArgb(ForeColor.R * 2 / 3, ForeColor.G * 2 / 3, ForeColor.B * 2 / 3);
        int size = Math.Min(Height * 2 / 3, Font.Height * 5 / 4);
        int gap = size / 2;
        int textWidth = TextRenderer.MeasureText(Text, Font).Width;
        var area = ClientRectangle;
        if (textWidth + size + gap < Width)
        {
            int left = (Width - textWidth - size - gap) / 2;
            HmiArt.Draw(e.Graphics, Icon, new Rectangle(left, (Height - size) / 2, size, size), color);
            area.X = left + size + gap;
            area.Width = textWidth;
        }
        TextRenderer.DrawText(e.Graphics, Text, Font, area, color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
            TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
    }
}

internal sealed class HmiPanel : Panel
{
    public Color Surface { get; set; }
    public Color Edge { get; set; }
    public int Radius { get; set; }

    public HmiPanel(Color background, Color surface, Color edge, int radius)
    {
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        BackColor = background;
        Surface = surface;
        Edge = edge;
        Radius = radius;
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 3 || Height < 3) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = HmiArt.Rounded(new RectangleF(0.75f, 0.75f, Width - 1.5f, Height - 1.5f), Radius);
        using var brush = new SolidBrush(Surface);
        using var pen = new Pen(Edge, Math.Max(1, DeviceDpi / 96f));
        g.FillPath(brush, path);
        g.DrawPath(pen, path);
        base.OnPaint(e);
    }
}

internal sealed class HmiButton : Button
{
    public HmiIcon Icon { get; init; }
    public Color Surface { get; set; }
    public Color Edge { get; set; }
    public int Radius { get; set; }
    private bool hover;

    public HmiButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Height < 4 || Width < 4) return;
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var shape = HmiArt.Rounded(new RectangleF(1, 1, Width - 2, Height - 2), Radius);
        bool enabled = Enabled;
        Color disabledSurface = Color.FromArgb(229, 231, 235);
        Color disabledEdge = Color.FromArgb(156, 163, 175);
        Color disabledContent = Color.FromArgb(107, 114, 128);
        Color surface = enabled
            ? hover ? ControlPaint.Light(Surface, 0.12f) : Surface
            : disabledSurface;
        Color edge = enabled ? Edge : disabledEdge;
        Color content = enabled ? ForeColor : disabledContent;
        using var pen = new Pen(edge);
        using var brush = new SolidBrush(surface);
        g.FillPath(brush, shape);
        g.DrawPath(pen, shape);
        int iconSize = Math.Min(Font.Height, Height * 2 / 3);
        int total = TextRenderer.MeasureText(Text, Font).Width + iconSize * 4 / 3;
        int x = Math.Max(1, (Width - total) / 2);
        if (total <= Width)
        {
            HmiArt.Draw(g, Icon, new Rectangle(x, (Height - iconSize) / 2, iconSize, iconSize), content);
            x += iconSize * 4 / 3;
        }
        TextRenderer.DrawText(g, Text, Font, new Rectangle(x, 0, Width - x, Height), content,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -4, -4));
    }
}
