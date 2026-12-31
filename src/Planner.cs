using System;
using System.IO;
using System.Drawing;
using System.Text;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

public partial class Studio {
    void OpenPlanner(int selectedPage=0){
        if(activeReplay!=null||full!=null)return;
        if(searchOpen)CloseSearch();
        int current=selectedPage!=0?selectedPage:tutorial&&reading!=null?reading.Page:ReadingForLab().Page;
        try{
            using(var window=new ReviewPlanner(book,current)){
                window.ShowDialog(this);
                if(window.Target>0)GoPage(window.Target);
            }
        }catch(Exception){
            MessageBox.Show(this,"请保留程序旁的 WebView2 文件并安装 Microsoft Edge WebView2 运行时。其余讲义和实验仍可使用。","复习计划");
        }
    }
}

internal sealed class ReviewPlanner:DeskWindow {
    readonly JavaScriptSerializer json=new JavaScriptSerializer{RecursionLimit=14,MaxJsonLength=524288};
    readonly List<Reading> book;
    readonly int current;
    readonly WebView2 view=new WebView2();
    readonly Label status=new Label();
    readonly PlannerStore store;
    ReviewTask[] tasks;
    internal int Target{get;private set;}

    readonly bool lookup;
    internal bool Failed {get;private set;}
    internal ReviewPlanner(List<Reading> pages,int page):this(pages,page,false){}
    internal ReviewPlanner(List<Reading> pages,int page,bool search){
        lookup=search;
        book=pages;current=page;
        if(!lookup){store=new PlannerStore(book.Select(x=>x.Page));tasks=store.Load();}
        Text="复习计划";BackColor=Look.Page;ForeColor=Look.Body;
        StartPosition=FormStartPosition.CenterParent;
        var bounds=Screen.FromPoint(Cursor.Position).WorkingArea;
        MinimumSize=new Size(Math.Min(bounds.Width,680),Math.Min(bounds.Height,510));
        Size=new Size(Math.Min(bounds.Width,1030),Math.Min(bounds.Height,780));
        status.Dock=DockStyle.Fill;status.TextAlign=ContentAlignment.MiddleCenter;
        status.Text="正在打开复习计划…";status.Font=Look.Ui(11,FontStyle.Regular);Controls.Add(status);
        if(lookup){
            Text="搜索课程";status.Text="正在打开搜索…";
            MinimumSize=new Size(Math.Min(bounds.Width,520),Math.Min(bounds.Height,360));
            Size=new Size(Math.Min(bounds.Width,690),Math.Min(bounds.Height,546));
        }
        StudyPanel.Setup(view,Look.Page);
        Controls.Add(view);view.SendToBack();Shown+=StartAsync;
    }

    async void StartAsync(object sender,EventArgs args){
        try{
            var startup=view.EnsureCoreWebView2Async(null);
            var limit=System.Threading.Tasks.Task.Delay(12000);
            if(await System.Threading.Tasks.Task.WhenAny(startup,limit)!=startup&&!IsDisposed)ShowError();
            await startup;
            if(IsDisposed||view.IsDisposed)return;
            StudyPanel.Load(view,OnRequest,ShowError);
            await System.Threading.Tasks.Task.Delay(10000);
            if(!IsDisposed&&status.Visible)ShowError();
        }catch(Exception){if(!IsDisposed)ShowError();}
    }
    void ShowError(){
        if(lookup){Failed=true;BeginInvoke(new Action(Close));return;}
        status.Text="无法打开复习计划。请检查 Microsoft Edge WebView2 运行时。\n关闭此窗口仍可继续阅读和实验。";
        status.Visible=true;status.BringToFront();view.Visible=false;
    }
    sealed class Request {
        public string type {get;set;}
        public int page {get;set;}
        public ReviewTask[] tasks {get;set;}
    }
    void Send(object payload){
        if(!IsDisposed&&view.CoreWebView2!=null)view.CoreWebView2.PostWebMessageAsJson(json.Serialize(payload));
    }
    void OnRequest(object sender,CoreWebView2WebMessageReceivedEventArgs e){
        if(IsDisposed||e.Source!="about:blank")return;
        try{
            var msg=json.Deserialize<Request>(e.WebMessageAsJson);
            if(msg==null||lookup&&msg.type!="ready"&&msg.type!="open"&&msg.type!="close"&&msg.type!="plan")return;
            switch(msg.type){
                case "ready":
                    // 只复用只读讲义。任务、当前页和提示必须来自这一次打开的窗口。
                    var header=json.Serialize(new {type=lookup?"lookup":"init",current=current,tasks=tasks,warning=lookup?null:store.Warning});
                    var lessons=LessonIndex.For(book).LessonsJson;
                    view.CoreWebView2.PostWebMessageAsJson(header.Substring(0,header.Length-1)+",\"lessons\":"+lessons+"}");
                    view.Visible=true;status.Visible=false;view.BringToFront();view.Focus();break;
                case "open":
                    if(book.Any(x=>x.Page==msg.page)){Target=msg.page;BeginInvoke(new Action(Close));}break;
                case "plan":if(lookup){Target=-1;BeginInvoke(new Action(Close));}break;
                case "close":BeginInvoke(new Action(Close));break;
                case "save":
                    store.Save(msg.tasks);tasks=msg.tasks;Send(new{type="saved"});break;
                case "export":
                    string data=store.Serialize(tasks);
                    BeginInvoke(new Action(()=>ExportPlan(data)));break;
            }
        }catch(InvalidDataException err){Send(new{type="error",message=err.Message});}
        catch(Exception){Send(new{type="error",message="计划未能写入，请检查本机目录的写入权限后重试。"});}
    }
    void ExportPlan(string data){
        using(var dialog=new SaveFileDialog{Filter="JSON 复习计划|*.json",DefaultExt="json",
            FileName="结构手记-复习计划-"+DateTime.Today.ToString("yyyyMMdd")+".json"}){
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            try{
                store.Export(dialog.FileName,data);
                Send(new{type="notice",message="已导出复习计划"});
            }catch(InvalidDataException err){Send(new{type="error",message=err.Message});}
            catch(Exception){Send(new{type="error",message="导出失败，请检查保存位置。"});}
        }
    }
}
