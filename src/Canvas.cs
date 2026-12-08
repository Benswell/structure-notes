using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

public partial class LabCanvas : Control {
    public Session Data;
    public float Zoom = 1;
    public bool Moving;
    Point pan, panStart, pointerStart;
    bool panning;
    public void CenterView(){pan=Point.Empty;Invalidate();}
    int movingId=-1;
    PointF offset, start;
    bool travelled;
    Session layoutOwner;
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<Session,Dictionary<int,PointF>> layouts=new System.Runtime.CompilerServices.ConditionalWeakTable<Session,Dictionary<int,PointF>>();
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
    readonly Font small=new Font("Microsoft YaHei UI",9), big=new Font("Consolas",17,FontStyle.Bold);
    public LabCanvas(){InitEffects();frames.Tick+=Animate;DoubleBuffered=true;BackColor=Paper;TabStop=true;AccessibleName="交互画布";}
    protected override void Dispose(bool disposing){if(disposing){effectsClock.Dispose();frames.Dispose();small.Dispose();big.Dispose();}base.Dispose(disposing);}
    public void ResetDrag(){ink.Clear();source=hover=movingId=-1;panning=false;Capture=false;}
    public void LayoutCells(){
        if(Data!=null && Data==layoutOwner && Data.lesson.id=="bst" && cells.Count!=Data.m.count){
            FinishMotion();layouts.Remove(Data);
        }
        if(layoutOwner!=Data){StopEffects();FinishMotion();CenterView();Deselect();}cells.Clear();if(Data==null)return;
        var m=Data.m; string id=Data.lesson.id;
        if(id=="list"){
            for(int i=0;i<m.Nodes.Count;i++) cells[i]=new RectangleF(30+i%4*169,57+i/4*113,119,60);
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
                if(id=="stack")cells[i]=new RectangleF(100,26+(length-1-i)*40,126,35);
                else cells[i]=new RectangleF(25+i%7*77,62+i/7*78,65,47);
            }
        }
        if(id=="list"||id=="graph")foreach(int removed in m.Removed)cells.Remove(removed);
        layoutOwner=Data;
        foreach(var pair in layouts.GetOrCreateValue(Data)){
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
        using(var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
            g.DrawString(txt,f,brush,r,sf);
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);if(Data==null)return;
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        float step=Math.Max(5,18*Zoom);
        using(var dots=new SolidBrush(Color.FromArgb(47,49,55)))
            for(float x=(pan.X+10*Zoom)%step;x<Width;x+=step)
                for(float y=(pan.Y+10*Zoom)%step;y<Height;y+=step)g.FillRectangle(dots,x,y,1,1);
        g.TranslateTransform(pan.X,pan.Y);g.ScaleTransform(Zoom,Zoom);
        PaintRemoved(g);var m=Data.m;string id=Data.lesson.id;
        foreach(var entry in cells){
            int i=entry.Key;
            if(id=="list" && m.Nodes[i].next!=null)PaintEdge(g,i,m.Nodes.IndexOf(m.Nodes[i].next));
            if(id=="graph")for(int j=i+1;j<m.vertices;j++)if(m.edges[i*16+j]!=0)PaintEdge(g,i,j);
            if(id=="bst"||id=="heap")foreach(int child in id=="bst"?new[]{m.left[i],m.right[i]}:new[]{2*i+1,2*i+2})
                if(TreeEdge(i,child)){
                    var a=Center(entry.Value);var b=Center(cells[child]);
                    using(var pen=new Pen(SelectedEdge(i,child)?Look.Warn:Look.Accent,SelectedEdge(i,child)?4:2))g.DrawLine(pen,a,b);
                }
        }
        foreach(var entry in cells){
            int i=entry.Key;var r=PaintBox(i,entry.Value);
            bool accent=HasNode&&i==Data.selected;
            string value=m.values[i].ToString(),label="["+i+"]";
            if(id=="list"){value=m.Nodes[i].value.ToString();label=(m.head==m.Nodes[i]?"head  ·  ":"")+m.Nodes[i].Name;}
            if(id=="graph"){value=Model.Name(i);label=VertexCaption(i);}
            if(id=="stack")label=i==m.count-1?"栈顶":"";
            if(id=="queue"){if((i-m.front+8)%8>=m.count)value="·";label=(i==m.front?"首 ":"")+label;}
            if(id=="hash" && m.used[i]==0)value="·";
            if(id=="search")accent=m.found>=0?i==m.found:i>=m.low&&i<=m.high;
            if(id=="sort")accent=m.roundIndex<m.count-1 && (i==m.cursor||i==m.cursor+1);
            using(var fill=new SolidBrush(i==hover?Color.FromArgb(44,74,115):accent?Look.Pale:Look.ControlFill))
            using(var p=new Pen(accent?Green:Color.FromArgb(89,95,109),accent?2.3f:1.3f)){
                using(var shape=Look.Round(r,14)){g.FillPath(fill,shape);g.DrawPath(p,shape);}
            }
            if(id=="list"){
                var area=new RectangleF(r.X+4,r.Y+1,r.Width*.59f,r.Height-2);TextAt(g,value,big,Ink,area);
                using(var rule=new Pen(Color.FromArgb(68,72,83)))g.DrawLine(rule,r.X+r.Width*.63f,r.Y+8,r.X+r.Width*.63f,r.Bottom-8);
            }else TextAt(g,value,big,Ink,r);
            if(id=="stack")TextAt(g,label,small,Green,new RectangleF(r.Right+3,r.Y,50,r.Height));
            else TextAt(g,label,small,Ink,new RectangleF(r.X-9,r.Bottom+2,r.Width+18,20));
            if(id=="list"){
                var p=Port(r);using(var portBrush=new SolidBrush(Green))g.FillEllipse(portBrush,p.X-6,p.Y-6,12,12);
                TextAt(g,"next",small,Green,new RectangleF(r.Right-37,r.Y+3,32,r.Height-6));
            }
        }
        if(source>=0 && cells.ContainsKey(source))
            {if(id=="list"||id=="graph")DrawInk(g);else Line(g,Center(cells[source]),pointer,true);}
    }
    PointF Logical(MouseEventArgs e){return new PointF((e.X-pan.X)/Zoom,(e.Y-pan.Y)/Zoom);}
    public Point Position(int i,bool port){var r=cells[i];var p=port?Port(r):Center(r);return new Point(pan.X+(int)(p.X*Zoom),pan.Y+(int)(p.Y*Zoom));}
    protected bool HasCell(int i){return cells.ContainsKey(i);}
    protected virtual string VertexCaption(int id){return "顶点 "+id;}
    protected float CellHeight(int i){return cells[i].Height;}
    protected void ArrangeListPreview(int[] order){
        if(order.Length==0||Width<80||Height<70)return;
        int columns=Math.Min(order.Length,Math.Max(5,(int)Math.Ceiling(Math.Sqrt(order.Length*1.5))));
        int rows=(order.Length+columns-1)/columns;
        Zoom=Math.Min(1.1f,Math.Min(Width/(columns*147f+20),Height/(rows*125f+48)));
        float left=(Width/Zoom-columns*147+28)/2,top=(Height/Zoom-rows*125+44)/2;
        for(int k=0;k<order.Length;k++){
            RectangleF rect;if(!cells.TryGetValue(order[k],out rect))continue;
            rect.Location=new PointF(left+k%columns*147,top+k/columns*125);
            cells[order[k]]=rect;
        }
        Invalidate();
    }
    int Hit(PointF p){foreach(var pair in cells){var r=pair.Value;r.Inflate(6,3);if(r.Contains(p))return pair.Key;}return -1;}
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);if(Data==null)return;
        if(e.Button==MouseButtons.Middle || (e.Button==MouseButtons.Left && Hit(Logical(e))<0)){
            ResetDrag();Focus();panStart=pan;pointerStart=e.Location;panning=true;Capture=true;return;
        }
        if(e.Button!=MouseButtons.Left)return;
        StopEffects();FinishMotion();Focus();pointer=Logical(e);int i=Hit(pointer);Deselect();if(i<0){SelectEdgeAt(pointer);if(Pick!=null)Pick();Invalidate();return;}HasNode=true;
        Data.selected=i;string id=Data.lesson.id;start=pointer;travelled=false;
        if(Moving){
            movingId=i;offset=new PointF(pointer.X-cells[i].X,pointer.Y-cells[i].Y);Capture=true;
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
            Invalidate();return;
        }
        base.OnMouseMove(e);pointer=Logical(e);
        if(movingId>=0){
            var r=cells[movingId];r.Location=new PointF(Clamp(pointer.X-offset.X,12-pan.X/Zoom,Math.Max(12,Width/Zoom-r.Width-12)-pan.X/Zoom),Clamp(pointer.Y-offset.Y,20-pan.Y/Zoom,Math.Max(20,Height/Zoom-r.Height-24)-pan.Y/Zoom));
            cells[movingId]=r;layouts.GetOrCreateValue(layoutOwner)[movingId]=r.Location;Invalidate();return;
        }
        if(source<0)return;AddInk(pointer);
        if(Math.Abs(pointer.X-start.X)+Math.Abs(pointer.Y-start.Y)>5)travelled=true;
        int hit=Hit(pointer);
        if(hit!=hover){hover=hit;if(Preview!=null)Preview(source,hit);}Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(panning){
            OnMouseMove(e);
            if(e.Button==MouseButtons.Left && Math.Abs(e.X-pointerStart.X)+Math.Abs(e.Y-pointerStart.Y)<4){
                pan=panStart;Deselect();SelectEdgeAt(Logical(e));if(Pick!=null)Pick();
            }
            ResetDrag();Invalidate();return;
        }
        base.OnMouseUp(e);if(movingId>=0){OnMouseMove(e);ResetDrag();ResizeDrawing();return;}if(source<0)return;int from=source,to=Hit(Logical(e));AddInk(Logical(e));if(travelled||from!=to)ReleaseInk(from,to);ResetDrag();
        if(to>=0 && (to!=from||(Data.lesson.id=="list"&&travelled))){if(Drop!=null)Drop(from,to);}
        else if(Preview!=null)Preview(-1,-1);Invalidate();
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        if(!Capture)panning=false;
        base.OnMouseCaptureChanged(e);if(!Capture && movingId>=0){movingId=-1;ResizeDrawing();}if(!Capture && source>=0){source=hover=-1;if(Preview!=null)Preview(-1,-1);Invalidate();}
    }
}
