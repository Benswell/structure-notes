using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Reflection;
using System.Web.Script.Serialization;

public class TraceFrame {
    public string Action,Token,Left,Right,Result,LeftKey,RightKey;public int TokenIndex;public string[] Keys,Tokens;public string[] Values;public int[][] Edges;public int Focus,Line;public string Text;
}
public class ExampleCase {public string Input,Answer;public TraceFrame[] Frames;}
public class ExampleListing { public string Code; public Dictionary<string,int> Lines; }
public class Exercise {
    public Dictionary<string,ExampleListing> Listings;
    public string Id,Title,Brief,Why,Code;public ExampleCase[] Cases;
    public string Url {get{return "https://www.luogu.com.cn/problem/"+Id;}}
    public override string ToString(){return Id+"  "+Title;}
    public static Dictionary<string,Exercise> Load(){
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("exercises.json")))
            return new JavaScriptSerializer{MaxJsonLength=5000000}.Deserialize<Exercise[]>(reader.ReadToEnd()).ToDictionary(x=>x.Id);
    }
    public static string[] Choices(int p){
        string ids;
        if(p<8)ids="P1427 P1115 P1177";
        else if(p<12||p==19)ids="P1427 P2249 P1102 P1160";
        else if(p<=18)ids="P1160 P1427";
        else if(p<=22||p>=27&&p<=30)ids="P1449 P1981 P1427";
        else if(p<=31)ids="P1540 P1144";
        else if(p==32)ids="P1427 P1177";
        else if(p<=40)ids="P3375 P3370";
        else if(p<=54)ids="P1305 P1030 P1090";
        else if(p==55)ids="P1090 P3378";
        else if(p<=57)ids="P3367 P3366";
        else if(p==65)ids="P3366 P3367";
        else if(p==67||p==68)ids="P3371 P1144";
        else if(p<=71)ids="P1144 P3366 P3371";
        else if(p<=75)ids="P2249 P1102";
        else if(p<=84)ids="P2249 P1305 P1030";
        else if(p<=89)ids="P3370 P1102 P1540";
        else if(p==96||p==97||p>=101)ids="P3378 P1090 P1177";
        else ids="P1177 P3378 P1090";
        return ids.Split(' ');
    }
}
