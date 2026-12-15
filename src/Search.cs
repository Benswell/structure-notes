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
            62,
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
            Height = 32,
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
            ItemHeight = 39
        };
        searchHits.Cursor=Cursors.Hand;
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
        searchHits.MouseClick += delegate(object o, MouseEventArgs e) {
            if(searchHits.IndexFromPoint(e.Location)>=0)JumpToHit();
        };

        searchHost.Controls.Add(new ScrollPane(searchHits));
        searchHost.Controls.Add(searchHint);
        var inputBar=new Panel{Dock=DockStyle.Top,Height=44,BackColor=Look.ControlFill,Padding=new Padding(39,10,62,7)};
        inputBar.Paint+=delegate(object sender,PaintEventArgs e){
            Symbols.Draw(e.Graphics,Glyph.Search,20,21,Look.Muted);
        };
        var dismiss=new StudioButton{Text="Esc",Width=51,Height=30,Anchor=AnchorStyles.Top|AnchorStyles.Right};
        Look.Button(dismiss,false);dismiss.Location=new Point(inputBar.Width-56,5);
        dismiss.ForeColor=Look.Muted;dismiss.Click+=delegate{CloseSearch();};
        inputBar.Controls.Add(dismiss);inputBar.Controls.Add(searchQuery);
        searchHost.Controls.Add(inputBar);
        Controls.Add(searchHost);

        Resize += delegate { if (searchOpen) PlaceSearch(); };
        searchHost.Leave+=delegate{
            if(IsHandleCreated&&!IsDisposed)BeginInvoke((MethodInvoker)delegate{
                if(!IsDisposed&&searchOpen&&!searchHost.ContainsFocus){
                    searchOpen=false;searchHost.Visible=false;
                }
            });
        };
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
        foreach(var item in book.OrderBy(row=>SearchRank(row,q))) {
            if (q.Length > 0 && !Matches(item, q)) continue;
            searchResults.Add(item);
            searchHits.Items.Add("P" + item.Page + "      " + Handbook.Chapters[item.Chapter]+"   /   "+ item.Title);
        }
        searchHits.EndUpdate();
        if(searchHits.Items.Count>0){
            int exact=searchResults.FindIndex(r=>string.Equals(q,"P"+r.Page,StringComparison.OrdinalIgnoreCase)||r.Page.ToString()==q||
                string.Equals(q,r.Title,StringComparison.OrdinalIgnoreCase));
            searchHits.SelectedIndex=Math.Max(0,exact);
        }
        searchHint.Text = q.Length == 0
            ? "共 " + book.Count + " 节 · 输入关键词筛选，Enter 打开"
            : "找到 " + searchHits.Items.Count + " 节 · Enter 打开，Esc 关闭";
    }

    static int SearchRank(Reading item,string q){
        if(q.Length==0||("P"+item.Page).Equals(q,StringComparison.OrdinalIgnoreCase)||item.Page.ToString()==q)return 0;
        if(item.Title.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0)return 1;
        if(ExampleCatalog.All.Any(x=>x.Page==item.Page&&x.Title.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0))return 2;
        return 3;
    }
    static bool Matches(Reading item, string q) {
        if (("P"+item.Page).Equals(q,StringComparison.OrdinalIgnoreCase)||item.Page.ToString()==q)return true;
        if (ExampleCatalog.All.Any(ex=>ex.Page==item.Page&&ex.Title.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0))return true;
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
        if(!OnStartGuide)chapters.Focus();
    }
    void ShowShortcuts(){
        using(var help=new DeskWindow{Text="键盘快捷键",Font=ui,BackColor=Look.Page,ForeColor=Look.Body,
                                     Size=new Size(456,476),MinimumSize=new Size(406,430),StartPosition=FormStartPosition.CenterParent}){
            var layout=Grid(9,2);
            layout.Padding=new Padding(25,17,25,12);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,62));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,38));
            string[] meanings={"搜索讲义","撤销或重做画布操作","删除选中的节点或连线","切换全屏画布","平移画布","播放或暂停","上一步或下一步","取消拖动或退出播放"};
            string[] gestures={"Ctrl + F","Ctrl + Z / Y","Backspace","F11","拖动空白处","空格键","←   /   →","Esc"};
            for(int i=0;i<meanings.Length;i++){
                layout.RowStyles.Add(new RowStyle(SizeType.Percent,14));
                layout.Controls.Add(LabelText(meanings[i],10,false,Look.Body),0,i);
                layout.Controls.Add(LabelText(gestures[i],10,true,Look.Accent),1,i);
            }
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));
            var done=new StudioButton{Text="关闭",DialogResult=DialogResult.OK,Dock=DockStyle.Fill};
            Look.Button(done,false);layout.Controls.Add(done,1,8);help.Controls.Add(layout);help.CancelButton=done;help.AcceptButton=done;
            help.ShowDialog(this);
        }
    }
}
