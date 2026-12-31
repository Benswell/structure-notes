using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public class Command {
    public string name {get;set;}
    public int[] args {get;set;}
    // Only operations committed by the same gesture share an undo boundary.
    internal bool FollowsPrevious;
    public Command(){}
    public Command(string n, params int[] a){ name=n; args=a; }
}
public class Operation {
    public string name {get;set;}
    public string label {get;set;}
    public string @params {get;set;}
    public string ret {get;set;}
    public string[] code {get;set;}
}
public class Lesson {
    public string id {get;set;}
    public string title {get;set;}
    public string group {get;set;}
    public string desc {get;set;}
    public string guide {get;set;}
    public string[] headers {get;set;}
    public Operation[] ops {get;set;}
    public Command[] init {get;set;}
    public override string ToString(){ return title; }
    public Operation Find(string name){ return ops.First(o=>o.name==name); }
    public static Lesson[] Load(){
        using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("lessons.json")))
            return new JavaScriptSerializer().Deserialize<Lesson[]>(r.ReadToEnd());
    }
}
public class Session {
    public Lesson lesson;
    public Model m;
    public List<Command> actions=new List<Command>();
    public int pos, selected;
    internal Session PreviousReset, NextReset;
    internal int ResetAt;
    internal Session ResetWithHistory(){
        // A reset is its own undo boundary, separate from generated course commands.
        ResetAt=pos;
        NextReset=new Session(lesson){PreviousReset=this};
        var oldest=NextReset;
        for(int i=0;i<5 && oldest.PreviousReset!=null;i++)oldest=oldest.PreviousReset;
        oldest.PreviousReset=null;
        return NextReset;
    }
    public Session(Lesson spec){lesson=spec; Replay();}
    public void Replay(){
        m=new Model();
        foreach(var c in lesson.init.Concat(actions.Take(pos))) m.Run(c.name,c.args);
    }
    public void Act(string name, params int[] args){
        m.Run(name,args);
        Record(new Command(name,args));
    }
    void Record(Command command){
        NextReset=null;
        if(pos<actions.Count)actions.RemoveRange(pos,actions.Count-pos);
        actions.Add(command);pos++;
    }
    public void ActPair(Command a,Command b){
        // Validate on the live model before dropping a possible redo branch.
        try{m.Run(a.name,a.args);m.Run(b.name,b.args);}
        catch{Replay();throw;}
        Record(new Command(a.name,a.args));
        Record(new Command(b.name,b.args){FollowsPrevious=true});
    }
    public int NextHistoryPosition(int d){
        int next=pos+Math.Sign(d);
        if(next<0||next>actions.Count||d==0)return pos;
        if(next<actions.Count&&actions[next].FollowsPrevious)next+=Math.Sign(d);
        return next;
    }
    public Command Last {get{return pos==0?lesson.init.Last():actions[pos-1];}}
    public string LastCall(int language){
        int made=m.Nodes.Count-(Last.name=="makeNode"?1:0);
        if(pos>=2&&Last.FollowsPrevious){
            if(actions[pos-2].name=="makeNode")made--;
            return Call(actions[pos-2],language,ref made)+"\n"+Call(Last,language,ref made);
        }
        return Call(Last,language,ref made);
    }
    public static string Nil(int l){return new[]{"NULL","nullptr","null","None"}[l];}
    public string Call(Command c,int l,ref int created){
        var op=lesson.Find(c.name);
        var parameters=op.@params.Split(',');
        string args=string.Join(", ",c.args.Select((a,i)=>parameters[i].Trim().StartsWith("node ")?
            (a<0?Nil(l):Model.Name(a)):a.ToString()));
        string call=c.name+"("+args+")";
        if(op.ret=="node"){
            string prefix=l<2?"Node* ":l==2?"Node ":"";
            call=prefix+Model.Name(created++)+" = "+call;
        } else if(op.ret=="int"){
            call=l==0?"printf(\"%d\\n\", "+call+")":l==1?"std::cout << "+call+" << '\\n'":l==2?"System.out.println("+call+")":"print("+call+")";
        }
        return call+(l==3?"":";");
    }
    public string Calls(int l){
        int created=0;
        var lines=new List<string>();
        lines.Add(l==3?"# 初始化示例":"// 初始化示例");
        foreach(var c in lesson.init)lines.Add(Call(c,l,ref created));
        if(pos>0){lines.Add("");lines.Add(l==3?"# 你的操作":"// 你的操作");}
        foreach(var c in actions.Take(pos))lines.Add(Call(c,l,ref created));
        return string.Join("\n",lines);
    }
    public string Expanded(int l){
        return string.Join("\n",m.Trace.Select(line=>{
            var t=line.Replace("NIL",Nil(l));
            if(l<2)t=t.Replace(".next","->next").Replace(".value","->value");
            if(t.StartsWith("//"))return l==3?"#"+t.Substring(2):t;
            return t+(l==3?"":";");
        }));
    }
    public List<Node> Reachable(out bool cycle){
        var seen=new HashSet<Node>();var path=new List<Node>();Node n=m.head;
        while(n!=null && seen.Add(n)){path.Add(n);n=n.next;}cycle=n!=null;return path;
    }
    public string Summary(){
        if(lesson.id=="list"){bool cycle;var path=Reachable(out cycle);return "head → "+string.Join(" → ",path.Select(n=>n.Name))+(path.Count>0?" → ":"")+(cycle?path.Last().next.Name+"（成环）":"空");}
        if(lesson.id=="array" && pos>0){
            int index=Last.args[0];
            if(Last.name=="insertAt")return "第 "+(index+1)+" 位插入 "+Last.args[1]+"　·　右移 "+(m.count-index-1)+" 项　·　表长 "+m.count;
            if(Last.name=="eraseAt")return "删除原第 "+(index+1)+" 项　·　左移 "+(m.count-index)+" 项　·　表长 "+m.count;
            if(Last.name=="swapAt")return "交换下标 ["+index+"] 与 ["+Last.args[1]+"]　·　表长 "+m.count;
        }
        if(lesson.id=="graph")return m.visitedCount>0?"访问顺序　"+string.Join(" → ",m.order.Take(m.visitedCount).Select(Model.Name)):"顶点数 "+(m.vertices-m.Removed.Count)+"　·　边数 "+m.edges.Sum()/2;
        if(lesson.id=="search")return m.found>=0?"找到 "+m.target+"，位序 "+(m.found+1)+"，下标 ["+m.found+"]":m.low>m.high?"区间已空，未找到 "+m.target:"目标 "+m.target+"　候选闭区间 ["+m.low+", "+m.high+"]";
        if(lesson.id=="sort")return m.roundIndex>=m.count-1?"排序完成":"第 "+(m.roundIndex+1)+" 趟　下一对下标 "+m.cursor+" 和 "+(m.cursor+1);
        if(lesson.id=="queue"){
            string result=m.Result.HasValue?(Last.name=="dequeue"?"出队 ":"队首值 ")+m.Result+"　·　":"";
            return result+"front = "+m.front+"　rear = "+((m.front+m.count)%8)+"　·　"+m.count+" / 8"+(m.count==8?"（队满）":m.count==0?"（队空）":"");
        }
        if(lesson.id=="hash"){
            string result="";
            if(pos>0&&m.Result.HasValue){
                int key=Last.args[0],slot=m.Result.Value;
                int probes=m.Probes;
                string detail=Last.name=="findKey"?(slot<0?"未找到":"命中"):
                    slot<0?"表已满，插入失败":m.Duplicate?"键已存在，未重复插入":"已插入";
                result=detail+" "+key+(slot<0?"":"，槽位 ["+slot+"]")+"　·　探测 "+probes+" 次　·　";
            }
            return result+"已用 "+m.count+" / 7";
        }
        if(lesson.id=="stack"){
            string result=m.Result.HasValue?(Last.name=="pop"?"出栈 ":"栈顶值 ")+m.Result+"　·　":"";
            return result+"top = "+(m.count-1)+"　·　"+m.count+" / 32"+(m.count==32?"（栈满）":m.count==0?"（栈空）":"");
        }
        if((lesson.id=="bst"||lesson.id=="heap")&&m.editing!=0)
            return "结构已拆开　·　剩余 "+(m.count-m.missing.Sum())+" 个节点　·　重建后可继续操作";
        if(lesson.id=="bst"){
            if(pos>0&&Last.name=="searchTree"&&m.Result.HasValue)
                return m.Result==0?"未找到 "+Last.args[0]:"找到 "+Last.args[0]+"，节点编号 ["+m.Result+"]";
            if(pos>0&&m.Result.HasValue)
                return m.Result==0?"未能插入":"插入 "+m.values[m.Result.Value]+"，节点编号 ["+m.Result+"]　·　节点数 "+m.count;
            return m.count==0?"空树":"根节点值 "+m.values[m.root]+"　·　节点数 "+m.count;
        }
        if(lesson.id=="heap")return (m.Result.HasValue?"取出 "+m.Result+"　·　":"")+(m.count==0?"空堆":"堆顶 "+m.values[0]+"　·　元素数 "+m.count);
        return "元素数 "+m.count+(m.Result.HasValue?"　函数返回 "+m.Result:"");
    }
    public static string Indent(string s){return string.Join("\n",s.Split('\n').Select(x=>x==""?"":"    "+x));}
    public string ProgramText(int l){
        string defs=lesson.headers[l]+"\n\n"+string.Join("\n\n",lesson.ops.Select(o=>o.code[l]));
        string calls=Calls(l);
        if(l==3)return defs+"\n\nif __name__ == \"__main__\":\n"+Indent(calls)+"\n";
        if(l==2)return "public class Main {\n"+Indent(defs)+"\n\n    public static void main(String[] args) {\n"+Indent(Indent(calls))+"\n    }\n}\n";
        return (l==0?"#include <stdio.h>\n":"#include <iostream>\n")+"\n"+defs+"\n\nint main("+ (l==0?"void":"") +") {\n"+Indent(calls)+"\n    return 0;\n}\n";
    }
}
