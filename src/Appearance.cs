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
    public static readonly Color Page = Color.FromArgb(14, 17, 20);
    public static readonly Color Card = Color.FromArgb(24, 29, 33);
    public static readonly Color Side = Color.FromArgb(18, 22, 25);
    public static readonly Color Raised = Color.FromArgb(45, 55, 60);
    public static readonly Color ControlFill = Color.FromArgb(34, 41, 46);
    public static readonly Color Rule = Color.FromArgb(46, 55, 60);
    public static readonly Color RuleStrong = Color.FromArgb(67, 82, 90);

    // 文字：Ink 用于标题与数值，Body 用于正文，Muted 用于说明，Faint 用于占位
    public static readonly Color Ink = Color.FromArgb(244, 247, 248);
    public static readonly Color Body = Color.FromArgb(208, 218, 221);
    public static readonly Color Muted = Color.FromArgb(156, 172, 179);
    public static readonly Color Faint = Color.FromArgb(133, 150, 158);
    public static readonly Color Disabled = Color.FromArgb(99, 117, 139);

    // 语义色
    public static readonly Color Accent = Color.FromArgb(108, 235, 189);
    public static readonly Color Pale = Color.FromArgb(26, 61, 51);
    public static readonly Color Success = Color.FromArgb(102, 228, 176);
    public static readonly Color Warn = Color.FromArgb(255, 197, 126);
    public static readonly Color Danger = Color.FromArgb(255, 150, 142);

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

    sealed class ButtonState { public bool Wired, Active, Primary; }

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
        if (b.Dock != DockStyle.Fill && (!(b is StudioButton)||!((StudioButton)b).TabStyle)) b.Height = 34;
        b.Cursor = Cursors.Hand;
        Repaint(b);
    }

    public static void Primary(Button b) {
        Button(b, true);
        states.GetOrCreateValue(b).Primary = true;
        Repaint(b);
    }

    static void Repaint(Button b) {
        ButtonState s;
        if (!states.TryGetValue(b, out s)) return;
        var custom = b as StudioButton;
        bool nav = custom != null && custom.Navigation;
        b.BackColor = !b.Enabled ? ControlFill : s.Primary ? Accent : s.Active ? Pale : nav ? Side : ControlFill;
        b.ForeColor = !b.Enabled ? Disabled : s.Primary ? Page : s.Active ? Accent : nav ? Body : Ink;
        b.FlatAppearance.MouseOverBackColor = s.Primary ? Mix(Accent, Color.White, .16f) : s.Active ? Mix(Pale, Accent, .08f) : Raised;
        b.FlatAppearance.MouseDownBackColor = s.Primary ? Mix(Accent, Card, .12f) : Pale;
        b.Invalidate();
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
