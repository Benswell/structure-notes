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
    static PointF Cubic(PointF start,PointF c1,PointF c2,PointF end,float t){
        float u=1-t;
        return new PointF(u*u*u*start.X+3*u*u*t*c1.X+3*u*t*t*c2.X+t*t*t*end.X,
                          u*u*u*start.Y+3*u*u*t*c1.Y+3*u*t*t*c2.Y+t*t*t*end.Y);
    }
    PointF[] Curve(int i,int j){
        var a=cells[i];var b=cells[j];
        var start=Graph?Boundary(a,Center(b)):Port(a);
        var end=Graph?Boundary(b,Center(a)):Boundary(b,start);
        PointF c1,c2,bend;bool saved=bends.GetOrCreateValue(Data).TryGetValue(Key(i,j),out bend);
        if(Graph&&i>j)bend=new PointF(-bend.Y,-bend.X);
        if(i==j){
            end=new PointF(b.X+b.Width/2,b.Top);
            float right=Clamp((Width-pan.X-4)/Zoom-start.X,6,48);
            float up=Clamp(end.Y+(pan.Y-4)/Zoom,6,45);
            c1=new PointF(start.X+right,start.Y-7);c2=new PointF(end.X+28,end.Y-up);
        }
        else{
            float dx=end.X-start.X,dy=end.Y-start.Y,len=Math.Max(1,Distance(start,end));
            if(!saved){float normal=Graph?0:(Math.Abs(i-j)>1||dx<0?-.33f:0);bend=new PointF(normal,normal);}
            float first=Clamp(bend.X*len,-210,210),second=Clamp(bend.Y*len,-210,210);
            c1=Mix(start,end,.33f);c2=Mix(start,end,.67f);
            c1.X-=dy/len*first;c2.X-=dy/len*second;c1.Y+=dx/len*first;c2.Y+=dx/len*second;
            if(!Graph&&dx<0){
                // First clear the source box, then land above the target's next port.
                end=new PointF(b.X+b.Width*.5f,b.Top);
                float room=Clamp((Width-4)/Zoom-start.X,10,26);
                var shoulder=new PointF(start.X+room,a.Top);
                float lift=Math.Min(150,Math.Max(50,36+Math.Abs(first)));
                float y=Math.Max(4/Zoom,Math.Min(a.Top,b.Top)-lift);
                var arc=new PointF[41];
                for(int k=0;k<8;k++)arc[k]=Cubic(start,new PointF(shoulder.X,start.Y),new PointF(shoulder.X,a.Top+16),shoulder,k/8f);
                for(int k=8;k<=40;k++)arc[k]=Cubic(shoulder,new PointF(shoulder.X,y),new PointF(end.X,y),end,(k-8)/32f);
                return arc;
            }else if(!Graph&&dx>0&&Math.Abs(dy)<24){
                RouteListEdge(i,j,start,end,ref c1,ref c2);
            }
        }
        var pts=new PointF[41];
        for(int k=0;k<pts.Length;k++)pts[k]=Cubic(start,c1,c2,end,k/40f);
        return pts;
    }
    // Both rendering and hit-testing use Curve. Preserve the hand-drawn bend
    // unless it would pass behind an intermediate node or leave the viewport.
    void RouteListEdge(int from,int to,PointF start,PointF end,ref PointF c1,ref PointF c2){
        float span=end.X-start.X;
        float above=Math.Max(0,Math.Min(start.Y,end.Y)-5/Zoom);
        float below=Math.Max(0,(Height-5)/Zoom-Math.Max(start.Y,end.Y));
        float clearance=0;
        foreach(var entry in cells){
            if(entry.Key==from||entry.Key==to)continue;
            var r=entry.Value;
            if(r.Left<=start.X||r.Right>=end.X||r.Top>Math.Max(start.Y,end.Y)||r.Bottom<Math.Min(start.Y,end.Y))continue;
            clearance=Math.Max(clearance,r.Height*.5f+20);
        }
        if(clearance>0){
            // Allow room below the boxes for the node names as well.
            float bend=((c1.Y-start.Y)+(c2.Y-end.Y))*.375f;
            bool down=below>=clearance+24&&(bend>12||above<clearance-4);
            float height=down?Math.Max(clearance+24,bend):Math.Max(clearance,-bend);
            float lift=(down?1:-1)*Math.Min(height,down?below:above)*4/3;
            float inset=Math.Min(24,span*.08f);
            c1=new PointF(start.X+inset,start.Y+lift);
            c2=new PointF(end.X-inset,end.Y+lift);
        }else{
            c1.Y=start.Y+Clamp(c1.Y-start.Y,-above*4/3,below*4/3);
            c2.Y=end.Y+Clamp(c2.Y-end.Y,-above*4/3,below*4/3);
        }
    }
    void PaintEdge(Graphics g,int a,int b,bool dim=false){
        if(!cells.ContainsKey(a)||!cells.ContainsKey(b))return;
        var pts=Curve(a,b);
        if(settling==Key(a,b)&&fromStroke!=null)
            for(int k=0;k<pts.Length;k++)pts[k]=Mix(fromStroke[k],pts[k],phase);
        if(fx<1&&newWires!=null&&newWires.Contains(Key(a,b))&&settling!=Key(a,b))pts=pts.Take(Math.Max(2,(int)(pts.Length*fx))).ToArray();bool selected=SelectedEdge(a,b);
        if(selected)using(var halo=new Pen(Color.FromArgb(65,Look.Warn),10)){halo.LineJoin=LineJoin.Round;g.DrawLines(halo,pts);}
        Color wire=selected?Look.Warn:dim?Look.Faint:Green;
        using(var pen=new Pen(wire,selected?4:2.5f)){
            pen.LineJoin=LineJoin.Round;pen.StartCap=LineCap.Round;pen.EndCap=Graph?LineCap.Round:LineCap.ArrowAnchor;
            g.DrawLines(pen,pts);
            if(!Graph){var e=pts.Last();var prev=pts[Math.Max(0,pts.Length-3)];double ang=Math.Atan2(e.Y-prev.Y,e.X-prev.X);
                using(var brush=new SolidBrush(wire))g.FillPolygon(brush,new[]{e,new PointF(e.X-(float)Math.Cos(ang-.43)*10,e.Y-(float)Math.Sin(ang-.43)*10),new PointF(e.X-(float)Math.Cos(ang+.43)*10,e.Y-(float)Math.Sin(ang+.43)*10)});}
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
    // Indexed structures reflow in index order, including after a zoom change.
    // A stack fills a column from the bottom up. All eight queue slots stay
    // together so the wrap from slot 7 to slot 0 is unambiguous.
    void FitSequence(Size available,bool animate,ViewState view){
        var first=cells[0];int count=cells.Count;
        string id=Data.lesson.id;
        bool stack=id=="stack",queue=id=="queue";
        float pitchX=first.Width+(stack?84:id=="array"?22:14);
        float pitchY=first.Height+(stack?7:57);
        float width=available.Width-10,height=available.Height-6;
        int columns=1,rows=1;
        float z=0;
        for(int c=1;c<=count;c++){
            bool singleRow=queue||(id=="array"&&count<=6&&width>=count*pitchX*.77f);
            if(singleRow&&c!=count)continue;
            int n=(count+c-1)/c;
            float scale=Math.Min(PreferredZoom,Math.Min(width/(c*pitchX),height/(n*pitchY)));
            if(scale>z||(!stack&&scale==z)){
                z=scale;columns=c;rows=n;
            }
        }
        var startX=(available.Width/z-columns*pitchX)/2+(stack?5:(pitchX-first.Width)/2);
        var startY=(available.Height/z-rows*pitchY)/2+(pitchY-first.Height)/2;
        // Reserve the leftmost element as a visual anchor during a one-row
        // insertion. Otherwise even unaffected items appear to slide left.
        if(id=="array"&&rows==1&&oldBoxes!=null&&oldBoxes.Count>0&&oldBoxes.ContainsKey(0)
            &&oldBoxes.Values.All(r=>Math.Abs(r.Y-oldBoxes[0].Y)<1)&&Zoom==z){
            float prior=oldBoxes[0].X;
            if(prior>=8&&prior+(count-1)*pitchX+first.Width+8<=available.Width/z)startX=prior;
        }
        var targets=new Dictionary<int,PointF>();
        for(int i=0;i<count;i++){
            int x=stack?i/rows:i%columns;
            int y=stack?rows-1-i%rows:i/columns;
            targets[i]=new PointF(startX+x*pitchX,startY+y*pitchY);
        }
        ApplyLayout(view,available,targets,z,animate);
    }
    void ApplyLayout(ViewState view,Size available,Dictionary<int,PointF> targets,float z,bool animate){
        displayZoom=view.DisplayZoom=z;
        view.Viewport=available;
        view.Locations=targets;
        beginLayout=cells.ToDictionary(x=>x.Key,x=>x.Value.Location);endLayout=targets;
        if(animate){StartFrames();}else{FinishMotion();ResizeDrawing();}
    }
    // Pack only when projecting a dense drawing would overlap node labels.
    public void FitViewport(Size available,bool animate){
        FinishMotion();if(cells.Count==0||available.Width<80||available.Height<44)return;
        var view=views.GetOrCreateValue(Data);
        if(IsSequence){FitSequence(available,animate,view);return;}
        var ids=cells.Keys.ToArray();float w=available.Width-18,h=available.Height-6;
        bool list=Data.lesson.id=="list";
        float mw=cells.Values.Max(r=>r.Width),mh=cells.Values.Max(r=>r.Height);
        float minX=cells.Values.Min(r=>r.Left),maxX=cells.Values.Max(r=>r.Left),minY=cells.Values.Min(r=>r.Top),maxY=cells.Values.Max(r=>r.Top);
        float yPad=list?48:54;
        float z=Math.Min(PreferredZoom,Math.Min(w/(mw+50),h/(mh+yPad)));
        if(Graph||Data.lesson.id=="bst"||Data.lesson.id=="heap")
            z=Math.Min(z,Math.Min(w/(maxX-minX+mw+40),h/(maxY-minY+mh+yPad)));
        var targets=new Dictionary<int,PointF>();
        float sx=Math.Min(1,(w/z-mw-38)/Math.Max(1,maxX-minX));
        float sy=Math.Min(1,(h/z-mh-yPad)/Math.Max(1,maxY-minY));
        float x0=(available.Width/z-mw-(maxX-minX)*sx)/2;
        float y0=(available.Height/z-mh-(maxY-minY)*sy)/2-(list?0:4);
        foreach(int id in ids){var r=cells[id];targets[id]=new PointF(x0+(r.X-minX)*sx,y0+(r.Y-minY)*sy);}
        float gap=list?30:8;
        bool overlap=ids.Any(i=>ids.Any(j=>i<j&&Math.Abs(targets[i].X-targets[j].X)<mw+gap&&Math.Abs(targets[i].Y-targets[j].Y)<mh+22));
        if(overlap){
            float pitch=mw+Math.Max(26,gap);
            int cols=Enumerable.Range(1,ids.Length).OrderByDescending(c=>Math.Min(w/(c*pitch),h/(Math.Ceiling((double)ids.Length/c)*(mh+40)))).First();
            int rows=(ids.Length+cols-1)/cols;z=Math.Min(z,Math.Min(w/(cols*pitch),h/(rows*(mh+40))));
            var ordered=ids.OrderBy(id=>cells[id].Top/(mh+35)).ThenBy(id=>cells[id].Left).ToArray();
            for(int k=0;k<ids.Length;k++)targets[ordered[k]]=new PointF((k%cols+.5f)*available.Width/z/cols-mw/2,(k/cols+.5f)*available.Height/z/rows-mh/2-4);
        }
        ApplyLayout(view,available,targets,z,animate);
    }
}
