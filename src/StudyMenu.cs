using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// Shared by chapter, exercise, sample, algorithm, example and language selectors.
// The ToolStrip owns menu mode, outside-click cancellation and accessible items.
internal sealed class StudyMenu : ContextMenuStrip {
    sealed class Choice : ToolStripMenuItem {
        internal readonly int Index;
        internal readonly string Range;
        internal Choice(string caption,int index,string range):base(caption) {
            Index=index;
            Range=range;
            AutoSize=false;
            Margin=Padding.Empty;
            Padding=Padding.Empty;
            AccessibleName=caption;
            AccessibleDescription=range;
        }
        protected override void OnPaint(PaintEventArgs e) {
            var menu=Owner as StudyMenu;
            if(menu!=null)menu.DrawRow(e.Graphics,this);
        }
    }

    sealed class MenuRenderer:ToolStripRenderer {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) {
            e.Graphics.Clear(Look.Card);
        }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) {
            ((StudyMenu)e.ToolStrip).Frame(e.Graphics);
        }
    }

    int first,capacity,row,header,edge,scrollbar;
    float scale;
    string title;
    Glyph glyph;
    readonly Font caption=Look.Ui(9f,FontStyle.Regular);
    readonly Font code=Look.Mono(9.75f,FontStyle.Regular);
    readonly Font heading=Look.Ui(9.5f,FontStyle.Bold);
    readonly Font itemFont=Look.Ui(10f,FontStyle.Regular);
    public StudyMenu(){
        ShowImageMargin=ShowCheckMargin=false;
        AutoSize=false;
        ShowItemToolTips=false;
        DropShadowEnabled=true;
        BackColor=Look.Card;
        ForeColor=Look.Ink;
        Renderer=new MenuRenderer();
        Font=itemFont;
        LayoutStyle=ToolStripLayoutStyle.Flow;
        var flow=(FlowLayoutSettings)LayoutSettings;
        flow.FlowDirection=FlowDirection.TopDown;
        flow.WrapContents=false;
    }
    // DropDownMenu resets its native image margin during layout. The custom
    // rows live in a fixed inset so the header and selection never overlap.
    public override Rectangle DisplayRectangle {
        get {
            if(row==0||capacity==0)return base.DisplayRectangle;
            return new Rectangle(0,header,Math.Max(1,Width-scrollbar),capacity*row);
        }
    }
    public void AddChoice(string text,EventHandler click,string range=null) {
        var option=new Choice(text,Items.Count,range);
        option.Click+=click;
        Items.Add(option);
    }
    int Px(int value){ return (int)Math.Round(value*scale); }
    public void Present(Control button,string label,Glyph symbol,int selected,int minWidth){
        if(Visible||Items.Count==0||button.IsDisposed||!button.Visible)return;
        title=label;glyph=symbol;AccessibleName=label;
        using(var g=button.CreateGraphics())scale=g.DpiX/96f;
        edge=Px(7);
        row=Math.Max(Px(40),Font.Height+Px(15));
        header=Math.Max(Px(47),heading.Height+Px(22));
        int width=Math.Max(Math.Max(button.Width,minWidth),Px(186));
        width=Math.Max(width,TextRenderer.MeasureText(title,heading).Width+Px(108));
        var field=button.RectangleToScreen(button.ClientRectangle);
        var screen=Screen.FromControl(button).WorkingArea;
        var form=button.FindForm();
        if(form!=null){
            var visible=Rectangle.Intersect(screen,form.RectangleToScreen(form.ClientRectangle));
            if(visible.Contains(field)&&visible.Height>=Px(310)&&visible.Width>=Px(280))screen=visible;
        }
        screen.Inflate(-Px(6),-Px(6));
        int gap=Px(5),above=field.Top-screen.Top-gap,below=screen.Bottom-field.Bottom-gap;
        int room=Math.Max(above,below);
        capacity=Math.Min(Items.Count,Math.Max(1,(room-header-edge)/row));
        scrollbar=capacity<Items.Count?Px(6):0;
        selected=Math.Max(0,Math.Min(selected,Items.Count-1));
        first=Math.Min(Math.Max(0,selected-capacity/2),Items.Count-capacity);
        foreach(Choice item in Items){
            width=Math.Max(width,TextRenderer.MeasureText(item.Text,Font).Width+Px(item.Range==null?83:124)+scrollbar);
        }
        width=Math.Min(width,screen.Width);
        int height=header+capacity*row+edge;
        int left=Math.Max(screen.Left,Math.Min(field.Left,screen.Right-width));
        int y=height<=below?field.Bottom+gap:field.Top-gap-height;
        int top=Math.Max(screen.Top,Math.Min(y,screen.Bottom-height));
        SuspendLayout();
        Size=new Size(width,height);
        foreach(Choice item in Items){
            item.Checked=item.Index==selected;
            item.Size=new Size(width-scrollbar,row);
            item.Available=item.Index>=first&&item.Index<first+capacity;
        }
        using(var shape=Look.Round(new Rectangle(0,0,width,height),Px(24)))Region=new Region(shape);
        ResumeLayout(true);
        Show(button,button.PointToClient(new Point(left,top)));
        Items[selected].Select();
        Invalidate();
    }
    void Frame(Graphics g){
        if(Width<2||Height<2||title==null)return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var shape=Look.Round(new RectangleF(.5f,.5f,Width-1,Height-1),Px(24)))
        using(var pen=new Pen(Look.RuleStrong))g.DrawPath(pen,shape);
        int center=header/2-Px(2);
        Symbols.Draw(g,glyph,Px(24),center,Look.Accent,Px(17));
        Symbols.Text(g,title,heading,new Rectangle(Px(41),0,Width-Px(104),center*2),Look.Ink);
        Symbols.Text(g,Items.Count+" 项",caption,new Rectangle(Width-Px(64),0,Px(46),center*2),Look.Muted,TextFormatFlags.Right);
        using(var pen=new Pen(Look.Rule))
            g.DrawLine(pen,Px(15),header-Px(5),Width-Px(15),header-Px(5));
        if(scrollbar>0) {
            int extent=capacity*row;
            Symbols.Box(g,new Rectangle(Width-edge-scrollbar+Px(2),header+first*extent/Items.Count,Px(3),
                extent*capacity/Items.Count),Look.Muted,Px(3),Color.Transparent);
        }
    }
    void DrawRow(Graphics g,Choice choice){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int w=choice.Width-2*edge,h=choice.Height;
        bool current=choice.Checked,hover=choice.Selected;
        Color background=current?Look.Pale:hover?Look.Raised:Look.Card;
        if(current||hover)Symbols.Box(g,new Rectangle(edge,Px(1),w-1,h-Px(3)),background,Px(16),
            current?Look.Mix(Look.Pale,Look.Accent,.22f):Color.Transparent);
        var color=current?Look.Accent:hover?Look.Ink:Look.Body;
        string text=choice.Text;
        int x=edge+Px(10),split=text.IndexOf("  ",StringComparison.Ordinal);
        int right=edge+w-Px(35);
        if(choice.Range!=null){
            if(split>0)text=text.Substring(split).TrimStart();
            int cy=h/2,chapter=choice.Index;
            var badge=new Rectangle(x,cy-Px(11),Px(29),Px(22));
            Symbols.Box(g,badge,current?Look.Accent:Look.Raised,Px(11),Color.Transparent);
            if(chapter==0)Symbols.Draw(g,Glyph.Compass,x+Px(14),cy,current?Look.Pale:Look.Muted,Px(15));
            else Symbols.Text(g,chapter.ToString("00"),code,badge,current?Look.Pale:Look.Body,TextFormatFlags.HorizontalCenter);
            x+=Px(40);
            if(right-x>=Px(151)){
                Symbols.Text(g,choice.Range,code,new Rectangle(right-Px(60),0,Px(60),h),
                    current?Look.Accent:Look.Muted,TextFormatFlags.Right);
                right-=Px(68);
            }
        }else if(split>0&&text.StartsWith("P",StringComparison.Ordinal)){
            int gap=TextRenderer.MeasureText(text.Substring(0,split),code).Width+Px(6);
            Symbols.Text(g,text.Substring(0,split),code,new Rectangle(x,0,gap,h),current?Look.Accent:Look.Muted);
            x+=gap;
            text=text.Substring(split).TrimStart();
        }
        Symbols.Text(g,text,current?heading:Font,new Rectangle(x,0,right-x,h),color);
        if(current){
            int cx=edge+w-Px(17),cy=h/2;
            using(var dot=new SolidBrush(Look.Accent))g.FillEllipse(dot,cx-Px(8),cy-Px(8),Px(16),Px(16));
            using(var pen=new Pen(Look.Pale,scale*1.8f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
                g.DrawLines(pen,new[]{new Point(cx-Px(4),cy),new Point(cx-Px(1),cy+Px(3)),new Point(cx+Px(4),cy-Px(3))});
        }else if(hover){
            Symbols.Draw(g,Glyph.Arrow,edge+w-Px(17),h/2,Look.Muted,Px(15));
        }
    }
    int ActiveIndex(){
        foreach(Choice item in Items)if(item.Selected)return item.Index;
        return first;
    }
    void Highlight(int index){
        index=Math.Max(0,Math.Min(index,Items.Count-1));
        ScrollTo(Math.Min(index,Math.Max(first,index-capacity+1)));
        Items[index].Select();
    }
    void ScrollTo(int start){
        if(start!=first){
            first=start;
            SuspendLayout();
            foreach(Choice item in Items)item.Available=item.Index>=first&&item.Index<first+capacity;
            ResumeLayout(true);
            Invalidate();
        }
    }
    internal void Wheel(int delta) {
        if(delta==0)return;
        int step=-Math.Sign(delta);
        int index=ActiveIndex()+step;
        if(scrollbar!=0){
            int start=Math.Max(0,Math.Min(first+step,Items.Count-capacity));
            ScrollTo(start);
        }
        Highlight(index);
    }
    protected override void OnMouseWheel(MouseEventArgs e){Wheel(e.Delta);}
    protected override bool ProcessCmdKey(ref Message m,Keys key){
        switch(key){
            case Keys.Down:Highlight(ActiveIndex()+1);return true;
            case Keys.Up:Highlight(ActiveIndex()-1);return true;
            case Keys.Home:Highlight(0);return true;
            case Keys.End:Highlight(Items.Count-1);return true;
            case Keys.PageDown:Highlight(ActiveIndex()+capacity);return true;
            case Keys.PageUp:Highlight(ActiveIndex()-capacity);return true;
            case Keys.Enter:case Keys.Space:
                Items[ActiveIndex()].PerformClick();Close();return true;
            case Keys.Escape:case Keys.F4:case Keys.Alt|Keys.Up:
                Close();return true;
        }
        return base.ProcessCmdKey(ref m,key);
    }
    protected override void Dispose(bool disposing) {
        if(disposing){caption.Dispose();code.Dispose();itemFont.Dispose();heading.Dispose();}
        base.Dispose(disposing);
    }
}

public class FilterPicker : ComboBox {
    internal readonly StudyMenu Menu=new StudyMenu();
    internal string[] PageRanges;
    public Glyph MenuIcon=Glyph.List;
    bool hot;
    public FilterPicker(){
        SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        FlatStyle=FlatStyle.Flat;
        DrawMode=DrawMode.OwnerDrawFixed;
        DropDownStyle=ComboBoxStyle.DropDownList;
        ItemHeight=23;
        Cursor=Cursors.Hand;
        BackColor=Look.ControlFill;
        ForeColor=Look.Ink;
        Menu.Closing+=(o,e)=>{
            // Let the anchor's own click toggle this menu exactly once.
            if(e.CloseReason==ToolStripDropDownCloseReason.AppClicked&&
                Control.MouseButtons==MouseButtons.Left&&RectangleToScreen(ClientRectangle).Contains(Control.MousePosition))
                e.Cancel=true;
        };
        Menu.Closed+=delegate{
            Invalidate();
            OnDropDownClosed(EventArgs.Empty);
        };
    }
    void Open(){
        if(!Enabled||!Visible||Items.Count==0||Menu.Visible)return;
        Focus();
        OnDropDown(EventArgs.Empty);
        Menu.SuspendLayout();
        while(Menu.Items.Count>0)Menu.Items[0].Dispose();
        for(int i=0;i<Items.Count;++i){
            int index=i;
            Menu.AddChoice(GetItemText(Items[i]),delegate{
                Menu.Close();
                if(index>=Items.Count||IsDisposed)return;
                SelectedIndex=index;
                OnSelectionChangeCommitted(EventArgs.Empty);
            },PageRanges!=null&&i<PageRanges.Length?PageRanges[i]:null);
        }
        Menu.ResumeLayout(false);
        Menu.Present(this,AccessibleName??"选择项目",MenuIcon,SelectedIndex,DropDownWidth);
        Invalidate();
    }
    protected override void WndProc(ref Message m){
        const int WM_LBUTTONDOWN=0x201,WM_LBUTTONDBLCLK=0x203,CB_SHOWDROPDOWN=0x14f,CB_GETDROPPEDSTATE=0x157;
        if(Menu!=null){
            if(m.Msg==CB_GETDROPPEDSTATE){m.Result=Menu.Visible?new IntPtr(1):IntPtr.Zero;return;}
            if(m.Msg==WM_LBUTTONDOWN||m.Msg==WM_LBUTTONDBLCLK){
                if(Menu.Visible)Menu.Close();else Open();
                return;
            }
            if(m.Msg==CB_SHOWDROPDOWN){
                if(m.WParam==IntPtr.Zero)Menu.Close();else Open();
                m.Result=new IntPtr(1);return;
            }
        }
        base.WndProc(ref m);
    }
    protected override bool ProcessCmdKey(ref Message m,Keys key){
        if(key==Keys.Space||key==Keys.F4||key==(Keys.Alt|Keys.Down)||key==Keys.Enter){
            if(Menu.Visible)Menu.Close();else Open();
            return true;
        }
        return base.ProcessCmdKey(ref m,key);
    }
    protected override void OnMouseWheel(MouseEventArgs e){
        if(Menu.Visible)Menu.Wheel(e.Delta);else base.OnMouseWheel(e);
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hot=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=false;Invalidate();}
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    protected override void OnSelectedIndexChanged(EventArgs e){base.OnSelectedIndexChanged(e);Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        g.Clear(Parent==null?Look.Card:Parent.BackColor);
        if(Width<6||Height<6)return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        bool active=Menu.Visible;
        float scale=g.DpiX/96;
        var edge=active||Focused&&ShowFocusCues?Look.Accent:hot?Look.Muted:Look.RuleStrong;
        Symbols.Box(g,new Rectangle(0,0,Width-1,Height-1),active?Look.Pale:hot?Look.Raised:Look.ControlFill,15,edge);
        int x=(int)(Width-15*scale), y=Height/2, direction=active?-1:1;
        bool icon=Width>145*scale&&TextRenderer.MeasureText(Text,Font).Width<=Width-51*scale;
        int left=icon?(int)(32*scale):(int)(9*scale);
        if(icon)Symbols.Draw(g,MenuIcon,16*scale,y,active?Look.Accent:Look.Muted,16*scale);
        Symbols.Text(g,Text,Font,new Rectangle(left,0,x-left-(int)(9*scale),Height),!Enabled?Look.Disabled:active?Look.Accent:Look.Ink);
        using(var p=new Pen(active?Look.Accent:Look.Muted,1.6f*scale){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
            g.DrawLines(p,new[]{new PointF(x-4*scale,y-2*scale*direction),new PointF(x,y+2*scale*direction),new PointF(x+4*scale,y-2*scale*direction)});
    }
    protected override void Dispose(bool disposing){
        if(disposing&&Menu!=null)Menu.Dispose();
        base.Dispose(disposing);
    }
}
