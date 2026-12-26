using System.Drawing.Drawing2D;

namespace DeXLauncher;

internal static class Theme
{
    public static readonly Color BgMain = ColorTranslator.FromHtml("#181A1F");
    public static readonly Color BgCard = ColorTranslator.FromHtml("#22252C");
    public static readonly Color BgInput = ColorTranslator.FromHtml("#181A1F");
    public static readonly Color Border = ColorTranslator.FromHtml("#303540");
    public static readonly Color Primary = ColorTranslator.FromHtml("#3B82F6");
    public static readonly Color PrimaryHover = ColorTranslator.FromHtml("#2563EB");
    public static readonly Color PrimaryPressed = ColorTranslator.FromHtml("#1D4ED8");
    public static readonly Color Secondary = ColorTranslator.FromHtml("#2C313C");
    public static readonly Color SecondaryHover = ColorTranslator.FromHtml("#373D4B");
    public static readonly Color ToggleOff = ColorTranslator.FromHtml("#3A3F4B");
    public static readonly Color TextPrimary = ColorTranslator.FromHtml("#F3F4F6");
    public static readonly Color TextSecondary = ColorTranslator.FromHtml("#9CA3AF");
    public static readonly Color TextMuted = ColorTranslator.FromHtml("#6B7280");
    public static readonly Color Success = ColorTranslator.FromHtml("#22C55E");
    public static readonly Color SuccessBg = ColorTranslator.FromHtml("#143322");
    public static readonly Color Warning = ColorTranslator.FromHtml("#F59E0B");
    public static readonly Color WarningBg = ColorTranslator.FromHtml("#362811");
    public static readonly Color Error = ColorTranslator.FromHtml("#EF4444");
    public static readonly Color ErrorBg = ColorTranslator.FromHtml("#3A191B");
    public static readonly Color NeutralBadgeBg = ColorTranslator.FromHtml("#282C35");

    public static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
    {
        GraphicsPath path = new();
        float d = Math.Max(1f, radius * 2f);
        if (d > bounds.Width) d = bounds.Width;
        if (d > bounds.Height) d = bounds.Height;

        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

internal sealed class RoundedCard : Panel
{
    public int CornerRadius { get; set; } = 12;
    public Color FillColor { get; set; } = Theme.BgCard;
    public Color BorderColor { get; set; } = Theme.Border;

    public RoundedCard()
    {
        DoubleBuffered = true;
        BackColor = Theme.BgMain;
        Padding = new Padding(16);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Theme.BgMain);

        RectangleF rect = new(0.5f, 0.5f, Width - 2f, Height - 2f);
        using GraphicsPath path = Theme.CreateRoundedRect(rect, CornerRadius);
        using SolidBrush fill = new(FillColor);
        using Pen border = new(BorderColor, 1f);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(border, path);
    }
}

internal sealed class RoundedButton : Button
{
    private bool _hovered;
    private bool _pressed;

    public int CornerRadius { get; set; } = 8;
    public Color NormalColor { get; set; } = Theme.Primary;
    public Color HoverColor { get; set; } = Theme.PrimaryHover;
    public Color PressedColor { get; set; } = Theme.PrimaryPressed;
    public Color BorderColor { get; set; } = Color.Transparent;

    public RoundedButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        ForeColor = Theme.TextPrimary;
        BackColor = Theme.BgCard;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        if (mevent.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }
        base.OnMouseDown(mevent);
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(mevent);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor == Color.Transparent ? Theme.BgMain : (Parent is RoundedCard rc ? rc.FillColor : Parent?.BackColor ?? Theme.BgMain));

        Color bg = !Enabled
            ? Color.FromArgb(45, 50, 60)
            : _pressed ? PressedColor : _hovered ? HoverColor : NormalColor;

        Color fg = Enabled ? ForeColor : Theme.TextMuted;

        RectangleF rect = new(0.5f, 0.5f, Width - 2f, Height - 2f);
        using GraphicsPath path = Theme.CreateRoundedRect(rect, CornerRadius);
        using SolidBrush fill = new(bg);
        e.Graphics.FillPath(fill, path);

