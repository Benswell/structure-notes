using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public class Command {
    public string name {get;set;}
    public int[] args {get;set;}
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
    public Session(Lesson spec){lesson=spec; Replay();}
    public void Replay(){
        m=new Model();
        foreach(var c in lesson.init.Concat(actions.Take(pos))) m.Run(c.name,c.args);
    }
    public void Act(string name, params int[] args){
        m.Run(name,args);
        if(pos<actions.Count)actions.RemoveRange(pos,actions.Count-pos);
        actions.Add(new Command(name,args));pos++;
    }
    public Command Last {get{return pos==0?lesson.init.Last():actions[pos-1];}}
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
        if(lesson.id=="graph")return m.visitedCount>0?"访问顺序　"+string.Join(" → ",m.order.Take(m.visitedCount).Select(Model.Name)):"顶点数 "+(m.vertices-m.Removed.Count)+"　·　从一个顶点拖到另一个顶点可以连线";
        if(lesson.id=="search")return m.found>=0?"已找到，下标 "+m.found:m.low>m.high?"区间已空，查找失败":"目标 "+m.target+"　候选区间 ["+m.low+", "+m.high+"]";
        if(lesson.id=="sort")return m.roundIndex>=m.count-1?"排序完成":"第 "+(m.roundIndex+1)+" 趟　下一对下标 "+m.cursor+" 和 "+(m.cursor+1);
        if(lesson.id=="queue")return "队首下标 "+m.front+"　元素数 "+m.count+" / 8";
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
