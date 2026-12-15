using System;
using System.Collections.Generic;
using System.Linq;

// Independent of the window, persisted settings and the rendering clock.
internal static class OperationsCheck {
    static readonly Dictionary<string,Lesson> Lessons=Lesson.Load().ToDictionary(x=>x.id);
    static Session Start(string id){return new Session(Lessons[id]);}
    static void Check(bool condition,string message){
        if(!condition)throw new InvalidOperationException(message);
    }
    static void Move(Session s,int d){
        s.pos=s.NextHistoryPosition(d);
        s.Replay();
    }
    static void History(){
        var s=Start("list");
        Check(s.NextHistoryPosition(-1)==0 && s.NextHistoryPosition(1)==0,"empty history bounds");
        s.ActPair(new Command("makeNode",19),new Command("insertAfter",0,3));
        Check(s.pos==2 && s.m.head.next.value==19 && s.m.head.next.next.value==27,"linked insertion");
        for(int l=0;l<4;l++){
            var call=s.LastCall(l);
            Check(call.Contains("D = makeNode(19)") && call.Contains("insertAfter(A, D)"),"paired call "+l);
            Check(s.Calls(l).EndsWith(call),"paired calls disagree with the history "+l);
        }
        s.Act("setHead",1);
        Move(s,-1);
        Check(s.pos==2 && s.m.head.value==12,"individual step after pair");
        Move(s,-1);
        Check(s.pos==0 && s.m.Nodes.Count==3 && s.m.head.next.value==27,"undo left orphan node");
        Move(s,1);
        Check(s.pos==2 && s.m.Nodes.Count==4 && s.m.head.next.value==19,"redo split insertion");
        Move(s,1);
        Check(s.pos==3 && s.m.head.value==27 && s.NextHistoryPosition(1)==3,"redo bound");
        Move(s,-1);Move(s,-1);
        bool rejected=false;
        try{s.ActPair(new Command("makeNode",40),new Command("unsupported"));}
        catch(ArgumentException){rejected=true;}
        Check(rejected && s.pos==0 && s.m.Nodes.Count==3 && s.actions.Count==3,"failed pair changed redo");
        s.Act("makeNode",18);
        Check(s.pos==1 && s.actions.Count==1 && s.NextHistoryPosition(1)==1,"new branch retained redo");
        s.Act("insertAfter",1,3);
        Move(s,-1);
        Check(s.pos==1 && s.m.Nodes.Count==4 && s.m.head.next.next.value==34,"independent gestures merged");
    }
    static void Linear(){
        var a=Start("array");
        a.Act("insertAt",1,20);
        Check(a.m.values.Take(5).SequenceEqual(new[]{12,20,27,34,48}),"insert order");
        Check(a.Expanded(0).Contains("3 个元素") && a.Expanded(3).StartsWith("#") && a.Summary().Contains("右移 3 项"),"insert explanation");
        a.Act("eraseAt",1);
        Check(a.m.count==4 && a.m.values[1]==27 && a.Expanded(0).Contains("左移"),"delete shift");
        var s=Start("stack");
        s.Act("pop");
        Check(s.Summary().Contains("出栈 34") && s.Summary().Contains("top = 1"),"stack pop");
        s.Act("peek");
        Check(s.m.count==2 && s.Summary().Contains("栈顶值 27"),"peek modified stack");
        var q=Start("queue");
        q.Act("dequeue");
        Check(q.Summary().Contains("出队 12") && q.Summary().Contains("rear = 3"),"queue result");
        for(int i=0;i<6;i++)q.Act("enqueue",40+i);
        Check(q.m.count==8 && q.Summary().Contains("队满") && q.Summary().Contains("rear = 1"),"full queue wrap");
        q.Act("eraseQueueAt",7);
        Check(q.m.count==7 && q.m.values[7]==45 && q.Expanded(0).Contains("values[7] = 45"),"wrapped queue shift");
        Move(q,-1);
        Check(q.m.count==8 && q.m.values[7]==44,"undo wrapped queue shift");
    }
    static void Hash(){
        var s=Start("hash");
        foreach(int key in new[]{9,16,23,30,37})s.Act("putKey",key);
        s.Act("putKey",9);
        Check(s.m.Duplicate && s.m.Probes==2 && s.m.count==7 && s.m.Result==3,"duplicate in full table");
        s.Act("putKey",-5);
        Check(!s.m.Duplicate && s.m.Probes==7 && s.m.Result==-1 && s.Summary().Contains("插入失败"),"full table miss");
        s.Act("eraseSlot",2);
        Check(s.m.count==6 && !s.Expanded(0).Contains("return "),"nested return in erase trace");
        foreach(int key in new[]{5,9,16,23,30,37}){
            s.Act("findKey",key);
            Check(s.m.Result>=0 && s.m.values[s.m.Result.Value]==key,"unreachable key after deletion "+key);
        }
        s.Act("findKey",9);
        Check(s.m.Result==2 && s.m.Probes==1,"displaced key not moved back");
        s.Act("putKey",-5);
        Check(s.m.Result>=0 && s.m.count==7,"negative key insertion");
    }
    static void Structures(){
        var t=Start("bst");
        t.Act("searchTree",6);Check(t.Summary().Contains("找到 6"),"tree lookup hit");
        t.Act("eraseBst",2);t.Act("rebuildBst");
        Check(t.m.count==4 && t.m.editing==0 && !t.Expanded(0).Contains("return "),"rebuild tree");
        t.Act("searchTree",3);Check(t.m.Result==0 && t.Summary().Contains("未找到"),"removed tree node");
        var h=Start("heap");
        h.Act("eraseHeap",0);h.Act("rebuildHeap");
        Check(h.m.count==4 && h.m.values[0]==8,"heap reconstruction");
        h.Act("heapPop");
        Check(h.m.Result==8 && h.m.values[0]==11 && h.Summary().Contains("取出 8"),"heap pop");
        var g=Start("graph");
        g.Act("breadthFirst",0);
        Check(g.m.visitedCount==4 && g.Summary().Contains("A → B → C → D"),"BFS order");
        g.Act("removeVertex",1);g.Act("addVertex");
        Check(g.m.visitedCount==0 && g.m.active[1]==1 && g.m.edges.Sum()==2,"stale reactivated vertex");
    }
    static void FocusIs(CourseStep step,int count,params int[] wanted){
        Check(Enumerable.Range(0,count).Where(step.Focused).SequenceEqual(wanted),"incorrect highlight in "+step.Note);
    }
    static void Search(){
        var s=Start("search");
        s.Act("binaryStep");s.Act("insertSorted",21);
        Check(s.m.low==0 && s.m.high==7 && s.m.found==-1 && s.m.values[4]==21 && s.m.values[5]==27,"insert did not restart search");
        Check(s.Expanded(0).Contains("values[5] = 27") && s.Expanded(0).Contains("values[4] = 21"),"sorted insertion trace");
        for(int turn=0;turn<4 && s.m.low<=s.m.high && s.m.found<0;turn++)s.Act("binaryStep");
        Check(s.m.found==5 && s.Summary().Contains("位序 6"),"search position vs index");
        var example=CourseExample.Build(s,8,0);
        FocusIs(example.Steps.First(step=>step.Row==5),8,0,1,2);
        FocusIs(example.Steps.Last(),8,1);
        FocusIs(CourseExample.Build(s,999,0).Steps.Last(),8);
        var range=ExampleCatalog.All.Single(x=>x.Id=="search-range");
        var sample=range.Sample(Lessons["search"]);
        var steps=range.Build(sample,6).Steps;
        FocusIs(steps.First(step=>step.Row==4),8,0,1,2,3);
        FocusIs(steps.Last(),8,2,3,4);
        FocusIs(range.Build(sample,15).Steps.Last(),8);
        FocusIs(CourseExample.BuildAdvanced(sample,6,"search-lower").Steps.Last(),8,2);
    }
    static void Sort(){
        foreach(var entry in ExampleCatalog.All.Where(x=>x.LessonId=="sort")){
            var s=entry.Sample(Lessons["sort"]);
            s.Act("bubbleStep");
            var expected=s.m.values.Take(s.m.count).OrderBy(x=>x).ToArray();
            var example=entry.Build(s,0);
            if(entry.Id=="basic"){
                FocusIs(example.Steps.First(x=>x.Row==1),s.m.count,0,1);
                FocusIs(example.Steps.Last(),s.m.count,s.m.count-1);
            }
            if(entry.Id=="sort-quick")FocusIs(example.Steps.First(x=>x.Row==4),s.m.count,0,s.m.count-1);
            foreach(var step in example.Steps)foreach(var edit in step.Edits)s.Act(edit.name,edit.args);
            if(entry.Id=="basic")Check(s.m.values[s.m.count-1]==expected.Last(),"bubble pass");
            else Check(s.m.values.Take(s.m.count).SequenceEqual(expected),entry.Id+" replay order");
        }
    }
    public static int Main(){
        History();Linear();Hash();Structures();Search();Sort();
        Console.WriteLine("Operations, traces, history and algorithm highlights passed.");
        return 0;
    }
}
