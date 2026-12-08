using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

// 全库搜索。100 多节内容原来只能靠章节下拉翻，Ctrl+F 直接筛。
// 这是纯新增部分：不改动任何已有逻辑，只在 ProcessCmdKey 里加两行转发。
public partial class Studio {
    Panel searchHost;
    TextBox searchQuery;
    ListBox searchHits;
    Label searchHint;
    bool searchOpen;
    readonly List<Reading> searchResults = new List<Reading>();

    void ToggleSearch() {
        if (searchOpen) CloseSearch(); else OpenSearch();
    }

    void OpenSearch() {
        if (searchHost == null) BuildSearch();
        searchOpen = true;
        PlaceSearch();
        searchHost.Visible = true;
        searchHost.BringToFront();
        searchQuery.Text = "";
        FillHits("");
        searchQuery.Focus();
    }

    void CloseSearch() {
        if (searchHost == null) return;
        searchOpen = false;
        searchHost.Visible = false;
        chapters.Focus();
    }

    void PlaceSearch() {
        if (searchHost == null) return;
        int w = Math.Min(560, Math.Max(360, ClientSize.Width - 160));
        int h = Math.Min(420, Math.Max(260, ClientSize.Height - 200));
        searchHost.Bounds = new Rectangle(
            Math.Max(24, (ClientSize.Width - w) / 2),
            Math.Max(24, (ClientSize.Height - h) / 3),
            w, h);
    }

    void BuildSearch() {
        searchHost = new Panel {
            Visible = false,
            BackColor = Look.Card,
            Padding = new Padding(14, 12, 14, 12)
        };
        searchHost.Paint += delegate(object o, PaintEventArgs e) {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var pen = new Pen(Look.RuleStrong))
                e.Graphics.DrawRectangle(pen, 0, 0, searchHost.Width - 1, searchHost.Height - 1);
        };

        searchQuery = new TextBox {
            Dock = DockStyle.Top,
            BorderStyle = BorderStyle.None,
            BackColor = Look.ControlFill,
            ForeColor = Look.Ink,
            Font = Look.Ui(12, FontStyle.Regular),
            Margin = Padding.Empty
        };
        searchQuery.TextChanged += delegate { FillHits(searchQuery.Text); };
        searchQuery.KeyDown += SearchKeyDown;

        searchHint = new Label {
            Dock = DockStyle.Bottom,
            Height = 26,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Look.Faint,
            Font = Look.Ui(9, FontStyle.Regular),
            Text = "输入关键词，Enter 打开，Esc 关闭"
        };

        searchHits = new ListBox {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            BackColor = Look.Card,
            ForeColor = Look.Body,
            Font = Look.Ui(10, FontStyle.Regular),
            IntegralHeight = false,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 30
        };
        searchHits.DrawItem += delegate(object o, DrawItemEventArgs e) {
            if (e.Index < 0) return;
            bool on = (e.State & DrawItemState.Selected) != 0;
            using (var brush = new SolidBrush(on ? Look.Pale : Look.Card))
                e.Graphics.FillRectangle(brush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, searchHits.Items[e.Index].ToString(), searchHits.Font,
                new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height),
                on ? Look.Ink : Look.Body,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        searchHits.DoubleClick += delegate { JumpToHit(); };

        searchHost.Controls.Add(new ScrollPane(searchHits));
        searchHost.Controls.Add(searchHint);
        searchHost.Controls.Add(searchQuery);
        Controls.Add(searchHost);

        Resize += delegate { if (searchOpen) PlaceSearch(); };
    }

    void SearchKeyDown(object sender, KeyEventArgs e) {
        if (e.KeyCode == Keys.Escape) { CloseSearch(); e.SuppressKeyPress = true; }
        else if (e.KeyCode == Keys.Enter) { JumpToHit(); e.SuppressKeyPress = true; }
        else if (e.KeyCode == Keys.Down) { MoveHit(1); e.SuppressKeyPress = true; }
        else if (e.KeyCode == Keys.Up) { MoveHit(-1); e.SuppressKeyPress = true; }
    }

    void MoveHit(int delta) {
        int n = searchHits.SelectedIndex + delta;
        if (n >= 0 && n < searchHits.Items.Count) searchHits.SelectedIndex = n;
    }

    void FillHits(string query) {
        string q = (query ?? "").Trim();
        searchResults.Clear();
        searchHits.BeginUpdate();
        searchHits.Items.Clear();
        foreach (var item in book) {
            if (q.Length > 0 && !Matches(item, q)) continue;
            searchResults.Add(item);
            searchHits.Items.Add("P" + item.Page + "    " + item.Title);
        }
        searchHits.EndUpdate();
        if (searchHits.Items.Count > 0) searchHits.SelectedIndex = 0;
        searchHint.Text = q.Length == 0
            ? "共 " + book.Count + " 节 · 输入关键词筛选，Enter 打开"
            : "命中 " + searchHits.Items.Count + " 节";
    }

    static bool Matches(Reading item, string q) {
        if ((item.Title ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if ((item.Part ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if ((item.Lead ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        foreach (var note in item.Notes)
            if ((note ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    void JumpToHit() {
        int i = searchHits.SelectedIndex;
        if (i < 0 || i >= searchResults.Count) return;
        var target = searchResults[i];
        CloseSearch();

        if (State == null) return;
        tutorial = true;
        NavigateToReading(target);
        chapters.Focus();
    }
}
