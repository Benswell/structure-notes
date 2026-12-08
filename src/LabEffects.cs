using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

public partial class LabCanvas{
    readonly Timer effectsClock=new Timer{Interval=16};
    readonly Stopwatch effectsTime=new Stopwatch();
    Dictionary<int,RectangleF> oldBoxes;
    Dictionary<int,string> oldValues;
    Dictionary<int,int> origins;
    HashSet<int> removedCells;
    Dictionary<string,PointF[]> removedWires;
    HashSet<string> newWires;
    float fx=1;
    public bool ChangeAnimating{get{return effectsClock.Enabled;}}
    string CellValue(int i){
        var m=Data.m;switch(Data.lesson.id){
        case "list":return m.Nodes[i].value.ToString();case "graph":return Model.Name(i);
        case "hash":if(m.used[i]==0)return "·";break;
        case "queue":if((i-m.front+8)%8>=m.count)return "·";break;}
        return m.values[i].ToString();
    }
    Dictionary<string,PointF[]> Wires(){
        var r=new Dictionary<string,PointF[]>();if(Data==null)return r;
        foreach(int i in cells.Keys){
            if(Data.lesson.id=="list"){var n=Data.m.Nodes[i].next;if(n!=null){int j=Data.m.Nodes.IndexOf(n);if(cells.ContainsKey(j))r[Key(i,j)]=Curve(i,j);}}
            if(Data.lesson.id=="graph")foreach(int j in cells.Keys.Where(j=>j>i&&Data.m.edges[i*16+j]!=0))r[Key(i,j)]=Curve(i,j);
            if(Data.lesson.id=="heap"||Data.lesson.id=="bst"){
                var m=Data.m;
                foreach(int j in Data.lesson.id=="heap"?new[]{2*i+1,2*i+2}:new[]{m.left[i],m.right[i]})
                    if(TreeEdge(i,j))r[Key(i,j)]=new[]{Center(cells[i]),Center(cells[j])};
            }
        }return r;
    }
    void InitEffects(){effectsClock.Tick+=(o,e)=>{fx=Math.Min(1,(float)effectsTime.Elapsed.TotalMilliseconds/650);if(fx>=1)StopEffects();Invalidate();};}
    void StopEffects(){effectsClock.Stop();effectsTime.Reset();fx=1;oldBoxes=null;oldValues=null;removedWires=null;newWires=null;origins=null;removedCells=null;Invalidate();}
    public void BeforeEdit(){
        StopEffects();if(Data==null)return;oldBoxes=new Dictionary<int,RectangleF>(cells);oldValues=cells.Keys.ToDictionary(i=>i,CellValue);removedWires=Wires();
    }
    public void AfterEdit(){
        if(oldBoxes==null)return;var now=Wires();newWires=new HashSet<string>(now.Keys.Except(removedWires.Keys));foreach(var k in now.Keys)removedWires.Remove(k);
        origins=new Dictionary<int,int>();var unused=new HashSet<int>(oldValues.Keys);
        foreach(int i in cells.Keys)if(oldValues.ContainsKey(i)&&oldValues[i]==CellValue(i)){origins[i]=i;unused.Remove(i);}
        if(Data.lesson.id!="list"&&Data.lesson.id!="graph"){
            foreach(int i in cells.Keys.Where(i=>!origins.ContainsKey(i))){
                var matches=unused.Where(j=>oldValues[j]==CellValue(i)).OrderBy(j=>Math.Abs(j-i)).ToList();if(matches.Count>0){origins[i]=matches[0];unused.Remove(matches[0]);}
            }
        }
        removedCells=new HashSet<int>(unused.Where(i=>oldValues[i]!="·"));
        fx=0;effectsTime.Restart();effectsClock.Start();Invalidate();
    }
    RectangleF PaintBox(int i,RectangleF r){
        if(fx>=1||origins==null)return r;float t=1-(1-fx)*(1-fx)*(1-fx);
        int from;if(origins.TryGetValue(i,out from)){var a=oldBoxes[from];
            return new RectangleF(a.X+(r.X-a.X)*t,a.Y+(r.Y-a.Y)*t-(from!=i?(float)Math.Sin(t*Math.PI)*12:0),r.Width,r.Height);}
        return new RectangleF(r.X+(1-t)*r.Width*.12f,r.Y-(1-t)*26,r.Width*(.76f+.24f*t),r.Height*(.76f+.24f*t));
    }
    void PaintRemoved(Graphics g){
        if(fx>=1||oldBoxes==null)return;int alpha=(int)(220*(1-fx));
        using(var p=new Pen(Color.FromArgb(alpha,223,150,143),2)){p.DashStyle=DashStyle.Dash;foreach(var pts in removedWires.Values)g.DrawLines(p,pts);
            foreach(int id in removedCells){
                var r=oldBoxes[id];r.Y-=fx*19;using(var path=Look.Round(r,12))g.DrawPath(p,path);
                TextAt(g,oldValues[id],big,Color.FromArgb(alpha,Look.Ink),r);
            }}
    }
}

