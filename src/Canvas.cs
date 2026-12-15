using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

public partial class LabCanvas : Control {
    public Session Data;
    internal ShiftFrame Shift;
    sealed class ViewState {
        public float PreferredZoom=1, DisplayZoom=1;
        public Size Viewport;
        public bool Manual;
        public Dictionary<int,PointF> Locations=new Dictionary<int,PointF>();
    }
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<Session,ViewState> views=new System.Runtime.CompilerServices.ConditionalWeakTable<Session,ViewState>();
    float displayZoom=1;
    public float PreferredZoom {get{return Data==null?displayZoom:views.GetOrCreateValue(Data).PreferredZoom;}}
    public float Zoom {
        get{return displayZoom;}
        set{
            displayZoom=value;
            if(Data==null)return;
            var view=views.GetOrCreateValue(Data);
            if(!view.Manual&&value!=view.PreferredZoom)view.Locations.Clear();
            view.PreferredZoom=value;
        }
    }
    public bool Moving;
    Point pan, panStart, pointerStart;
    bool panning,groupPan;
    bool IsSequence {get{
        if(Data==null)return false;
        switch(Data.lesson.id){
            case "array":case "stack":case "queue":case "sort":case "search":case "hash":return true;
            default:return false;
        }
    }}
    public void CenterView(){pan=Point.Empty;Invalidate();}
    int movingId=-1;
    PointF offset, start,originalLocation;
    bool travelled,leftSource;
    Session layoutOwner;
    // Keep the preferred scale independent of any temporary shrink-to-fit.
    public void ShowSession(Session session,Size available){
        Data=session;
        LayoutCells();
        if(session==null)return;
        var view=views.GetOrCreateValue(session);
        if(view.Viewport!=available||view.Locations.Count!=cells.Count||OutsideViewport(available))
            FitViewport(available,false);
    }
    void ResizeDrawing(){
        Invalidate();
    }
    public bool OutsideViewport(Size size){
        return cells.Values.Any(r=>r.Left*Zoom<0||r.Top*Zoom<0||(r.Right+12)*Zoom>size.Width||(r.Bottom+22)*Zoom>size.Height);
    }
    public Action<int,int> Drop;
    public Action<int,int> Preview;
    public Action Pick;
    readonly Dictionary<int,RectangleF> cells = new Dictionary<int,RectangleF>();
    int source = -1, hover = -1;
    PointF pointer;
    public static readonly Color Ink = Look.Ink, Green = Look.Accent;
    static readonly Color Paper = Look.Card;
    readonly Font small=new Font(Look.UiFamily,13,FontStyle.Regular,GraphicsUnit.Pixel),
        tag=new Font(Look.MonoFamily,15,FontStyle.Bold,GraphicsUnit.Pixel),
        big=new Font(Look.MonoFamily,23,FontStyle.Bold,GraphicsUnit.Pixel);
    public LabCanvas(){InitEffects();frames.Tick+=Animate;DoubleBuffered=true;BackColor=Paper;TabStop=true;AccessibleName="交互画布";}
    protected override void Dispose(bool disposing){if(disposing){effectsClock.Dispose();frames.Dispose();small.Dispose();tag.Dispose();big.Dispose();}base.Dispose(disposing);}
    public void ResetDrag(){
        ink.Clear();source=hover=movingId=-1;panning=groupPan=travelled=leftSource=false;Capture=false;Invalidate();
    }
    public void LayoutCells(){
        if(layoutOwner!=Data){ResetDrag();StopEffects();FinishMotion();CenterView();Deselect();}
        if(Data==null){cells.Clear();layoutOwner=null;return;}
        var view=views.GetOrCreateValue(Data);
        if(layoutOwner!=Data)displayZoom=view.DisplayZoom;
        if(Data==layoutOwner && Data.lesson.id=="bst" && cells.Count!=Data.m.count){
            FinishMotion();view.Locations.Clear();view.Manual=false;
        }
        cells.Clear();
        var m=Data.m; string id=Data.lesson.id;
        if(id=="list"){
            for(int i=0;i<m.Nodes.Count;i++) cells[i]=new RectangleF(30+i%4*190,57+i/4*120,124,60);
        }else if(id=="graph"){
            Point[] pts={new Point(230,28),new Point(365,95),new Point(306,184),new Point(147,184),new Point(90,95)};
            for(int i=0;i<m.vertices;i++)cells[i]=new RectangleF(i<5?pts[i]:new Point(52+(i-5)%6*76,265+(i-5)/6*78),new Size(52,44));
        }else if(id=="bst"||id=="heap"){
            int col=0;
            if(m.editing==0)TreeLayout(id=="bst"?m.root:0,0,ref col);
            else {
                int first=id=="bst"?1:0, limit=first+m.count;
                for(int n=first;n<limit;n++)if(m.missing[n]==0)
                    cells[n]=new RectangleF(25+(n-first)%8*78,36+(n-first)/8*85,57,42);
            }
        }else{
            int length=id=="queue"?8:id=="hash"?7:m.count;
            for(int i=0;i<length;i++){
                if(id=="stack")cells[i]=new RectangleF(100,26+(length-1-i)*43,92,36);
                else if(id=="array")cells[i]=new RectangleF(25+i*118,60,96,52);
                else if(id=="queue")cells[i]=new RectangleF(25+i*82,60,69,47);
                else cells[i]=new RectangleF(25+i%7*77,62+i/7*78,65,47);
            }
        }
        if(id=="list"||id=="graph")foreach(int removed in m.Removed)cells.Remove(removed);
        layoutOwner=Data;
        if(!view.Manual&&(view.Viewport!=ClientSize||view.Locations.Count!=cells.Count))view.Locations.Clear();
        foreach(var pair in view.Locations){
            RectangleF r;
            if(cells.TryGetValue(pair.Key,out r)){r.Location=pair.Value;cells[pair.Key]=r;}
        }
        ResizeDrawing();
    }
    bool TreeEdge(int parent,int child){
        return cells.ContainsKey(child) && (Data.lesson.id=="bst"?child>0:Data.m.cut[child]==0);
    }
    void TreeLayout(int n,int depth,ref int col){
        var m=Data.m;bool bst=Data.lesson.id=="bst";
        if(bst?n==0:n>=m.count)return;
        TreeLayout(bst?m.left[n]:2*n+1,depth+1,ref col);
        cells[n]=new RectangleF(25+col++*74,30+depth*76,57,42);
        TreeLayout(bst?m.right[n]:2*n+2,depth+1,ref col);
    }
    static PointF Center(RectangleF r){return new PointF(r.X+r.Width/2,r.Y+r.Height/2);}
    static PointF Port(RectangleF r){return new PointF(r.Right,r.Y+r.Height*.5f);}
    void Line(Graphics g,PointF a,PointF b,bool arrow){
        using(var p=new Pen(Look.Accent,2)){
            if(arrow)p.EndCap=LineCap.ArrowAnchor;g.DrawLine(p,a,b);
        }
    }
    void TextAt(Graphics g,string txt,Font f,Color color,RectangleF r){
        using(var brush=new SolidBrush(color))
        using(var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(txt,f,brush,r,sf);
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);if(Data==null)return;
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        float step=Math.Max(12,22*Zoom);
        using(var dots=new SolidBrush(Look.Mix(Paper,Look.Body,.14f)))
            for(float x=(pan.X+10*Zoom)%step;x<Width;x+=step)
                for(float y=(pan.Y+10*Zoom)%step;y<Height;y+=step)g.FillRectangle(dots,x,y,1,1);
        if(cells.Count==0&&Drop!=null&&fx>=1){
            string message;
            switch(Data.lesson.id){
                case "list":message="链表为空，先新建节点，再设为表头";break;
                case "stack":message="空栈，输入数值后点「压栈」";break;
                case "graph":message="图中还没有顶点，点「新建顶点」开始";break;
                case "array":message="空表，输入数值后点「追加」";break;
                default:message="暂无元素";break;
            }
            TextAt(g,message,small,Look.Muted,ClientRectangle);return;
        }
        g.TranslateTransform(pan.X,pan.Y);g.ScaleTransform(Zoom,Zoom);
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        PaintRemoved(g);var m=Data.m;string id=Data.lesson.id;
        bool loop;
        var reachable=id=="list"&&Drop!=null?Data.Reachable(out loop):null;
        foreach(var entry in cells){
            int i=entry.Key;
            if(id=="list" && m.Nodes[i].next!=null)PaintEdge(g,i,m.Nodes.IndexOf(m.Nodes[i].next),reachable!=null&&!reachable.Contains(m.Nodes[i]));
            if(id=="graph")for(int j=i+1;j<m.vertices;j++)if(m.edges[i*16+j]!=0)PaintEdge(g,i,j);
            if(id=="bst"||id=="heap")foreach(int child in id=="bst"?new[]{m.left[i],m.right[i]}:new[]{2*i+1,2*i+2})
                if(TreeEdge(i,child)){
                    var a=Center(entry.Value);var b=Center(cells[child]);
                    using(var pen=new Pen(SelectedEdge(i,child)?Look.Warn:Look.Accent,SelectedEdge(i,child)?4:2))g.DrawLine(pen,a,b);
                }
        }
        if(source>=0 && cells.ContainsKey(source)){
            if(id=="list"||id=="graph")DrawInk(g);
            else if(hover<0)Line(g,Center(cells[source]),pointer,true);
        }
        var arrayChange=id=="array"&&Drop!=null&&!HasNode&&Data.pos>0?Data.Last:null;
        bool swapping=id=="array"&&source>=0&&hover>=0&&source!=hover;
        foreach(var entry in cells){
            int i=entry.Key;var r=PaintBox(i,entry.Value);
            bool accent=HasNode&&i==Data.selected;
            string value=m.values[i].ToString(),label="["+i+"]",above="";
            bool inserted=false,moved=false;
            if(id=="array"&&Drop!=null){
                above="第 "+(i+1)+" 位";
                if(swapping&&(i==hover||i==source)){
                    int from=i==source?hover:source;
                    value=m.values[from].ToString();above="预览 · "+(i+1)+" 位";label="["+from+"] → "+label;
                }else if(HasNode&&!Moving&&i==Data.selected&&m.count<32){
                    // The insertion slot precedes the selected value.
                    float x=r.Left-10;
                    using(var pen=new Pen(Look.Warn,2.5f))
                    using(var brush=new SolidBrush(Look.Warn)){
                        g.DrawLine(pen,x,r.Top-2,x,r.Bottom+2);
                        g.FillPolygon(brush,new[]{new PointF(x-5,r.Top-8),new PointF(x+5,r.Top-8),new PointF(x,r.Top)});
                    }
                }else if(arrayChange!=null){
                    var a=arrayChange.args;int from=i;
                    switch(arrayChange.name){
                        case "appendValue":inserted=i==m.count-1;break;
                        case "insertAt":inserted=i==a[0];if(i>a[0])from=i-1;break;
                        case "eraseAt":if(i>=a[0])from=i+1;break;
                        case "swapAt":from=i==a[0]?a[1]:i==a[1]?a[0]:i;break;
                    }
                    moved=from!=i;
                    if(moved)label="["+from+"] → "+label;
                    if(inserted)label="新值  "+label;
                }
            }
            if(Shift!=null){
                above=i==Shift.Write?"写入":i==Shift.Read?"读取":i>=Shift.Length?"表外":"第 "+(i+1)+" 位";
                if(i==Shift.Empty)value="·";
                accent=i==Shift.Read;inserted=i==Shift.Write;
            }
            if(id=="list"){value=m.Nodes[i].value.ToString();label=(m.head==m.Nodes[i]?"head  ·  ":"")+m.Nodes[i].Name;}
            if(id=="graph"){value=Model.Name(i);label=VertexCaption(i);}
            if(id=="stack")label=(i==m.count-1?"栈顶 ":i==0?"栈底 ":"")+label;
            if(id=="queue"){
                if((i-m.front+8)%8>=m.count)value="·";
                if(i==m.front)above=m.count==0?"空队":m.count==8?"队首 · 满":"队首";
                else if(i==(m.front+m.count)%8)above="下次入队";
                if(Drop==null)above="";
            }
            if(id=="hash" && m.used[i]==0)value="·";
            if(id=="search"){
                if(m.found==i)above="已找到";
                else if(m.found<0&&m.low<=m.high){
                    if(i==(m.low+m.high)/2)above="mid";
                    else if(i==m.low)above="low";
                    else if(i==m.high)above="high";
                }
                accent|=m.found>=0?i==m.found:i>=m.low&&i<=m.high;
                if(Drop==null)above="";
            }
            if(id=="sort")accent|=m.roundIndex<m.count-1 && (i==m.cursor||i==m.cursor+1);
            if(id=="search"||id=="sort")accent=AlgorithmFocus(i,accent);
            bool target=i==hover&&source>=0&&source!=i;
            bool outside=reachable!=null&&!reachable.Contains(m.Nodes[i])&&!accent&&!target&&i!=source;
            if(Shift!=null&&i>=Shift.Length&&!inserted&&!accent)outside=true;
            bool warm=target||inserted||above=="mid"||above=="下次入队";
            Color focus=warm?Look.Warn:outside?Look.Faint:Look.Accent;
            bool active=accent||warm||moved||source==i||(id=="queue"&&i==m.front);
            Color surface=outside?Look.Mix(Paper,Look.ControlFill,.4f):warm?Look.Mix(Look.ControlFill,Look.Warn,.14f):active?Look.Pale:Look.ControlFill;
            using(var shape=Look.Round(r,16)){
                if(target||source==i||(HasNode&&i==Data.selected))using(var halo=new Pen(Color.FromArgb(40,focus),8))g.DrawPath(halo,shape);
                using(var fill=new SolidBrush(surface))g.FillPath(fill,shape);
                using(var border=new Pen(active?focus:Look.Mix(Look.RuleStrong,Look.Body,.23f),active?2.2f:1.3f)){
                    if(outside)border.DashStyle=DashStyle.Dash;
                    g.DrawPath(border,shape);
                }
            }
            if(id=="list"){
                var area=new RectangleF(r.X,r.Y,r.Width*.60f,r.Height);
                TextAt(g,value,big,outside?Look.Muted:Ink,area);
                using(var rule=new Pen(active?Look.Mix(focus,surface,.5f):Look.RuleStrong))
                    g.DrawLine(rule,area.Right,r.Y+10,area.Right,r.Bottom-10);
                var port=Port(r);
                using(var ring=new SolidBrush(Color.FromArgb(source==i?84:34,focus)))g.FillEllipse(ring,port.X-10,port.Y-10,20,20);
                using(var portBrush=new SolidBrush(focus))g.FillEllipse(portBrush,port.X-6,port.Y-6,12,12);
                TextAt(g,"next",tag,focus,new RectangleF(area.Right,r.Y,r.Width-area.Width-5,r.Height));
                TextAt(g,label,tag,active?focus:m.head==m.Nodes[i]?Look.Accent:Look.Body,new RectangleF(r.X-8,r.Bottom+3,r.Width+16,20));
            }else{
                TextAt(g,value,value.Length>=4&&r.Width<73?tag:big,outside?Look.Muted:Ink,r);
                if(above!="")TextAt(g,above,small,active?focus:Look.Muted,new RectangleF(r.X-4,r.Y-25,r.Width+8,22));
                if(id=="stack")TextAt(g,label,small,i==m.count-1?Green:Look.Muted,new RectangleF(r.Right+3,r.Y,70,r.Height));
                else TextAt(g,label,small,active?focus:Look.Body,new RectangleF(r.X-9,r.Bottom+2,r.Width+18,20));
            }
        }
    }
    PointF Logical(MouseEventArgs e){return new PointF((e.X-pan.X)/Zoom,(e.Y-pan.Y)/Zoom);}
    public Point Position(int i,bool port){var r=cells[i];var p=port?Port(r):Center(r);return new Point(pan.X+(int)(p.X*Zoom),pan.Y+(int)(p.Y*Zoom));}
    protected bool HasCell(int i){return cells.ContainsKey(i);}
    protected virtual bool AlgorithmFocus(int i,bool fallback){return fallback;}
    protected virtual string VertexCaption(int id){return "顶点 "+id;}
    protected float CellHeight(int i){return cells[i].Height;}
    protected void ArrangeListPreview(int[] order){
        if(order.Length==0||Width<80||Height<70)return;
        int columns=Math.Min(order.Length,Math.Max(5,(int)Math.Ceiling(Math.Sqrt(order.Length*1.5))));
        int rows=(order.Length+columns-1)/columns;
        Zoom=Math.Min(1.1f,Math.Min(Width/(columns*147f+20),Height/(rows*125f+48)));
        float left=(Width/Zoom-columns*147+23)/2,top=(Height/Zoom-rows*125+44)/2;
        for(int k=0;k<order.Length;k++){
            RectangleF rect;if(!cells.TryGetValue(order[k],out rect))continue;
            rect.Location=new PointF(left+k%columns*147,top+k/columns*125);
            cells[order[k]]=rect;
        }
        Invalidate();
    }
    int Hit(PointF p){
        foreach(var pair in cells){
            var r=pair.Value;
            if(Data.lesson.id=="list"&&Distance(p,Port(r))<Math.Min(13,Math.Max(8,9/Zoom)))return pair.Key;
            r.Inflate(6,3);if(r.Contains(p))return pair.Key;
        }
        return -1;
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);if(Data==null)return;
        if(e.Button!=MouseButtons.Left&&e.Button!=MouseButtons.Middle)return;
        StopEffects();FinishMotion();Focus();pointer=Logical(e);int i=Hit(pointer);
        if(e.Button==MouseButtons.Middle||i<0){
            ResetDrag();panStart=pan;pointerStart=e.Location;panning=true;Capture=true;return;
        }
        Deselect();HasNode=true;
        Data.selected=i;string id=Data.lesson.id;start=pointer;travelled=leftSource=false;
        if(Moving){
            if(IsSequence){
                panStart=pan;pointerStart=e.Location;panning=groupPan=true;
            }else{
                movingId=i;originalLocation=cells[i].Location;
                offset=new PointF(pointer.X-cells[i].X,pointer.Y-cells[i].Y);
            }
            Capture=true;
            if(Pick!=null)Pick();Invalidate();return;
        }
        if(id=="graph"||id=="array"||id=="list"){
            source=i;ink.Clear();AddInk(id=="list"?Port(cells[i]):pointer);AddInk(pointer);Capture=true;
        }
        if(Pick!=null)Pick();Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(panning){
            pan=new Point(panStart.X+e.X-pointerStart.X,panStart.Y+e.Y-pointerStart.Y);
            if(cells.Count>0){
                // Keep at least one cell visible even after a long drag.
                pan.X=(int)Clamp(pan.X,24-cells.Values.Max(r=>r.Right)*Zoom,Width-24-cells.Values.Min(r=>r.Left)*Zoom);
                pan.Y=(int)Clamp(pan.Y,20-cells.Values.Max(r=>r.Bottom)*Zoom,Height-20-cells.Values.Min(r=>r.Top)*Zoom);
            }
            Invalidate();return;
        }
        base.OnMouseMove(e);pointer=Logical(e);
        if(movingId>=0){
            var r=cells[movingId];r.Location=new PointF(Clamp(pointer.X-offset.X,12-pan.X/Zoom,Math.Max(12,Width/Zoom-r.Width-12)-pan.X/Zoom),Clamp(pointer.Y-offset.Y,20-pan.Y/Zoom,Math.Max(20,Height/Zoom-r.Height-24)-pan.Y/Zoom));
            cells[movingId]=r;Invalidate();return;
        }
        if(source<0)return;AddInk(pointer);
        if(Distance(pointer,start)*Zoom>5)travelled=true;
        if(travelled&&Hit(pointer)!=source&&Distance(pointer,start)*Zoom>14)leftSource=true;
        int hit=DropTarget(e);
        if(hit!=hover){hover=hit;if(Preview!=null)Preview(source,hit);}Invalidate();
    }
    // A self loop is intentional only if the user has left the source and
    // returned. Tiny movements on the next port must remain a click.
    int DropTarget(MouseEventArgs e){
        if(!ClientRectangle.Contains(e.Location))return -1;
        int target=Hit(Logical(e));
        if(target!=source)return target;
        return Data.lesson.id=="list"&&leftSource?target:-1;
    }
    void FinishMove(bool commit){
        if(movingId<0||!cells.ContainsKey(movingId))return;
        var r=cells[movingId];var padded=r;padded.Inflate(7,3);
        if(!commit||cells.Any(p=>p.Key!=movingId&&p.Value.IntersectsWith(padded))){
            r.Location=originalLocation;cells[movingId]=r;
        }else if(originalLocation!=r.Location){
            var view=views.GetOrCreateValue(layoutOwner);view.Manual=true;
            view.Locations[movingId]=r.Location;
        }
    }
    public bool CancelGesture(){
        if(source<0&&movingId<0&&!panning)return false;
        bool preview=source>=0;
        if(panning)pan=panStart;
        FinishMove(false);ResetDrag();
        if(preview&&Preview!=null)Preview(-1,-1);
        return true;
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(panning){
            OnMouseMove(e);
            if(!groupPan&&e.Button==MouseButtons.Left && Math.Abs(e.X-pointerStart.X)+Math.Abs(e.Y-pointerStart.Y)<4){
                pan=panStart;Deselect();SelectEdgeAt(Logical(e));if(Pick!=null)Pick();
            }
            ResetDrag();Invalidate();return;
        }
        base.OnMouseUp(e);
        if(movingId>=0){OnMouseMove(e);FinishMove(true);ResetDrag();return;}
        if(source<0)return;
        int from=source,to=DropTarget(e);AddInk(Logical(e));
        if(to>=0)ReleaseInk(from,to);
        ResetDrag();
        if(to>=0){if(Drop!=null)Drop(from,to);}
        else if(Preview!=null)Preview(-1,-1);Invalidate();
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);
        if(!Capture)CancelGesture();
    }
}
