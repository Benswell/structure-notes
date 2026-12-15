using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Keep the native text selection, keyboard and wheel behavior. The clipping panel
// exposes only the content area; the two rails use the editor's actual scroll range.
internal sealed class ScrollPane : Panel {
    readonly Panel clip = new Panel();
    readonly Control content;
    readonly Rail vertical, horizontal;
    readonly Timer sync = new Timer { Interval = 80 };
    readonly bool hasHorizontal;
    [StructLayout(LayoutKind.Sequential)]
    struct ScrollInfo { public int Size, Mask, Min, Max, Page, Position, Track; }
    // A forced RichEdit bar can retain an old range when all text fits.
    // Ask the native control whether the bar is actually operable.
    [StructLayout(LayoutKind.Sequential)]
    struct BarInfo {
        public int Size,Left,Top,Right,Bottom,Arrow,Start,End,Reserved;
        public int Bar,First,Before,Thumb,After,Last;
    }
    [DllImport("user32.dll")] static extern bool GetScrollBarInfo(IntPtr hwnd,int id,ref BarInfo info);
    [DllImport("user32.dll")] static extern bool GetScrollInfo(IntPtr hwnd, int bar, ref ScrollInfo info);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, ref Point point);

    public ScrollPane(Control child) {
        content = child;
        BackColor = clip.BackColor = child.BackColor;
        Dock = DockStyle.Fill;
        Margin = child.Margin;
        var rich = child as RichTextBox;
        if (rich != null) {
            hasHorizontal = !rich.WordWrap;
            rich.ScrollBars = hasHorizontal ? RichTextBoxScrollBars.ForcedBoth : RichTextBoxScrollBars.ForcedVertical;
        } else {
            var list = (ListBox)child;
            list.ScrollAlwaysVisible = true;
            list.IntegralHeight = false;
        }
        child.Dock = DockStyle.None;
        vertical = new Rail(true, SetPosition);
        horizontal = new Rail(false, SetPosition);
        Controls.Add(clip);
        Controls.Add(vertical);
        Controls.Add(horizontal);
        clip.Controls.Add(child);
        sync.Tick += delegate { Sync(); };
        VisibleChanged += delegate { sync.Enabled = Visible; if (Visible) Sync(); };
        HandleCreated += delegate { sync.Enabled = Visible; };
    }
    void Sync() {
        if (!content.IsHandleCreated || !Visible) return;
        ReadRange(vertical, 1);
        if (hasHorizontal) ReadRange(horizontal, 0);
    }
    void ReadRange(Rail rail, int axis) {
        var info = new ScrollInfo { Size = Marshal.SizeOf(typeof(ScrollInfo)), Mask = 7 };
        GetScrollInfo(content.Handle, axis, ref info);
        if (info.Max - info.Min + 1 > info.Page && content is RichTextBox) {
            var state = new BarInfo { Size = Marshal.SizeOf(typeof(BarInfo)) };
            const int verticalId = -5, horizontalId = -6, disabledOrHidden = 0x8001;
            if (GetScrollBarInfo(content.Handle,axis==1?verticalId:horizontalId,ref state)
                && (state.Bar & disabledOrHidden)!=0) {
                rail.SetRange(0,0,1,0);
                return;
            }
        }
        rail.SetRange(info.Min, info.Max, info.Page, info.Position);
    }
    void SetPosition(bool upDown, int position) {
        var list = content as ListBox;
        if (list != null) list.TopIndex = Math.Min(Math.Max(0, list.Items.Count - 1), position);
        else {
            Point point = Point.Empty;
            SendMessage(content.Handle, 0x4DD, IntPtr.Zero, ref point); // EM_GETSCROLLPOS
            if (upDown) point.Y = position; else point.X = position;
            SendMessage(content.Handle, 0x4DE, IntPtr.Zero, ref point); // EM_SETSCROLLPOS
        }
        Sync();
    }
    protected override void OnLayout(LayoutEventArgs e) {
        base.OnLayout(e);
        if (vertical == null) return;
        int gutter = Math.Max(12, Font.Height * 2 / 3);
        int width = Math.Max(1, ClientSize.Width - gutter);
        int height = Math.Max(1, ClientSize.Height - (hasHorizontal ? gutter : 0));
        clip.SetBounds(0, 0, width, height);
        content.SetBounds(0, 0, width + SystemInformation.VerticalScrollBarWidth,
                          height + (hasHorizontal ? SystemInformation.HorizontalScrollBarHeight : 0));
        vertical.SetBounds(width, 0, gutter, height);
        horizontal.Visible = hasHorizontal;
        if (hasHorizontal) horizontal.SetBounds(0, height, width, gutter);
    }
    protected override void Dispose(bool disposing) { if (disposing) sync.Dispose(); base.Dispose(disposing); }

    sealed class Rail : Control {
        readonly bool vertical;
        readonly Action<bool,int> scroll;
        int minimum, maximum, page, value, grab;
        bool hot;
        int Length { get { return vertical ? Height : Width; } }
        int Range { get { return Math.Max(0, maximum - minimum - page + 1); } }
        int Thumb { get { return Math.Min(Length, Math.Max(24, (int)((long)Length * page / Math.Max(1, maximum-minimum+1)))); } }
        int Start { get { return Range == 0 ? 0 : (int)((long)(Length-Thumb)*(value-minimum)/Range); } }
        public Rail(bool vertical, Action<bool,int> scroll) {
            this.vertical = vertical; this.scroll = scroll;
            DoubleBuffered = true; TabStop = false; AccessibleRole = AccessibleRole.ScrollBar;
            AccessibleName = vertical ? "垂直滚动" : "水平滚动";
        }
        public void SetRange(int min, int max, int size, int pos) {
            if (min==minimum && max==maximum && size==page && value==pos) return;
            minimum=min; maximum=max; page=size; value=pos; Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e) {
            if (Range<=0 || Length<4 || page<=0) return;
            int thickness = hot || Capture ? 6 : 4;
            var box = vertical ? new Rectangle((Width-thickness)/2,Start+1,thickness,Thumb-2)
                               : new Rectangle(Start+1,(Height-thickness)/2,Thumb-2,thickness);
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            using (var path=Look.Round(box,thickness))
            using (var brush=new SolidBrush(Capture?Look.Accent:hot?Look.Muted:Look.RuleStrong))
                e.Graphics.FillPath(brush,path);
        }
        void Drag(int coordinate) {
            if (Length<=Thumb) return;
            double fraction=Math.Max(0,Math.Min(1,(coordinate-grab)/(double)(Length-Thumb)));
            scroll(vertical,minimum+(int)Math.Round(Range*fraction));
        }
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hot=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=false;Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e); if (e.Button!=MouseButtons.Left || Range<=0) return;
            int coordinate=vertical?e.Y:e.X;
            grab=coordinate>=Start && coordinate<Start+Thumb ? coordinate-Start : Thumb/2;
            Capture=true; Drag(coordinate); Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture)Drag(vertical?e.Y:e.X);}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);Capture=false;Invalidate();}
    }
}

