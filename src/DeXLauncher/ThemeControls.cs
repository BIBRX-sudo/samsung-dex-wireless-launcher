using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace DeXLauncher;

internal static class Theme
{
    public static readonly Color BgMain = ColorTranslator.FromHtml("#181A1F");
    public static readonly Color BgCard = ColorTranslator.FromHtml("#22252C");
    public static readonly Color BgControl = ColorTranslator.FromHtml("#2A2E37");
    public static readonly Color BgControlHover = ColorTranslator.FromHtml("#333845");
    public static readonly Color Border = ColorTranslator.FromHtml("#323744");
    public static readonly Color BorderSubtle = ColorTranslator.FromHtml("#3A3F4B");
    public static readonly Color Primary = ColorTranslator.FromHtml("#3B82F6");
    public static readonly Color PrimaryHover = ColorTranslator.FromHtml("#2563EB");
    public static readonly Color PrimaryPressed = ColorTranslator.FromHtml("#1D4ED8");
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

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public static void ApplyWindows11DarkFrame(IntPtr handle, bool roundedCorners = true)
    {
        try
        {
            int useDark = 1;
            int hr = DwmSetWindowAttribute(handle, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, ref useDark, sizeof(int));
            if (hr != 0)
            {
                DwmSetWindowAttribute(handle, 19 /* Legacy Win10 dark title bar */, ref useDark, sizeof(int));
            }

            if (roundedCorners)
            {
                int roundPref = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(handle, 33 /* DWMWA_WINDOW_CORNER_PREFERENCE */, ref roundPref, sizeof(int));
            }
        }
        catch
        {
            // Ignore on older OS versions without DWM attribute support.
        }
    }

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

internal sealed class HeaderIconBadge : Control
{
    public Icon? BadgeIcon { get; set; }

    public HeaderIconBadge()
    {
        Size = new Size(42, 42);
        BackColor = Theme.BgMain;
        DoubleBuffered = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.Clear(Parent?.BackColor ?? Theme.BgMain);

        if (BadgeIcon is not null)
        {
            e.Graphics.DrawIcon(BadgeIcon, new Rectangle(0, 0, Width, Height));
            return;
        }

        // Fallback vector badge if app icon could not be extracted.
        RectangleF rect = new(0.5f, 0.5f, Width - 2f, Height - 2f);
        using GraphicsPath path = Theme.CreateRoundedRect(rect, 10f);
        using SolidBrush fill = new(Theme.Primary);
        e.Graphics.FillPath(fill, path);
        TextRenderer.DrawText(
            e.Graphics,
            "D",
            new Font("Segoe UI Semibold", 15f, FontStyle.Bold),
            new Rectangle(0, 0, Width, Height),
            Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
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

internal sealed class RoundedTextBox : Control
{
    private readonly TextBox _inner;
    private bool _focused;

    public int CornerRadius { get; set; } = 8;

    [AllowNull]
    public override string Text
    {
        get => _inner.Text;
        set => _inner.Text = value ?? string.Empty;
    }

    public string PlaceholderText
    {
        get => _inner.PlaceholderText;
        set => _inner.PlaceholderText = value;
    }

    public int MaxLength
    {
        get => _inner.MaxLength;
        set => _inner.MaxLength = value;
    }

    public RoundedTextBox()
    {
        Size = new Size(240, 36);
        BackColor = Theme.BgCard;
        Cursor = Cursors.IBeam;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        _inner = new TextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = Theme.BgControl,
            ForeColor = Theme.TextPrimary,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular)
        };

        _inner.GotFocus += (_, _) =>
        {
            _focused = true;
            Invalidate();
        };
        _inner.LostFocus += (_, _) =>
        {
            _focused = false;
            Invalidate();
        };
        _inner.TextChanged += (_, e) => OnTextChanged(e);
        _inner.FontChanged += (_, _) => LayoutInnerTextBox();

        Controls.Add(_inner);
        LayoutInnerTextBox();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        if (_inner is not null)
        {
            _inner.Font = Font;
            LayoutInnerTextBox();
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutInnerTextBox();
    }

    protected override void OnClick(EventArgs e)
    {
        _inner.Focus();
        base.OnClick(e);
    }

    private void LayoutInnerTextBox()
    {
        if (_inner is null) return;
        int padX = 11;
        int textH = TextRenderer.MeasureText("Ag", _inner.Font).Height;
        int y = Math.Max(4, (Height - textH) / 2);
        _inner.SetBounds(padX, y, Math.Max(20, Width - padX * 2), Math.Max(14, textH));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color parentBg = Parent is RoundedCard rc ? rc.FillColor : (Parent?.BackColor ?? Theme.BgCard);
        e.Graphics.Clear(parentBg);

        RectangleF rect = _focused
            ? new RectangleF(1f, 1f, Width - 3f, Height - 3f)
            : new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);

        using GraphicsPath path = Theme.CreateRoundedRect(rect, CornerRadius);
        using SolidBrush fill = new(Theme.BgControl);
        using Pen border = new(_focused ? Theme.Primary : Theme.BorderSubtle, _focused ? 1.6f : 1f);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(border, path);
    }
}

internal sealed class DarkDropdown : Control
{
    private readonly List<string> _items = [];
    private int _selectedIndex = -1;
    private bool _hovered;
    private bool _open;
    private ToolStripDropDown? _popup;

