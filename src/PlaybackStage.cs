using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

// Draws the semantic objects of each step. A stable key lets the same value move
// between the input tape, the stack and the operand slots.
public sealed class PlaybackStage:Control {
    public Exercise Task;public ExampleCase Sample;public int Index,Previous;
    public float Phase=1;
    readonly Font numbers=new Font("Consolas",18,FontStyle.Bold,GraphicsUnit.Pixel);
    readonly Font labels=new Font("Microsoft YaHei UI",12,FontStyle.Regular,GraphicsUnit.Pixel);
    readonly Font headline=new Font("Microsoft YaHei UI",16,FontStyle.Bold,GraphicsUnit.Pixel);
    static readonly Color blue=Color.FromArgb(108,171,255),mint=Color.FromArgb(120,214,183),amber=Color.FromArgb(241,189,116);
    class Chip {
        public string Key,Value,Label;public RectangleF Box;public Color Color;
        public Chip(string key,string value,RectangleF box,Color color,string label=""){Key=key;Value=value;Box=box;Color=color;Label=label;}
    }
    public PlaybackStage(){DoubleBuffered=true;Dock=DockStyle.Fill;BackColor=Look.Card;AccessibleName="算法动画画布";}
    protected override void Dispose(bool disposing){if(disposing){numbers.Dispose();labels.Dispose();headline.Dispose();}base.Dispose(disposing);}
    static void Shape(Graphics g,RectangleF r,Color fill,Color border,float rad=12){
        if(r.Width<2||r.Height<2)return;
        using(var path=Look.Round(r,Math.Min(rad,Math.Min(r.Width,r.Height))))using(var b=new SolidBrush(fill))using(var p=new Pen(border)){g.FillPath(b,path);g.DrawPath(p,path);}
    }
    static void DrawText(Graphics g,string s,Font f,Color c,RectangleF r,bool center=false){
        using(var brush=new SolidBrush(c))using(var fmt=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(s??"",f,brush,r,fmt);
    }
    static PointF Center(RectangleF r){return new PointF(r.X+r.Width/2,r.Y+r.Height/2);}
    static RectangleF Slide(RectangleF a,RectangleF b,float t){return new RectangleF(a.X+(b.X-a.X)*t,a.Y+(b.Y-a.Y)*t,a.Width+(b.Width-a.Width)*t,a.Height+(b.Height-a.Height)*t);}
    static RectangleF FromPoint(PointF p,float w,float h){return new RectangleF(p.X-w/2,p.Y-h/2,w,h);}
    static Color A(Color c,float alpha){return Color.FromArgb(Math.Max(0,Math.Min(255,(int)(alpha*255))),c);}
    TraceFrame Current {get{return Sample.Frames[Index];}}
    bool Compact {get{return Height<207;}}
    float Pad {get{return Math.Min(24,Math.Max(11,Width*.033f));}}
    float TimelineY {get{return Compact?26:39;}}
    float TokenW {get{return Math.Min(49,(Width-Pad*2)/Math.Max(1,Current.Tokens==null?0:Current.Tokens.Length));}}
    RectangleF TokenSlot(int i){return new RectangleF(Pad+TokenW*Math.Max(0,i),TimelineY,Math.Max(12,TokenW-4),Compact?23:30);}
    float AreaTop {get{return TimelineY+(Compact?30:48);}}
    int Levels {get{return Math.Max(3,Sample.Frames.Max(f=>f.Values.Length));}}
    float StackW {get{return Math.Min(151,Width*.29f);}}
    float StackX {get{return Pad+4;}}
    float LevelH {get{return Math.Min(48,Math.Max(12,(Height-AreaTop-(Compact?34:61))/(float)Levels));}}
    float BodyStart {get{return AreaTop+(Compact?22:39)+Math.Max(0,(Height-AreaTop-(Compact?34:61)-LevelH*Levels)*.35f);}}
    float BaseY {get{return BodyStart+LevelH*Levels;}}
    RectangleF Operand(int n){
        float x=Width*.50f,w=Width-x-Pad;
        float h=Math.Min(44,Math.Max(19,(Height-AreaTop-49)/3f));
        if(Compact){
            float gap=10,slot=(w-2*gap)/3;
            return new RectangleF(x+n*(slot+gap),Math.Min(Height-h-6,BodyStart+13),slot,h);
        }
        float y=Math.Min(Height-2*h-41,BodyStart+13);
        float gap2=Math.Max(17,Math.Min(35,w*.17f)), cardW=(w-gap2)/2;
        if(n==2)return new RectangleF(x,y+h+32,w,h);
        return new RectangleF(x+n*(w-cardW),y,cardW,h);
    }
    List<Chip> StackObjects(TraceFrame f){
        var chips=new List<Chip>();
        for(int i=0;i<f.Values.Length;i++){
            string key=f.Keys==null?i.ToString():f.Keys[i];
            var r=new RectangleF(StackX,BaseY-(i+1)*LevelH,StackW,Math.Max(9,LevelH-4));
            chips.Add(new Chip(key,f.Values[i],r,i==f.Values.Length-1?blue:Look.Muted));
        }
        if(!String.IsNullOrEmpty(f.Right))chips.Add(new Chip(f.RightKey??"rhs",f.Right,Operand(1),amber));
        if(!String.IsNullOrEmpty(f.Left))chips.Add(new Chip(f.LeftKey??"lhs",f.Left,Operand(0),blue));
        if(!String.IsNullOrEmpty(f.Result)&&f.Action!="pushResult")chips.Add(new Chip("r"+f.TokenIndex,f.Result,Operand(2),mint));
        if(f.Action=="read" && f.TokenIndex>=0)chips.Add(new Chip(f.TokenIndex.ToString(),f.Token,TokenSlot(f.TokenIndex),blue));
        return chips;
    }
    void DrawStack(Graphics g){
        var f=Current;
        DrawText(g,"输入表达式",Compact?labels:headline,Look.Ink,new RectangleF(Pad,Compact?0:7,116,25));
        if(Width>345)DrawText(g,"从左向右读取  →",labels,Look.Muted,new RectangleF(Pad+113,Compact?0:7,Width-150,24));
        for(int i=0;f.Tokens!=null&&i<f.Tokens.Length;i++){
            var r=TokenSlot(i);bool active=i==f.TokenIndex;
            Shape(g,r,active?Look.Pale:Look.ControlFill,active?blue:Look.Rule,9);
            if(!active||f.Action!="read")DrawText(g,Pretty(f.Tokens[i]),numbers,active?blue:i<f.TokenIndex?Look.Muted:Look.Ink,r,true);
        }
        DrawText(g,"操作数栈",Compact?labels:headline,Look.Ink,new RectangleF(Pad,AreaTop,Width*.43f,22));
        DrawText(g,"运算区",Compact?labels:headline,Look.Ink,new RectangleF(Width*.50f,AreaTop,Width*.45f,22));
        float left=StackX-4,right=StackX+StackW+4;
        using(var pen=new Pen(Color.FromArgb(73,82,98),1.65f))g.DrawLines(pen,new[]{new PointF(left,BodyStart-2),new PointF(left,BaseY+1),new PointF(right,BaseY+1),new PointF(right,BodyStart-2)});
        if(!Compact)DrawText(g,"栈底",labels,Look.Muted,new RectangleF(left,BaseY+3,82,20));
        var prior=Sample.Frames[Previous];
        float oldY=BaseY-LevelH*(prior.Values.Length-.5f),newY=BaseY-LevelH*(f.Values.Length-.5f);
        float eased=Ease(Phase);
        if(f.Values.Length>0&&Width>330){
            float tipY=prior.Values.Length==0?newY:oldY+(newY-oldY)*eased;
            DrawText(g,"‹ 栈顶",labels,blue,new RectangleF(right+3,tipY-13,Width*.5f-right-5,23));
        }
        if(f.Values.Length==0 && Phase>=1)DrawText(g,"空栈",labels,Look.Muted,new RectangleF(left,BaseY-LevelH,StackW+8,LevelH),true);
        string resultLabel=!Compact&&f.Action=="calculate"?f.Left+" "+Pretty(f.Token)+" "+f.Right+" = "+f.Result:"运算结果";
        string[] names=Compact?new[]{"左 a","右 b","结果"}:new[]{"左操作数  a","右操作数  b",resultLabel};
        foreach(int n in new[]{0,1,2}){
            var r=Operand(n);
            DrawText(g,names[n],labels,Look.Muted,new RectangleF(r.X,r.Y-(Compact?17:21),r.Width,Compact?15:20),true);
            Shape(g,r,Look.ControlFill,Look.Rule,9);
            DrawText(g,"—",labels,Look.Muted,r,true);
        }
        if(f.TokenIndex>=0&&!String.IsNullOrEmpty(f.Token)&&"+-*/".Contains(f.Token))
            DrawText(g,Pretty(f.Token),Compact?labels:numbers,amber,new RectangleF(Operand(0).Right,Operand(0).Y,Operand(1).Left-Operand(0).Right,Operand(0).Height),true);
        if(Compact)DrawText(g,"=",labels,Look.Muted,new RectangleF(Operand(1).Right,Operand(1).Y,Operand(2).Left-Operand(1).Right,Operand(1).Height),true);
    }
    static string Pretty(string value){return value=="*"?"×":value=="/"?"÷":value=="-"?"−":value;}
    static float Ease(float t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
    bool Tree {get{return new[]{"P1305","P1030","P3378","P1090"}.Contains(Task.Id);}}
    bool Graph {get{return new[]{"P3367","P3366","P3371","P1144"}.Contains(Task.Id);}}
    bool IsFormula {get{return Task.Id=="P1449";}}
    string ViewTitle(){
        switch(Task.Id){
            case "P1160":return "学生队列 · 从左向右";case "P1540":return "缓存队列 · 左端先淘汰";
            case "P1427":return "工作栈 · 右端为栈顶";case "P3370":return "已出现的不同字符串";
            case "P3375":return Current.Action=="prefix"||Current.Action=="init"?"模式串的前缀表":"主串扫描";
            case "P1102":return "A / B / 新增数对 / 累计";
            case "P1115":return "当前结尾最优 / 全局最优";
            case "P1144":return "顶点与最短路径条数";case "P3371":return "顶点与暂定距离";
            case "P2249":return Current.Action=="report"||Current.Action=="output"?"查询结果 · 首次出现的位置":"有序表与中点";
            case "P3366":return "已选生成树边";case "P3367":return "集合与父引用";
            case "P1981":return "求值工作区";case "P1177":return "归并排序 · 合并有序区间";
            case "P1305":return "二叉树 · 根、左、右先序遍历";case "P1030":return "二叉树 · 用中序和后序还原";
            case "P3378":return "小根堆 · 堆顶取最小值";case "P1090":return "小根堆 · 合并最轻的两堆";default:return "当前序列";
        }
    }
    List<int[]> AllEdges(TraceFrame f){
        if((Task.Id!="P1144"&&Task.Id!="P3371")||f.Values.Length==0)return f.Edges.ToList();
        return Sample.Input.Split('\n').Skip(1).Where(l=>l.Trim()!="").Select(l=>l.Trim().Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries)).Select(v=>v.Length>=3?new[]{int.Parse(v[0])-1,int.Parse(v[1])-1,int.Parse(v[2])}:new[]{int.Parse(v[0])-1,int.Parse(v[1])-1}).ToList();
    }
    List<Chip> General(TraceFrame f){
        int n=f.Values.Length;var chips=new List<Chip>();if(n==0)return chips;
        var pos=new PointF[n];float top=64, h=Math.Max(90,Height-top-24),w=Width-36;
        var edge=AllEdges(f);
        if(Tree){
            var depth=new int[n];var parent=new bool[n];
            foreach(var e in edge)parent[e[1]]=true;
            var q=new Queue<int>(Enumerable.Range(0,n).Where(i=>!parent[i]));while(q.Count>0){int i=q.Dequeue();foreach(var e in edge.Where(pair=>pair[0]==i)){depth[e[1]]=depth[i]+1;q.Enqueue(e[1]);}}
            for(int d=0;d<=depth.Max();d++){var layer=Enumerable.Range(0,n).Where(i=>depth[i]==d).ToArray();for(int k=0;k<layer.Length;k++)pos[layer[k]]=new PointF(18+w*(k+1)/(layer.Length+1),top+h*(d+.5f)/(depth.Max()+1));}
        }else if(Graph){
            for(int i=0;i<n;i++){double angle=-Math.PI/2+2*Math.PI*i/n;pos[i]=new PointF(Width/2f+(float)Math.Cos(angle)*w*.33f,top+h/2+(float)Math.Sin(angle)*h*.33f);}
        }else{
            int cols=Math.Max(1,(int)(w/73));int rows=(n+cols-1)/cols;
            for(int i=0;i<n;i++){int col=i%cols,row=i/cols,count=Math.Min(cols,n-row*cols);pos[i]=new PointF(Width/2f+(col-(count-1)/2f)*Math.Min(88,w/cols),top+h/2+(row-(rows-1)/2f)*Math.Min(66,h/rows));}
        }
        var occur=new Dictionary<string,int>();
        for(int i=0;i<n;i++){
            string s=f.Values[i],key=s;int dup;occur.TryGetValue(s,out dup);occur[s]=dup+1;key+="/"+dup;
            if(Graph||Task.Id=="P3375"||Task.Id=="P1102"||Task.Id=="P1115"||Task.Id=="P1981")key="slot"+i;
            if(f.Keys!=null&&f.Keys.Length==n&&!String.IsNullOrEmpty(f.Keys[i]))key=f.Keys[i];
            string label=Graph&&(Task.Id=="P1144"||Task.Id=="P3371")?"顶点 "+(i+1):!Graph&&!Tree?"["+i+"]":"";
            chips.Add(new Chip(key,s,FromPoint(pos[i],Math.Min(64,w/Math.Max(2,Tree?5:8)),35),i==f.Focus?mint:blue,label));
        }
        return chips;
    }
    static RectangleF Travel(RectangleF start,RectangleF end,float t,bool curve){
        var r=Slide(start,end,t);
        if(curve){
            float dx=Center(end).X-Center(start).X;
            r.Y-=(float)Math.Sin(Math.PI*t)*Math.Min(18,Math.Abs(dx)*.07f);
        }
        return r;
    }
    void DrawEdges(Graphics g,TraceFrame f,List<Chip> chips,Dictionary<string,RectangleF> layout){
        var edges=AllEdges(f);
        var seen=new HashSet<string>();
        foreach(var edge in edges){
            int i=edge[0],j=edge[1];
            if(i==j||i<0||j<0||i>=chips.Count||j>=chips.Count)continue;
            string legend="";
            if(Task.Id=="P1144"){
                if(!seen.Add(Math.Min(i,j)+"/"+Math.Max(i,j)))continue;
                int count=edges.Count(v=>(v[0]==i&&v[1]==j)||(v[0]==j&&v[1]==i));
                if(count>1)legend="×"+count;
            }else if(Task.Id=="P3371"&&edge.Length>2)legend=edge[2].ToString();
            var a=layout[chips[i].Key];var b=layout[chips[j].Key];PointF ca=Center(a),cb=Center(b);float dx=cb.X-ca.X,dy=cb.Y-ca.Y;
            float k=1/Math.Max(.01f,Math.Max(Math.Abs(dx)/(b.Width/2+2),Math.Abs(dy)/(b.Height/2+2)));
            using(var pen=new Pen(Color.FromArgb(127,153,201),2)){if(Task.Id!="P3366"&&Task.Id!="P1144")pen.EndCap=LineCap.ArrowAnchor;g.DrawLine(pen,ca,new PointF(cb.X-k*dx,cb.Y-k*dy));}
            if(legend!=""){
                var box=FromPoint(new PointF(ca.X+.58f*dx,ca.Y+.58f*dy),legend.Length*9+10,18);
                Shape(g,box,Look.Card,Look.Rule,8);
                DrawText(g,legend,labels,amber,box,true);
            }
        }
    }
    void ChipAt(Graphics g,Chip chip,RectangleF r,float alpha,bool active){
        var shade=active?Color.FromArgb(36,56,72):Look.ControlFill;
        Shape(g,r,A(shade,alpha),A(active?chip.Color:Color.FromArgb(77,86,102),alpha));
        DrawText(g,chip.Value,numbers,A(active?chip.Color:Look.Ink,alpha),r,true);
        if(chip.Label!="")DrawText(g,chip.Label,labels,A(Look.Muted,alpha),new RectangleF(r.X-8,r.Bottom+1,r.Width+16,19),true);
    }
    void DrawFocusTravel(Graphics g,List<Chip> before,List<Chip> after,float t){
        int from=Sample.Frames[Previous].Focus,to=Current.Focus;
        if(Phase<=0||Phase>=1||Index==Previous||to<0||to>=after.Count)return;
        var target=after[to].Box;
        var origin=from>=0&&from<before.Count?before[from].Box:target;
        var halo=Travel(origin,target,t,false);
        float pulse=(float)Math.Sin(Math.PI*t);
        halo.Inflate(2+pulse*3,2+pulse*3);
        using(var pen=new Pen(A(mint,pulse*.85f),2))using(var path=Look.Round(halo,12))g.DrawPath(pen,path);
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);if(Sample==null||Width<100||Height<140)return;
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        var f=Current;var prior=Sample.Frames[Previous];bool stack=IsFormula;
        if(stack)DrawStack(g);else DrawText(g,ViewTitle(),headline,Look.Ink,new RectangleF(15,12,Width-30,30));
        var before=stack?StackObjects(prior):General(prior);var after=stack?StackObjects(f):General(f);
        float t=Ease(Phase);
        var layout=new Dictionary<string,RectangleF>();
        foreach(var c in after){
            var old=before.Find(x=>x.Key==c.Key);var start=old!=null?old.Box:new RectangleF(c.Box.X,c.Box.Y-34,c.Box.Width,c.Box.Height);
            if(stack&&old==null&&f.Action=="calculate"&&c.Key=="r"+f.TokenIndex){
                var left=Center(Operand(0));var right=Center(Operand(1));
                start=FromPoint(new PointF((left.X+right.X)/2,left.Y),c.Box.Width*.45f,c.Box.Height*.65f);
            }
            layout[c.Key]=Travel(start,c.Box,t,stack);
            if(stack&&Phase>0&&Phase<1&&old!=null&&start.Location!=c.Box.Location){
                var shadow=Travel(start,c.Box,Math.Max(0,t-.07f),true);
                Shape(g,shadow,A(blue,.10f),A(blue,.20f));
            }
        }
        if(!stack)DrawEdges(g,f,after,layout);
        if(Phase<1)foreach(var c in before.Where(old=>!after.Any(cur=>cur.Key==old.Key)))ChipAt(g,c,new RectangleF(c.Box.X,c.Box.Y-t*21,c.Box.Width,c.Box.Height),1-t,false);
        foreach(var c in after){var old=before.Find(x=>x.Key==c.Key);bool changed=old==null||old.Value!=c.Value||old.Box.Location!=c.Box.Location;ChipAt(g,c,layout[c.Key],old==null?t:1,stack?c.Color!=Look.Muted:changed||c.Color==mint);}
        if(!stack)DrawFocusTravel(g,before,after,t);
        if(!stack&&f.Values.Length==0){
            string empty=Task.Id=="P1427"?(f.Action=="init"?"空栈":"栈已清空"):f.Action=="init"?"等待第一步":"当前结构为空";
            DrawText(g,empty,headline,Look.Muted,new RectangleF(0,50,Width,Height-80),true);
        }
    }
}

