using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Web.Script.Serialization;

// Store only course references and completion flags. Titles always come from the bundled catalog.
internal sealed class ReviewTask {
    public string date { get; set; }
    public int page { get; set; }
    public bool done { get; set; }
}

internal sealed class ReviewFile {
    public int version { get; set; }
    public ReviewTask[] tasks { get; set; }
}

internal sealed class PlannerStore {
    internal const int Limit=2000;
    readonly HashSet<int> pages;
    readonly JavaScriptSerializer json=new JavaScriptSerializer{RecursionLimit=12,MaxJsonLength=512000};
    readonly string path=Path.Combine(Prefs.Folder,"reviews.json");
    string original;
    internal string Warning {get; private set;}
    internal PlannerStore(IEnumerable<int> available){pages=new HashSet<int>(available);}
    internal ReviewTask[] Validate(ReviewTask[] tasks){
        if(tasks==null||tasks.Length>Limit)throw new InvalidDataException("复习计划最多可保存 2000 项。");
        var seen=new HashSet<string>();
        foreach(var row in tasks){
            DateTime date;
            if(row==null||!pages.Contains(row.page)||
                !DateTime.TryParseExact(row.date,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date)||
                date.Year<1900||date.Year>2199||!seen.Add(row.date+"/"+row.page))
                throw new InvalidDataException("日期、课程编号或重复项有误，请检查复习计划。");
        }
        return tasks;
    }
    string Read(string file){
        if(!File.Exists(file))return null;
        if(new FileInfo(file).Length>512000)throw new InvalidDataException("复习文件过大，请先检查文件。");
        return File.ReadAllText(file,Encoding.UTF8);
    }
    ReviewTask[] Parse(string value){
        var data=json.Deserialize<ReviewFile>(value);
        if(data==null||data.version!=1)throw new InvalidDataException("不支持的复习计划版本。");
        return Validate(data.tasks);
    }
    internal ReviewTask[] Load(){
        try{
            original=Read(path);
            if(original==null)return new ReviewTask[0];
            return Parse(original);
        }catch(Exception){
            Warning="无法读取复习计划。已保留原文件，本次只读。";
            try{
                var previous=Parse(Read(path+".bak"));
                Warning="原计划无法读取，当前显示上次备份。请先导出备份，本次只读。";
                return previous;
            }catch(Exception){return new ReviewTask[0];}
        }
    }
    internal string Serialize(ReviewTask[] tasks){
        return json.Serialize(new ReviewFile{version=1,tasks=Validate(tasks)});
    }
    internal void Export(string target,string data){
        target=Path.GetFullPath(target);
        var reserved=new[]{path,path+".bak",path+".lock",Path.Combine(Prefs.Folder,"settings.json")};
        if(reserved.Any(file=>string.Equals(Path.GetFullPath(file),target,StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("请选择其他文件名，以免覆盖本机计划或设置。");
        string tmp=Path.Combine(Path.GetDirectoryName(target),Guid.NewGuid().ToString("N")+".tmp");
        try{
            File.WriteAllText(tmp,data,new UTF8Encoding(false));
            if(File.Exists(target))File.Replace(tmp,target,null);
            else File.Move(tmp,target);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    internal void Save(ReviewTask[] tasks){
        if(Warning!=null)throw new InvalidDataException(Warning);
        string data=Serialize(tasks);
        Directory.CreateDirectory(Prefs.Folder);
        using(new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)){
            if(original!=Read(path))throw new InvalidDataException("另一个窗口已修改计划，请重新打开复习计划后再操作。");
            string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllText(tmp,data,new UTF8Encoding(false));
                if(original==null)File.Move(tmp,path);
                else File.Replace(tmp,path,path+".bak");
                original=data;
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
    }
}