internal sealed class ValueStepper : UserControl {
    readonly TextBox number = new TextBox();
    readonly Button minus = new Button(), plus = new Button();
    public event EventHandler ValueChanged;
    int committed=40;
    const int Limit=9999;
    public int Value {
        get { int n; return int.TryParse(number.Text,out n)?Math.Max(-Limit,Math.Min(Limit,n)):committed; }
        set { committed=Math.Max(-Limit,Math.Min(Limit,value)); number.Text=committed.ToString(); }
    }
    public ValueStepper() {
        Size=new Size(108,28); BackColor=Look.ControlFill; DoubleBuffered=true;
        number.BorderStyle=BorderStyle.None;number.TextAlign=HorizontalAlignment.Center;
        number.BackColor=BackColor;number.ForeColor=Look.Ink;number.AccessibleName="操作数值";
        number.MaxLength=6;Controls.Add(number);
        Setup(minus,"−","减少数值",-1);Setup(plus,"+","增加数值",1);
        number.TextChanged+=delegate{if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);};
        number.Leave+=delegate{Value=Value;};
        number.KeyDown+=(o,e)=>{
            if(e.KeyCode==Keys.Up || e.KeyCode==Keys.Down || e.KeyCode==Keys.Enter){
                Value=Value+(e.KeyCode==Keys.Up?1:e.KeyCode==Keys.Down?-1:0);
                e.SuppressKeyPress=true;
            }
        };
        Value=40;
    }
    void Setup(Button button,string text,string name,int delta) {
        button.Text=text;button.AccessibleName=name;button.Cursor=Cursors.Hand;
        button.FlatStyle=FlatStyle.Flat;button.FlatAppearance.BorderSize=0;
        button.FlatAppearance.MouseOverBackColor=Look.Pale;button.ForeColor=Look.Accent;
        button.Click+=delegate{Value=Value+delta;};
        Controls.Add(button);
    }
    protected override void OnLayout(LayoutEventArgs e) {
        base.OnLayout(e);if(number==null)return;
        int side=Math.Min(27,Width/4);
        minus.SetBounds(1,1,side,Height-2);plus.SetBounds(Width-side-1,1,side,Height-2);
        number.SetBounds(side+2,Math.Max(0,(Height-number.PreferredHeight)/2),Math.Max(1,Width-2*side-4),number.PreferredHeight);
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(var p=Look.Round(new Rectangle(0,0,Width-1,Height-1),8))
        using(var pen=new Pen(ContainsFocus?Look.Accent:Look.RuleStrong))e.Graphics.DrawPath(pen,p);
    }
}