        if (BorderColor != Color.Transparent)
        {
            using Pen border = new(BorderColor, 1f);
            e.Graphics.DrawPath(border, path);
        }

        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            new Rectangle(0, 0, Width, Height),
            fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }
}

internal sealed class ToggleSwitch : Control
{
    private bool _checked;
    private bool _hovered;

    public event EventHandler? CheckedChanged;

    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public ToggleSwitch()
    {
        Size = new Size(44, 24);
        Cursor = Cursors.Hand;
        TabStop = true;
        BackColor = Theme.BgCard;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
    }

    protected override void OnClick(EventArgs e)
    {
        if (Enabled)
        {
            Checked = !Checked;
        }
        base.OnClick(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
        {
            Checked = !Checked;
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color clearColor = Parent is RoundedCard rc ? rc.FillColor : BackColor;
        e.Graphics.Clear(clearColor);

        float trackHeight = Height - 2f;
        float radius = trackHeight / 2f;
        RectangleF trackRect = new(0.5f, 1f, Width - 2f, trackHeight);

        Color trackColor = !Enabled
            ? Color.FromArgb(42, 46, 54)
            : _checked
                ? (_hovered ? Theme.PrimaryHover : Theme.Primary)
                : (_hovered ? ColorTranslator.FromHtml("#4B5262") : Theme.ToggleOff);

        using GraphicsPath trackPath = Theme.CreateRoundedRect(trackRect, radius);
        using SolidBrush trackBrush = new(trackColor);
        e.Graphics.FillPath(trackBrush, trackPath);

        float knobSize = trackHeight - 6f;
        float knobX = _checked ? trackRect.Right - knobSize - 3f : trackRect.X + 3f;
        float knobY = trackRect.Y + 3f;
        using SolidBrush knobBrush = new(Enabled ? Color.White : Theme.TextMuted);
        e.Graphics.FillEllipse(knobBrush, knobX, knobY, knobSize, knobSize);

        if (Focused)
        {
            using Pen focusPen = new(Color.FromArgb(140, Theme.Primary), 1f);
            e.Graphics.DrawPath(focusPen, trackPath);
        }
    }
}

internal enum BadgeTone
{
    Neutral,
    Success,
    Warning,
    Error
}

internal sealed class StatusPill : Control
{
    private BadgeTone _tone = BadgeTone.Neutral;

    public BadgeTone Tone
    {
        get => _tone;
        set
        {
            _tone = value;
            Invalidate();
        }
    }

    public StatusPill()
    {
        DoubleBuffered = true;
        BackColor = Theme.BgMain;
        Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        Size = new Size(210, 26);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public void UpdateStatus(string text, BadgeTone tone)
    {
        Text = text;
        _tone = tone;
        Size measured = TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        Width = Math.Clamp(measured.Width + 32, 118, 340);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Theme.BgMain);

        (Color bg, Color fg) = _tone switch
        {
            BadgeTone.Success => (Theme.SuccessBg, Theme.Success),
            BadgeTone.Warning => (Theme.WarningBg, Theme.Warning),
            BadgeTone.Error => (Theme.ErrorBg, Theme.Error),
            _ => (Theme.NeutralBadgeBg, Theme.TextSecondary)
        };

        RectangleF rect = new(0.5f, 0.5f, Width - 2f, Height - 2f);
        using GraphicsPath path = Theme.CreateRoundedRect(rect, (Height - 2f) / 2f);
        using SolidBrush fill = new(bg);
        using Pen border = new(Color.FromArgb(65, fg), 1f);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(border, path);

        using SolidBrush dot = new(fg);
        float dotSize = 7f;
        e.Graphics.FillEllipse(dot, 11f, (Height - dotSize) / 2f, dotSize, dotSize);

        Rectangle textRect = new(22, 0, Width - 28, Height);
        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            textRect,
            fg,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}
