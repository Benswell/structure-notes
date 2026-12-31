using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

// ---- 高分屏 ----------------------------------------------------------------
// WinForms 默认不声明 DPI 感知，在 125% / 150% 的笔记本上整个窗口会被系统
// 位图拉伸，字是糊的。必须在创建任何窗口之前调用一次。
public static class Dpi {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("shcore.dll")] static extern int SetProcessDpiAwareness(int value);

    public static void Enable() {
        try { if (SetProcessDpiAwareness(1) < 0) Fallback(); }
        catch (DllNotFoundException) { Fallback(); }
        catch (EntryPointNotFoundException) { Fallback(); }
    }

    static void Fallback() {
        try { SetProcessDPIAware(); } catch { }
    }

}

// ---- 冻结重绘 --------------------------------------------------------------
// RichTextBox 逐段上色时，每改一次 SelectionColor 都会触发重排。先把重绘关掉，
// 全部改完再打开，长代码高亮能快一个数量级。
public static class Redraw {
    [DllImport("user32.dll")] static extern int SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    const int WM_SETREDRAW = 0x000B;

    public static void Freeze(Control c) {
        if (c == null || c.IsDisposed) return;
        try { SendMessage(c.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero); } catch { }
    }

    public static void Thaw(Control c) {
        if (c == null || c.IsDisposed) return;
        try { SendMessage(c.Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero); } catch { }
        c.Invalidate(true);
    }
}

// ---- 代码配色 --------------------------------------------------------------
// 取代 Studio.Tint。旧版在匹配循环里反复读 box.Text（每次都是一次整串拷贝），
// 并且没有上限；BFS 那种几百行的 trace 会卡住界面。
public static class CodeTint {
    public static readonly Color Comment = Look.Muted;
    public static readonly Color Call = Color.FromArgb(135, 186, 255);
    public static readonly Color Number = Color.FromArgb(229, 188, 138);
    public static readonly Color Keyword = Color.FromArgb(198, 164, 247);

    const int MaxLength = 120000;
    const int MaxMatches = 3000;

    static readonly Regex Pattern = new Regex(
        "(?m)#[^\\n]*|//[^\\n]*" +
        "|\\b(?:void|int|class|typedef|false|true|return|if|else|while|for|def|static|global|None|NULL|nullptr|null|struct|bool|char|double|float|long|short|unsigned|const|new|public|private|protected|import|from|print|len|range|in|not|and|or|True|False|self|using|namespace|vector|string|auto|break|continue)\\b" +
        "|\\b[A-Za-z_]\\w*(?=\\()" +
        "|\\b\\d+\\b",
        RegexOptions.Compiled);

    public static void Apply(RichTextBox box) {
        if (box == null || box.IsDisposed || box.TextLength == 0 || box.TextLength > MaxLength) return;

        string text = box.Text;                 // 只取一次
        int saved = box.SelectionStart, length = box.SelectionLength;

        bool freeze = box.Visible && box.IsHandleCreated;
        if (freeze) Redraw.Freeze(box);
        try {
            box.SelectAll();
            box.SelectionColor = Look.Body;

            var m = Pattern.Match(text);
            for (int i = 0; m.Success && i < MaxMatches; i++, m = m.NextMatch()) {
                box.Select(m.Index, m.Length);
                box.SelectionColor = ColorFor(m, text, text.Length);
            }

            box.Select(saved, length);
        } finally {
            if (freeze) Redraw.Thaw(box);
        }
    }

    static Color ColorFor(Match m, string text, int length) {
        string v = m.Value;
        if (v.StartsWith("#include")) return Keyword;
        if (v.Length > 0 && v[0] == '#') return Comment;
        if (v.Length > 1 && v[0] == '/' && v[1] == '/') return Comment;

        int after = m.Index + v.Length;
        if (after < length && text[after] == '(') return Call;
        if (char.IsDigit(v[0])) return Number;
        return Keyword;
    }
}

// ---- 记住上次的位置 --------------------------------------------------------
// 原来每次启动都回到第一节，窗口大小、语言、缩放全部丢失。
public sealed class Prefs {
    public string Lesson = "list";
    public bool Tutorial;
    public bool GuideSeen;
    public bool ExamMode=true;
    public int Language;
    public int CourseLanguage=-1,CourseSpeed=1;
    public float Zoom = 1f;
    public int Width = 1220;
    public int Height = 820;
    public int? Left, Top;
    public bool Maximized;
    public int Page = -1;
    public int ReaderTab;

    internal static string Folder {
        get { return Path.Combine(Environment.GetEnvironmentVariable("APPDATA") ??
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "结构手记 · 焕新版"); }
    }

    static string FileName {
        get { return Path.Combine(Folder, "settings.json"); }
    }

    public static Prefs Load() {
        try {
            if (File.Exists(FileName)) {
                var json = File.ReadAllText(FileName, Encoding.UTF8);
                var loaded = new JavaScriptSerializer().Deserialize<Prefs>(json);
                if (loaded != null) return loaded;
            }
        } catch { }
        return new Prefs();
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool MoveFileEx(string source, string destination, int flags);

    public void Save() {
        string temp = Path.Combine(Folder, Guid.NewGuid().ToString("N") + ".tmp");
        try {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(temp, new JavaScriptSerializer().Serialize(this), new UTF8Encoding(false));
            const int ReplaceExisting = 1;
            if (!MoveFileEx(temp, FileName, ReplaceExisting))
                throw new IOException("无法更新设置", Marshal.GetExceptionForHR(Marshal.GetHRForLastWin32Error()));
        } catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        finally {
            try { if (File.Exists(temp)) File.Delete(temp); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
