using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

// Exercise the canvas directly. No preferences, application windows or sample
// files need to be created.
internal static class CanvasEditCheck {
    sealed class CanvasProbe : LabCanvas {
        static MouseEventArgs LeftAt(Point p){return new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0);}
        public void Press(Point p){OnMouseDown(LeftAt(p));}
        public void DragTo(Point p){OnMouseMove(LeftAt(p));}
        public void ReleaseAt(Point p){OnMouseUp(LeftAt(p));}
        public void Escape(){OnKeyDown(new KeyEventArgs(Keys.Escape));}
        public Dictionary<int,int> Origins(){
            return (Dictionary<int,int>)typeof(LabCanvas).GetField("origins",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(this);
        }
    }
    static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    static void Edit(CanvasProbe canvas,string op,params int[] args){
        canvas.BeforeEdit();
        canvas.Data.Act(op,args);
        canvas.ShowSession(canvas.Data,canvas.ClientSize);
        canvas.AfterEdit();
    }
    [STAThread] public static int Main(){
        Application.EnableVisualStyles();
        var lessons=Lesson.Load().ToDictionary(x=>x.id);
        using(var c=new CanvasProbe{Size=new Size(920,210)}){
            int drops=0,preview=-1;
            c.Drop=(a,b)=>drops++;
            c.Preview=(a,b)=>preview=b;
            var a1=new Session(lessons["array"]);
            c.ShowSession(a1,c.ClientSize);
            var p=c.Position(1,false);var q=c.Position(2,false);
            c.Press(p);c.DragTo(q);
            Check(preview==2&&a1.pos==0&&a1.m.values[1]==27,"preview changed the array");
            c.Escape();c.ReleaseAt(q);
            Check(preview==-1&&drops==0,"escape did not cancel the drag");
            c.Press(p);c.DragTo(q);c.ReleaseAt(new Point(-2,4));
            Check(drops==0&&preview==-1,"drop outside the viewport");
            c.Press(p);c.ReleaseAt(p);
            Check(c.HasNode&&a1.selected==1,"click selection");
            c.Press(Point.Empty);c.ReleaseAt(Point.Empty);
            Check(!c.HasNode,"clicking blank space");
            c.Moving=true;
            c.Press(p);c.DragTo(new Point(p.X+30,p.Y+10));c.ReleaseAt(new Point(p.X+30,p.Y+10));
            Check(c.Position(1,false).X==p.X+30&&c.Position(2,false).X==q.X+30,"array slots moved independently");
            c.Moving=false;c.CenterView();c.Deselect();
            var first=c.Position(0,false);
            Edit(c,"insertAt",1,27);
            Check(c.Position(0,false)==first,"insert shifted unchanged prefix");
            var inserted=c.Origins();
            Check(!inserted.ContainsKey(1)&&inserted[2]==1&&inserted[4]==3,"duplicate insertion identity");
            c.BeforeEdit();a1.pos--;a1.Replay();c.ShowSession(a1,c.ClientSize);c.AfterEdit();
            Check(c.Origins()[1]==2&&c.Origins()[3]==4,"undo insertion identity");
            Edit(c,"insertAt",1,27);Edit(c,"swapAt",1,2);
            Check(c.Origins()[1]==2&&c.Origins()[2]==1,"duplicate swap identity");
            Edit(c,"eraseAt",1);
            Check(c.Origins()[1]==2&&c.Origins()[3]==4,"duplicate deletion identity");
            c.ShowSession(new Session(lessons["queue"]),c.ClientSize);
            for(int i=0;i<5;i++){
                Edit(c,"dequeue");Edit(c,"enqueue",8);
            }
            Edit(c,"enqueue",8);Edit(c,"enqueue",8);
            // Slots 5,6,7,0,1 are occupied. Removing 7 shifts 0 to 7 and 1 to 0.
            Edit(c,"eraseQueueAt",7);
            Check(c.Origins()[7]==0&&c.Origins()[0]==1,"queue wrap identity");
            c.Size=new Size(575,100);c.ShowSession(c.Data,c.ClientSize);
            for(int i=1;i<8;i++){
                var prev=c.Position(i-1,false);var next=c.Position(i,false);
                Check(next.Y==prev.Y&&next.X>prev.X,"queue slots wrapped visually");
            }
            var stack=new Session(lessons["stack"]);
            for(int i=stack.m.count;i<32;i++)stack.Act("push",i);
            c.ShowSession(stack,c.ClientSize);
            for(int i=1;i<32;i++){
                var prev=c.Position(i-1,false);var next=c.Position(i,false);
                Check(c.ClientRectangle.Contains(next)&&
                    (next.X>prev.X||next.X==prev.X&&next.Y<prev.Y),"stack ordering or clipping");
            }
            c.Size=new Size(900,204);c.ShowSession(new Session(lessons["list"]),c.ClientSize);
            p=c.Position(0,true);
            c.Press(p);c.DragTo(new Point(p.X-7,p.Y));c.ReleaseAt(p);
            Check(drops==0,"slight pointer motion created a self loop");
            c.Press(p);c.DragTo(new Point(p.X+30,p.Y-40));c.DragTo(p);c.ReleaseAt(p);
            Check(drops==1,"intentional self loop rejected");
            c.Moving=true;
            p=c.Position(0,false);q=c.Position(1,false);
            c.Press(p);c.DragTo(q);c.ReleaseAt(q);
            Check(c.Position(0,false)==p,"one node was hidden behind another");
        }
        Console.WriteLine("PASS ordered layout, duplicate values, wraparound, preview, cancellation, self loops and overlap");
        return 0;
    }
}
