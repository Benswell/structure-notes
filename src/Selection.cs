using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

public partial class LabCanvas {
    public int SelectedFrom=-1, SelectedTo=-1;
    public bool HasNode;
    public Action DeleteSelection;
    public void Deselect(){
        SelectedFrom=SelectedTo=-1;HasNode=false;Invalidate();
    }
    bool SelectedEdge(int a,int b){
        return a==SelectedFrom&&b==SelectedTo || Graph&&a==SelectedTo&&b==SelectedFrom;
    }
    static float SegmentDistance(PointF p,PointF a,PointF b){
        float dx=b.X-a.X,dy=b.Y-a.Y,den=dx*dx+dy*dy;
        return Distance(p,Mix(a,b,den==0?0:Clamp(((p.X-a.X)*dx+(p.Y-a.Y)*dy)/den,0,1)));
    }
    void TryEdge(PointF p,int a,int b,ref float best){
        if(!cells.ContainsKey(a)||!cells.ContainsKey(b))return;
        var points=Curve(a,b);
        for(int k=1;k<points.Length;k++){
            float d=SegmentDistance(p,points[k-1],points[k]);
            if(d<=best){best=d;SelectedFrom=a;SelectedTo=b;}
        }
    }
    void SelectEdgeAt(PointF p){
        float best=7f/Zoom;
        if(Data.lesson.id=="list"){
            foreach(int a in cells.Keys){var next=Data.m.Nodes[a].next;if(next!=null)TryEdge(p,a,Data.m.Nodes.IndexOf(next),ref best);}
        }else if(Graph){
            foreach(int a in cells.Keys)foreach(int b in cells.Keys)
                if(a<b&&Data.m.edges[16*a+b]!=0)TryEdge(p,a,b,ref best);
        }else if(Data.lesson.id=="bst"||Data.lesson.id=="heap"){
            foreach(int a in cells.Keys){
                foreach(int b in Data.lesson.id=="heap"?new[]{2*a+1,2*a+2}:new[]{Data.m.left[a],Data.m.right[a]}){
                    if(!TreeEdge(a,b))continue;
                    float distance=SegmentDistance(p,Center(cells[a]),Center(cells[b]));
                    if(distance<=best){best=distance;SelectedFrom=a;SelectedTo=b;}
                }
            }
        }
    }
    protected override bool IsInputKey(Keys k){return k==Keys.Back||k==Keys.Escape||base.IsInputKey(k);}
    protected override void OnKeyDown(KeyEventArgs e){
        base.OnKeyDown(e);
        if(e.KeyData==Keys.Escape){
            if(!CancelGesture()){Deselect();if(Pick!=null)Pick();}
            e.Handled=true;e.SuppressKeyPress=true;
        }
        if(e.KeyData==Keys.Back&&source<0&&movingId<0&&!panning&&DeleteSelection!=null){
            DeleteSelection();e.Handled=true;e.SuppressKeyPress=true;
        }
    }
}

public partial class Studio {
    void RemoveSelection(){
        var id=State.lesson.id;int a=board.SelectedFrom,b=board.SelectedTo,i=State.selected;
        if(a>=0){
            board.Deselect();
            if(id=="list")Execute("connect",a,-1);
            if(id=="graph")Execute("setEdge",a,b,0);
            if(id=="bst" || id=="heap")Execute(id=="bst"?"cutBst":"cutHeap",a,b);
            status.Text="已断开所选连线，两个端点均保留。    ·    可撤销";
        }else if(board.HasNode){
            string op=null;var m=State.m;
            switch(id){
            case "list":op="removeNode";break;
            case "graph":op="removeVertex";break;
            case "array":op="eraseAt";break;
            case "stack":op="eraseAt";break;
            case "sort":op="eraseSort";break;
            case "search":op="eraseSearch";break;
            case "queue":
                if((i-m.front+8)%8>=m.count){status.Text="这个队列槽位为空。";return;}
                op="eraseQueueAt";break;
            case "hash":if(m.used[i]==0){status.Text="这个散列表槽位为空。";return;}op="eraseSlot";break;
            case "bst":op="eraseBst";break;
            case "heap":op="eraseHeap";break;
            }
            board.Deselect();State.selected=0;Execute(op,i);status.Text="已删除"+((id=="list"||id=="graph")?"节点 "+Model.Name(i):"所选元素")+"     ·     可撤销";
        }
    }
}