    public event EventHandler? SelectedIndexChanged;

    public int CornerRadius { get; set; } = 8;

    public IReadOnlyList<string> Items => _items;

    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (_items.Count == 0)
            {
                _selectedIndex = -1;
                Invalidate();
                return;
            }
            int clamped = Math.Clamp(value, 0, _items.Count - 1);
            if (_selectedIndex == clamped) return;
            _selectedIndex = clamped;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public string SelectedItem =>
        _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : string.Empty;

    public DarkDropdown()
    {
        Size = new Size(320, 36);
        BackColor = Theme.BgCard;
        ForeColor = Theme.TextPrimary;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        Cursor = Cursors.Hand;
        TabStop = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
    }

    public void SetItems(IEnumerable<string> items, int initialIndex = 0)
    {
        _items.Clear();
        _items.AddRange(items);
        _selectedIndex = _items.Count > 0 ? Math.Clamp(initialIndex, 0, _items.Count - 1) : -1;
        Invalidate();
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

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnClick(EventArgs e)
    {
        Focus();
        if (_open)
        {
            _popup?.Close();
        }
        else
        {
            ShowPopup();
        }
        base.OnClick(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Down && _selectedIndex < _items.Count - 1)
        {
            SelectedIndex++;
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Up && _selectedIndex > 0)
        {
            SelectedIndex--;
            e.Handled = true;
        }
        else if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            ShowPopup();
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    private void ShowPopup()
    {
        if (_items.Count == 0) return;

        int rowHeight = Math.Max(34, TextRenderer.MeasureText("Ag", Font).Height + 16);
        int popupHeight = _items.Count * rowHeight + 8;

        DropdownPopupPanel listPanel = new(_items, _selectedIndex, Font, rowHeight)
        {
            Size = new Size(Width, popupHeight)
        };

        ToolStripControlHost host = new(listPanel)
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            AutoSize = false,
            Size = listPanel.Size
        };

        _popup = new ToolStripDropDown
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            DropShadowEnabled = true,
            BackColor = Theme.BgControl
        };
        _popup.Items.Add(host);

        listPanel.ItemChosen += (_, idx) =>
        {
            SelectedIndex = idx;
            _popup?.Close();
        };

        _popup.Opened += (_, _) =>
        {
            _open = true;
            Theme.ApplyWindows11DarkFrame(_popup.Handle, roundedCorners: true);
            Invalidate();
        };
        _popup.Closed += (_, _) =>
        {
            _open = false;
            Invalidate();
        };

        _popup.Show(this, new Point(0, Height + 4));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color parentBg = Parent is RoundedCard rc ? rc.FillColor : (Parent?.BackColor ?? Theme.BgCard);
        e.Graphics.Clear(parentBg);

        bool active = _open || Focused;
        RectangleF rect = active
            ? new RectangleF(1f, 1f, Width - 3f, Height - 3f)
            : new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);

