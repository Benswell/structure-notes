using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

// 全部颜色与绘制工具集中在这里，改主题只需要动这一个文件。
// 对外的成员名保持与旧版一致，其余源码不需要改动。
public static class Look {
    public const string UiFamily = "Microsoft YaHei UI";
    public const string MonoFamily = "Consolas";

    // 层次：Page < Side < Card < ControlFill < Raised
    public static readonly Color Page = Color.FromArgb(13, 14, 16);
    public static readonly Color Card = Color.FromArgb(23, 24, 27);
    public static readonly Color Side = Color.FromArgb(11, 12, 14);
    public static readonly Color Raised = Color.FromArgb(40, 42, 48);
    public static readonly Color ControlFill = Color.FromArgb(31, 33, 38);
    public static readonly Color Rule = Color.FromArgb(49, 51, 59);
    public static readonly Color RuleStrong = Color.FromArgb(66, 70, 82);

    // 文字：Ink 用于标题与数值，Body 用于正文，Muted 用于说明，Faint 用于占位
    public static readonly Color Ink = Color.FromArgb(237, 238, 241);
    public static readonly Color Body = Color.FromArgb(198, 201, 211);
    public static readonly Color Muted = Color.FromArgb(166, 170, 182);
    public static readonly Color Faint = Color.FromArgb(116, 120, 134);
    public static readonly Color Disabled = Color.FromArgb(92, 96, 108);

    // 语义色
    public static readonly Color Accent = Color.FromArgb(92, 152, 255);
    public static readonly Color Pale = Color.FromArgb(30, 47, 73);
    public static readonly Color Success = Color.FromArgb(110, 203, 153);
    public static readonly Color Warn = Color.FromArgb(233, 190, 120);
    public static readonly Color Danger = Color.FromArgb(226, 131, 124);

    public static Font Ui(float size, FontStyle style) {
        return new Font(UiFamily, size, style, GraphicsUnit.Point);
    }

    public static Font Mono(float size, FontStyle style) {
        return new Font(MonoFamily, size, style, GraphicsUnit.Point);
    }

    public static Color Mix(Color a, Color b, float t) {
        if (t <= 0) return a;
        if (t >= 1) return b;
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }

    sealed class ButtonState { public bool Wired, Active; }

    static readonly ConditionalWeakTable<Button, ButtonState> states =
        new ConditionalWeakTable<Button, ButtonState>();

    // 同一套按钮样式。区别在于：禁用态现在真的有视觉反馈，
    // 悬停态跟着启用状态走，重复调用不会再叠加事件。
    public static void Button(Button b, bool active) {
        var s = states.GetOrCreateValue(b);
        s.Active = active;
        b.UseVisualStyleBackColor = false;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        if (!s.Wired) {
            s.Wired = true;
            b.EnabledChanged += delegate { Repaint(b); };
        }
        b.Padding = new Padding(8, 0, 8, 0);
        b.Height = 32;
        b.Cursor = Cursors.Hand;
        Repaint(b);
    }

    static void Repaint(Button b) {
        ButtonState s;
        if (!states.TryGetValue(b, out s)) return;
        if (!b.Enabled) {
            b.BackColor = s.Active ? Color.FromArgb(28, 30, 35) : Card;
            b.ForeColor = Disabled;
            b.FlatAppearance.MouseOverBackColor = b.BackColor;
            b.FlatAppearance.MouseDownBackColor = b.BackColor;
            return;
        }
        b.BackColor = s.Active ? Raised : Card;
        b.ForeColor = s.Active ? Ink : Muted;
        b.FlatAppearance.MouseOverBackColor = s.Active ? Color.FromArgb(50, 53, 61) : Raised;
        b.FlatAppearance.MouseDownBackColor = s.Active ? Color.FromArgb(58, 62, 72) : Color.FromArgb(36, 38, 44);
    }

    // 圆角矩形。半径会自动收敛到矩形的一半以内，
    // 旧版在高度小于半径时（细长条、小方块）会画出畸形路径。
    public static GraphicsPath Round(RectangleF r, float k) {
        var p = new GraphicsPath();
        if (r.Width <= 0.01f || r.Height <= 0.01f) return p;
        float d = Math.Min(k, Math.Min(r.Width, r.Height));
        if (d < 1f) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

public class BookHeader : Control {
    public int Step;
    public string Section = "", Heading = "", Intro = "", Kind = "";

    readonly Font title = Look.Ui(22, FontStyle.Bold);
    readonly Font label = Look.Ui(9, FontStyle.Regular);
    readonly Font code = Look.Mono(10, FontStyle.Bold);

    public BookHeader() {
        DoubleBuffered = true;
        Dock = DockStyle.Fill;
        Margin = new Padding(0, 0, 0, 10);
    }

    protected override void Dispose(bool disposing) {
        if (disposing) { title.Dispose(); label.Dispose(); code.Dispose(); }
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Look.Page);

        if (Step > 0 && Width > 440) DrawSteps(g);

        TextRenderer.DrawText(g, Section, label, new Rectangle(1, 1, Width - 10, 20), Look.Muted, TextFormatFlags.Left);
        TextRenderer.DrawText(g, Heading, title, new Rectangle(0, 24, Width - 16, 43), Look.Ink, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(g, Intro, label, new Rectangle(2, 69, Width - 12, 22), Look.Muted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }

    // 三步指针练习。旧版直接用了 Color.LightGreen，和整套配色不搭。
    void DrawSteps(Graphics g) {
        int start = Width - 124, y = 35;
        bool done = Step > 3;
        TextRenderer.DrawText(g, done ? "练习完成" : "指针练习   " + Step + " / 3", label,
            new Rectangle(start, 7, 120, 24), done ? Look.Success : Look.Muted, TextFormatFlags.Right);
        for (int i = 0; i < 3; i++) {
            Color c = i < Step - 1 ? Look.Success : i == Step - 1 ? Look.Accent : Look.Rule;
            using (var pen = new Pen(c, 4)) {
                pen.StartCap = pen.EndCap = LineCap.Round;
                g.DrawLine(pen, start + i * 42, y, start + i * 42 + 32, y);
            }
        }
    }
}
