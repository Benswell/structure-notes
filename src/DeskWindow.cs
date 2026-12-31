using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// The client owns the whole window, including the resize grip on each edge.
public class DeskWindow : Form {
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int v,int bytes);
    internal Action FindLesson;
    bool suspended;
    internal bool SearchSuspended {
        get{return suspended;}
        set{suspended=value;caption.UpdateTabs();caption.Invalidate();}
    }
    static readonly Lazy<Icon> ApplicationIcon=new Lazy<Icon>(()=>Icon.ExtractAssociatedIcon(Application.ExecutablePath));
    readonly TitleStrip caption;
    protected void SetNavigation(params Button[] tabs){caption.SetTabs(tabs);}
    public DeskWindow(){
        FormBorderStyle=FormBorderStyle.None;
        Icon=ApplicationIcon.Value;
        caption=new TitleStrip(this);
        SizeChanged+=delegate{caption.Invalidate();};
        TextChanged+=delegate{caption.Invalidate();};
    }
    protected override CreateParams CreateParams {
        get{
            var cp=base.CreateParams;
            cp.Style=(cp.Style&~0x00C40000)|0x00080000|0x00020000|0x00010000; // no caption or sizing frame
            return cp;
        }
    }
    protected override void OnHandleCreated(EventArgs e){
        base.OnHandleCreated(e);
        try{
            int dark=1,round=2,noBorder=-2;
            DwmSetWindowAttribute(Handle,20,ref dark,4);
            DwmSetWindowAttribute(Handle,33,ref round,4);
            DwmSetWindowAttribute(Handle,34,ref noBorder,4);
        }catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
    }
    protected override void OnLoad(EventArgs e){
        Controls.Add(caption);caption.SendToBack();
        base.OnLoad(e);
    }
    protected override void WndProc(ref Message m) {
        if(m.Msg==0x24){ // WM_GETMINMAXINFO uses monitor-relative coordinates.
            base.WndProc(ref m);
            var screen=Screen.FromHandle(m.HWnd);
            var area=screen.WorkingArea;
            Marshal.WriteInt32(m.LParam,8,area.Width);Marshal.WriteInt32(m.LParam,12,area.Height);
            Marshal.WriteInt32(m.LParam,16,area.Left-screen.Bounds.Left);
            Marshal.WriteInt32(m.LParam,20,area.Top-screen.Bounds.Top);
            return;
        }
        base.WndProc(ref m);
    }
    internal static Rectangle ResizeBounds(Rectangle start,Size min,int edge,int dx,int dy){
        int l=start.Left,r=start.Right,t=start.Top,b=start.Bottom;
        if(edge==10||edge==13||edge==16)l=Math.Min(r-min.Width,l+dx);
        if(edge==11||edge==14||edge==17)r=Math.Max(l+min.Width,r+dx);
        if(edge>=12&&edge<=14)t=Math.Min(b-min.Height,t+dy);
        if(edge>=15&&edge<=17)b=Math.Max(t+min.Height,b+dy);
        return Rectangle.FromLTRB(l,t,r,b);
    }
    int Edge(Point p) {
        if(WindowState!=FormWindowState.Normal)return 0;
        bool l=p.X<6,r=p.X>=ClientSize.Width-6,t=p.Y<5,b=p.Y>=ClientSize.Height-6;
        return t?(l?13:r?14:12):b?(l?16:r?17:15):l?10:r?11:0;
    }
    internal void MoveWindow(int region){
        var p=MousePosition;int position=unchecked((p.Y<<16)|(p.X&0xffff));
        ReleaseCapture();SendMessage(Handle,0xA1,(IntPtr)region,new IntPtr(position));
    }
    internal void ToggleMax(){
        WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;
    }
    // Child panels extend to the edges, so listen before they consume the press.
    sealed class TitleStrip : Control,IMessageFilter {
        readonly DeskWindow host;
        readonly Font brand=Look.Ui(13,FontStyle.Bold),small=Look.Ui(9,FontStyle.Regular),keys=Look.Mono(9.5f,FontStyle.Regular);
        int hot,pressed,resizeEdge;
        Rectangle original;
        Point dragStart;
        public TitleStrip(DeskWindow owner){
            host=owner;Dock=DockStyle.Top;Height=56;Margin=Padding.Empty;DoubleBuffered=ResizeRedraw=true;
            BackColor=Look.Page;AccessibleName="标题栏";AccessibleRole=AccessibleRole.TitleBar;
        }
        protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Application.AddMessageFilter(this);}
        protected override void OnHandleDestroyed(EventArgs e){Application.RemoveMessageFilter(this);base.OnHandleDestroyed(e);}
        protected override void Dispose(bool d){if(d){brand.Dispose();small.Dispose();keys.Dispose();}base.Dispose(d);}
        protected override void OnMouseCaptureChanged(EventArgs e){
            if(!Capture)resizeEdge=0;
            base.OnMouseCaptureChanged(e);
        }
        static Cursor EdgeCursor(int hit){
            return hit<=11?Cursors.SizeWE:hit==12||hit==15?Cursors.SizeNS:hit==13||hit==17?Cursors.SizeNWSE:Cursors.SizeNESW;
        }
        public bool PreFilterMessage(ref Message m) {
            if(resizeEdge!=0&&Capture){
                bool cancel=m.Msg==0x100&&m.WParam==(IntPtr)Keys.Escape;
                if(cancel||m.Msg==0x202||host.WindowState!=FormWindowState.Normal){
                    resizeEdge=0;Capture=false;
                    if(cancel)host.Bounds=original;
                    return cancel||m.Msg==0x202;
                }
                if(m.Msg!=0x200)return false;
                var point=MousePosition;Cursor.Current=EdgeCursor(resizeEdge);
                host.Bounds=ResizeBounds(original,host.MinimumSize,resizeEdge,point.X-dragStart.X,point.Y-dragStart.Y);
                return true;
            }
            if((m.Msg!=0x201&&m.Msg!=0x200)||!host.Visible||host.WindowState!=FormWindowState.Normal)return false;
            var c=Control.FromHandle(m.HWnd);
            if(c==null||c.FindForm()!=host||c.Capture)return false;
            int hit=host.Edge(host.PointToClient(MousePosition));
            if(hit==0)return false;
            if(m.Msg==0x201){
                pressed=0;dragStart=MousePosition;original=host.Bounds;
                Capture=true;resizeEdge=hit;
            }
            Cursor.Current=EdgeCursor(hit);
            return true;
        }
        Button[] tabs;
        int navEnd;
        public void SetTabs(Button[] items){
            tabs=items;Controls.AddRange(tabs);
            SizeChanged+=delegate{UpdateTabs();};
            UpdateTabs();
        }
        public void UpdateTabs(){
            if(tabs==null)return;
            int x=Width<1000?167:219;
            int w=Width<1000?94:109;
            foreach(var tab in tabs){
                tab.Visible=!host.SearchSuspended;
                tab.SetBounds(x,5,w,Height-6);x+=w;
            }
            navEnd=x;
        }
        Rectangle SearchRect {
            get{
                int w=Math.Min(308,Width-183-navEnd);
                return host.FindLesson==null||host.SearchSuspended||w<118?Rectangle.Empty:new Rectangle(Width-161-w,11,w,34);
            }
        }
        int At(Point p){
            if(!ClientRectangle.Contains(p))return 0;
            if(p.X>=Width-47)return 3;
            if(p.X>=Width-94)return 2;
            if(p.X>=Width-141)return 1;
            if(SearchRect.Contains(p))return 4;
            return 0;
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);int h=At(e.Location);
            if(h!=hot){hot=h;Cursor=hot==4?Cursors.Hand:Cursors.Default;Invalidate();}
        }
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=0;Cursor=Cursors.Default;Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            pressed=e.Button==MouseButtons.Left?At(e.Location):0;
            if(e.Button==MouseButtons.Left&&pressed==0){
                if(e.Clicks==2)host.ToggleMax();else host.MoveWindow(2);
            }
        }
        protected override void OnMouseUp(MouseEventArgs e){
            base.OnMouseUp(e);if(e.Button!=MouseButtons.Left)return;
            int clicked=pressed;pressed=0;
            if(clicked==0||clicked!=At(e.Location))return;
            switch(clicked){
                case 1:host.WindowState=FormWindowState.Minimized;break;
                case 2:host.ToggleMax();break;
                case 3:host.Close();break;
                case 4:if(host.FindLesson!=null)host.FindLesson();break;
            }
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Look.Page);g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var border=new Pen(Look.Rule))g.DrawLine(border,0,Height-1,Width,Height-1);
            Symbols.Draw(g,Glyph.Stack,36,28,Look.Accent,30);
            bool home=host.FindLesson!=null;
            Symbols.Text(g,home?"结构手记":host.Text,home?brand:Font,new Rectangle(65,0,Width-216,55),Look.Ink);
            var box=SearchRect;
            if(!box.IsEmpty){
                Symbols.Box(g,box,hot==4?Look.ControlFill:Look.Card,15,hot==4?Look.Accent:Look.Rule);
                Symbols.Draw(g,Glyph.Search,box.X+19,27.5f,Look.Muted,17);
                Symbols.Text(g,box.Width<226?"搜索":"搜索讲义或算法",small,new Rectangle(box.X+36,0,box.Width-100,54),Look.Muted);
                Symbols.Box(g,new Rectangle(box.Right-64,17,54,21),Look.Side,8,Look.RuleStrong);
                Symbols.Text(g,"Ctrl F",keys,new Rectangle(box.Right-64,17,54,21),Look.Muted,TextFormatFlags.HorizontalCenter);
            }
            for(int i=1;i<=3;i++){
                int x=Width-(4-i)*47+23,y=27;
                if(i==hot)Symbols.Box(g,new Rectangle(x-20,10,40,35),i==3?Color.FromArgb(198,55,71):Look.Raised,12,Color.Transparent);
                g.SmoothingMode=SmoothingMode.None;
                using(var p=new Pen(hot==i?Look.Ink:Look.Body,1)){
                    if(i==1)g.DrawLine(p,x-5,y,x+5,y);
                    if(i==2){
                        if(host.WindowState==FormWindowState.Maximized){
                            g.DrawRectangle(p,x-5,y-3,8,8);g.DrawLines(p,new[]{new Point(x-3,y-4),new Point(x-3,y-5),new Point(x+5,y-5),new Point(x+5,y+3),new Point(x+4,y+3)});
                        }else g.DrawRectangle(p,x-5,y-5,10,10);
                    }
                    if(i==3){g.DrawLine(p,x-5,y-5,x+5,y+5);g.DrawLine(p,x+5,y-5,x-5,y+5);}
                }
                g.SmoothingMode=SmoothingMode.AntiAlias;
            }
        }
    }
}