        Color fillColor = _hovered && !_open ? Theme.BgControlHover : Theme.BgControl;
        Color borderColor = active ? Theme.Primary : Theme.BorderSubtle;

        using GraphicsPath path = Theme.CreateRoundedRect(rect, CornerRadius);
        using SolidBrush fill = new(fillColor);
        using Pen border = new(borderColor, active ? 1.5f : 1f);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(border, path);

        Rectangle textRect = new(12, 0, Math.Max(20, Width - 42), Height);
        TextRenderer.DrawText(
            e.Graphics,
            SelectedItem,
            Font,
            textRect,
            ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        // Draw crisp modern chevron
        float cx = Width - 20f;
        float cy = Height / 2f;
        using Pen chevronPen = new(active ? Theme.Primary : Theme.TextSecondary, 1.8f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        if (_open)
        {
            e.Graphics.DrawLines(chevronPen, [new PointF(cx - 5f, cy + 2.5f), new PointF(cx, cy - 2.5f), new PointF(cx + 5f, cy + 2.5f)]);
        }
        else
        {
            e.Graphics.DrawLines(chevronPen, [new PointF(cx - 5f, cy - 2f), new PointF(cx, cy + 3f), new PointF(cx + 5f, cy - 2f)]);
        }
    }

    private sealed class DropdownPopupPanel : Control
    {
        private readonly List<string> _items;
        private readonly int _selectedIndex;
        private readonly int _rowHeight;
        private int _hoverIndex = -1;

        public event EventHandler<int>? ItemChosen;

        public DropdownPopupPanel(List<string> items, int selectedIndex, Font font, int rowHeight)
        {
            _items = items;
            _selectedIndex = selectedIndex;
            _rowHeight = rowHeight;
            Font = font;
            BackColor = Theme.BgControl;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int relY = e.Y - 4;
            int idx = relY < 0 ? -1 : relY / _rowHeight;
            if (idx >= _items.Count) idx = -1;
            if (_hoverIndex != idx)
            {
                _hoverIndex = idx;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hoverIndex = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int relY = e.Y - 4;
            int idx = relY < 0 ? -1 : relY / _rowHeight;
            if (idx >= 0 && idx < _items.Count)
            {
                ItemChosen?.Invoke(this, idx);
            }
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Theme.BgControl);

            using Pen border = new(Theme.BorderSubtle, 1f);
            e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);

            for (int i = 0; i < _items.Count; i++)
            {
                int y = 4 + i * _rowHeight;
                Rectangle rowRect = new(4, y, Width - 8, _rowHeight);

                if (i == _hoverIndex || i == _selectedIndex)
                {
                    using GraphicsPath rowPath = Theme.CreateRoundedRect(rowRect, 6f);
                    using SolidBrush rowBrush = new(i == _hoverIndex ? Theme.BgControlHover : Color.FromArgb(40, Theme.Primary));
                    e.Graphics.FillPath(rowBrush, rowPath);
                }

                if (i == _selectedIndex)
                {
                    using SolidBrush accent = new(Theme.Primary);
                    e.Graphics.FillRectangle(accent, rowRect.X + 4, rowRect.Y + 8, 3, rowRect.Height - 16);
                }

                Rectangle textRect = new(rowRect.X + 14, rowRect.Y, rowRect.Width - 20, rowRect.Height);
                TextRenderer.DrawText(
                    e.Graphics,
                    _items[i],
                    Font,
                    textRect,
                    i == _selectedIndex ? Color.White : Theme.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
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
        Color clearBg = Parent is RoundedCard rc ? rc.FillColor : (Parent?.BackColor ?? Theme.BgMain);
        e.Graphics.Clear(clearBg);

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
        Size = new Size(160, 28);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public void UpdateStatus(string text, BadgeTone tone)
    {
        Text = text;
        _tone = tone;
        Size measured = TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        Width = Math.Clamp(measured.Width + 32, 118, 280);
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
        using Pen border = new(Color.FromArgb(70, fg), 1f);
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
