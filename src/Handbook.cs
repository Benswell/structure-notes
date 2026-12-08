using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
public class Reading {
    public int Chapter, Page;
    public string Part, Related;
    public string Url {get{return "https://www.bilibili.com/video/BV1b7411N798/?p="+Page;}}
    public string Title, Lab, Lead, Example, Question, Answer;
    public List<string> Notes=new List<string>(), Steps=new List<string>();
    public override string ToString(){return Title;}
}
public static class Handbook {
    public static readonly string[] Chapters={"课程导引","绪论","线性表","栈、队列和数组","串","树与二叉树","图","查找","排序"};
    public static List<Reading> Load(){
        using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("catalog.json"),Encoding.UTF8)){
            var rows=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<List<CatalogEntry>>(r.ReadToEnd());
            var result=new List<Reading>();
            foreach(var row in rows){
                string title=System.Text.RegularExpressions.Regex.Replace(row.Part,@"^[0-9.+_\-]+[ _]*","").Replace("_"," · ");
                if(row.Page==1)title="上手指南";
                var entry=new Reading{Chapter=row.Chapter,Page=row.Page,Part=row.Part,Title=title,Lead=row.Note,Lab=row.Lab};
                entry.Notes.Add("#本节要点");entry.Notes.Add(row.Note);
                entry.Notes.AddRange(row.Details);
                result.Add(entry);
            }
            return result;
        }
    }
}

public class CatalogEntry {public int Chapter,Page,Reference;public string Part,Note,Lab;public string[] Details;}
