using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

public partial class LabCanvas {
    readonly List<PointF> ink=new List<PointF>();
    readonly Timer frames=new Timer{Interval=16};
    readonly System.Diagnostics.Stopwatch elapsed=new System.Diagnostics.Stopwatch();
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<Session,Dictionary<string,PointF>> bends=new System.Runtime.CompilerServices.ConditionalWeakTable<Session,Dictionary<string,PointF>>();
    PointF[] fromStroke;
    string settling;
    Dictionary<int,PointF> beginLayout,endLayout;
    float phase=1;
    static float Distance(PointF a,PointF b){float x=b.X-a.X,y=b.Y-a.Y;return (float)Math.Sqrt(x*x+y*y);}
    static PointF Mix(PointF a,PointF b,float t){return new PointF(a.X+(b.X-a.X)*t,a.Y+(b.Y-a.Y)*t);}
    static float Clamp(float x,float a,float b){return Math.Max(a,Math.Min(b,x));}
    bool Graph {get{return Data.lesson.id=="graph";}}
    string Key(int a,int b){if(Graph&&a>b){int t=a;a=b;b=t;}return a+"/"+b;}
    static PointF Boundary(RectangleF r,PointF target){
        var c=Center(r);float x=target.X-c.X,y=target.Y-c.Y;
        float scale=Math.Max(Math.Abs(x)/(r.Width/2),Math.Abs(y)/(r.Height/2));
        return scale<.001f?c:new PointF(c.X+x/scale,c.Y+y/scale);
    }
    PointF[] Curve(int i,int j){
        var a=cells[i];var b=cells[j];
        var start=Graph?Boundary(a,Center(b)):Port(a);
        var end=Graph?Boundary(b,Center(a)):Boundary(b,start);
        PointF c1,c2,bend;bool saved=bends.GetOrCreateValue(Data).TryGetValue(Key(i,j),out bend);
        if(Graph&&i>j)bend=new PointF(-bend.Y,-bend.X);
        if(i==j){end=new PointF(b.X+b.Width/2,b.Top);c1=new PointF(start.X+48,start.Y-7);c2=new PointF(end.X+28,end.Y-45);}
        else{
            float dx=end.X-start.X,dy=end.Y-start.Y,len=Math.Max(1,Distance(start,end));
            if(!saved){float normal=Graph?0:(Math.Abs(i-j)>1||dx<0?-.33f:0);bend=new PointF(normal,normal);}
            float first=Clamp(bend.X*len,-210,210),second=Clamp(bend.Y*len,-210,210);
            c1=Mix(start,end,.33f);c2=Mix(start,end,.67f);
            c1.X-=dy/len*first;c2.X-=dy/len*second;c1.Y+=dx/len*first;c2.Y+=dx/len*second;
            if(!Graph&&dx<0){c1.X=start.X+38;c1.Y=Math.Min(a.Top,b.Top)-36-Math.Abs(first);c2.Y=c1.Y;}
        }
        var pts=new PointF[41];
        for(int k=0;k<pts.Length;k++){float t=k/40f,u=1-t;pts[k]=new PointF(u*u*u*start.X+3*u*u*t*c1.X+3*u*t*t*c2.X+t*t*t*end.X,u*u*u*start.Y+3*u*u*t*c1.Y+3*u*t*t*c2.Y+t*t*t*end.Y);}
        return pts;
    }
    void PaintEdge(Graphics g,int a,int b){
        var pts=Curve(a,b);
        if(settling==Key(a,b)&&fromStroke!=null)
            for(int k=0;k<pts.Length;k++)pts[k]=Mix(fromStroke[k],pts[k],phase);
        if(fx<1&&newWires!=null&&newWires.Contains(Key(a,b))&&settling!=Key(a,b))pts=pts.Take(Math.Max(2,(int)(pts.Length*fx))).ToArray();bool selected=SelectedEdge(a,b);
        if(selected)using(var halo=new Pen(Color.FromArgb(75,Look.Accent),10)){halo.LineJoin=LineJoin.Round;g.DrawLines(halo,pts);}
        using(var pen=new Pen(selected?Look.Accent:Green,selected?4:2.5f)){
            pen.LineJoin=LineJoin.Round;pen.StartCap=LineCap.Round;pen.EndCap=Graph?LineCap.Round:LineCap.ArrowAnchor;
            g.DrawLines(pen,pts);
            if(!Graph){var e=pts.Last();var prev=pts[Math.Max(0,pts.Length-3)];double ang=Math.Atan2(e.Y-prev.Y,e.X-prev.X);
                using(var brush=new SolidBrush(Green))g.FillPolygon(brush,new[]{e,new PointF(e.X-(float)Math.Cos(ang-.43)*10,e.Y-(float)Math.Sin(ang-.43)*10),new PointF(e.X-(float)Math.Cos(ang+.43)*10,e.Y-(float)Math.Sin(ang+.43)*10)});}
        }
    }
    void AddInk(PointF p){
        if(ink.Count==0||Distance(ink.Last(),p)>=2.5f)ink.Add(p);
        if(ink.Count>1024){for(int i=ink.Count-2;i>0;i-=2)ink.RemoveAt(i);}
    }
    void DrawInk(Graphics g){
        if(ink.Count<2)return;
        using(var pen=new Pen(Color.FromArgb(214,Look.Accent),3)){pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;g.DrawLines(pen,ink.ToArray());}
    }
    void ReleaseInk(int a,int b){
        if(a<0||b<0||ink.Count<2||Moving||!(Graph||Data.lesson.id=="list"))return;
        if(Graph&&Data.m.edges[a*16+b]!=0)return;
        var start=ink.First();var end=ink.Last();float dx=end.X-start.X,dy=end.Y-start.Y,len=Math.Max(1,Distance(start,end));
        float sumLeft=0,sumRight=0,leftWeight=0,rightWeight=0,total=0;var lengths=new float[ink.Count];
        for(int k=1;k<ink.Count;k++){
            var p=Mix(ink[k-1],ink[k],.5f);float d=Distance(ink[k-1],ink[k]);total+=d;lengths[k]=total;
            float along=Clamp(((p.X-start.X)*dx+(p.Y-start.Y)*dy)/(len*len),0,1);
            float deviation=((p.Y-start.Y)*dx-(p.X-start.X)*dy)/len;
            float left=(1-along)*(1-along)*d,right=along*along*d;
            sumLeft+=deviation*left;leftWeight+=left;sumRight+=deviation*right;rightWeight+=right;
        }
        var bend=new PointF(Clamp(2.5f*sumLeft/(Math.Max(1,leftWeight)*len),-1.2f,1.2f),Clamp(2.5f*sumRight/(Math.Max(1,rightWeight)*len),-1.2f,1.2f));
        bends.GetOrCreateValue(Data)[Key(a,b)]=Graph&&a>b?new PointF(-bend.Y,-bend.X):bend;
        fromStroke=new PointF[41];int seg=1;
        for(int k=0;k<=40;k++){float d=total*k/40;while(seg<lengths.Length-1&&lengths[seg]<d)seg++;fromStroke[k]=Mix(ink[seg-1],ink[seg],(d-lengths[seg-1])/Math.Max(.001f,lengths[seg]-lengths[seg-1]));}
        if(Graph&&a>b)Array.Reverse(fromStroke);settling=Key(a,b);StartFrames();
    }
    void StartFrames(){phase=0;elapsed.Restart();frames.Start();}
    void FinishMotion(){
        if(endLayout!=null)foreach(var entry in endLayout){if(!cells.ContainsKey(entry.Key))continue;var r=cells[entry.Key];r.Location=entry.Value;cells[entry.Key]=r;}
        frames.Stop();beginLayout=endLayout=null;fromStroke=null;settling=null;phase=1;
    }
    void Animate(object sender,EventArgs e){
        float t=Clamp((float)elapsed.Elapsed.TotalMilliseconds/240f,0,1);phase=1-(1-t)*(1-t)*(1-t);
        if(endLayout!=null)foreach(var entry in endLayout){if(cells.ContainsKey(entry.Key)){var r=cells[entry.Key];r.Location=Mix(beginLayout[entry.Key],entry.Value,phase);cells[entry.Key]=r;}}
        if(t>=1){FinishMotion();ResizeDrawing();}Invalidate();
    }
    // Pack only when projecting a dense drawing would overlap node labels.
    public void FitViewport(Size available,bool animate){
        FinishMotion();if(cells.Count==0||available.Width<80||available.Height<70)return;
        var ids=cells.Keys.ToArray();float w=available.Width-18,h=available.Height-12;
        float mw=cells.Values.Max(r=>r.Width),mh=cells.Values.Max(r=>r.Height);
        float minX=cells.Values.Min(r=>r.Left),maxX=cells.Values.Max(r=>r.Left),minY=cells.Values.Min(r=>r.Top),maxY=cells.Values.Max(r=>r.Top);
        float z=Math.Min(Zoom,Math.Min(w/(mw+50),h/(mh+62)));
        if(Graph||Data.lesson.id=="bst"||Data.lesson.id=="heap")z=Math.Min(z,Math.Min(w/(maxX-minX+mw+40),h/(maxY-minY+mh+55)));var targets=new Dictionary<int,PointF>();float sx=Math.Min(1,(w/z-mw-38)/Math.Max(1,maxX-minX)),sy=Math.Min(1,(h/z-mh-54)/Math.Max(1,maxY-minY));
        float x0=(w/z-mw-(maxX-minX)*sx)/2,y0=(h/z-mh-(maxY-minY)*sy)/2-4;
        foreach(int id in ids){var r=cells[id];targets[id]=new PointF(x0+(r.X-minX)*sx,y0+(r.Y-minY)*sy);}
        bool overlap=ids.Any(i=>ids.Any(j=>i<j&&Math.Abs(targets[i].X-targets[j].X)<mw+8&&Math.Abs(targets[i].Y-targets[j].Y)<mh+20));
        if(overlap){
            int cols=Enumerable.Range(1,ids.Length).OrderByDescending(c=>Math.Min(w/(c*(mw+26)),h/(Math.Ceiling((double)ids.Length/c)*(mh+40)))).First();
            int rows=(ids.Length+cols-1)/cols;z=Math.Min(z,Math.Min(w/(cols*(mw+26)),h/(rows*(mh+40))));
            var ordered=ids.OrderBy(id=>cells[id].Top/(mh+35)).ThenBy(id=>cells[id].Left).ToArray();
            for(int k=0;k<ids.Length;k++)targets[ordered[k]]=new PointF((k%cols+.5f)*w/z/cols-mw/2,(k/cols+.5f)*h/z/rows-mh/2-4);
        }
        Zoom=z;var stored=layouts.GetOrCreateValue(Data);
        beginLayout=cells.ToDictionary(x=>x.Key,x=>x.Value.Location);endLayout=targets;
        foreach(var pair in targets)stored[pair.Key]=pair.Value;
        if(animate){StartFrames();}else{FinishMotion();ResizeDrawing();}
    }
}
