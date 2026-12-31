using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;

static class PlannerCheck {
    static BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    static object Call(object obj,string name,params object[] values){return obj.GetType().GetMethod(name,All).Invoke(obj,values);}
    static object Field(object obj,string name){return obj.GetType().GetField(name,All).GetValue(obj);}
    static void Check(bool ok,string title){if(!ok)throw new Exception(title);}
    static void Pump(int delay){
        var end=DateTime.UtcNow.AddMilliseconds(delay);
        do{Application.DoEvents();Thread.Sleep(10);}while(DateTime.UtcNow<end);
    }
    static string Js(object view,string expression){
        var work=(System.Threading.Tasks.Task<string>)Call(view,"ExecuteScriptAsync",expression);
        for(int i=0;i<300&&!work.IsCompleted;i++)Pump(10);
        Check(work.IsCompleted,"script timed out");return work.Result;
    }
    static void Wait(object view,string expression){
        for(int i=0;i<100;i++){
            if(Js(view,expression)=="true")return;
            Pump(40);
        }
        throw new Exception("WebView 条件未成立 "+expression+" / "+Js(view,"document.body.innerText.slice(0,600)"));
    }
    static void RunPanel(bool first){
        Type type=typeof(Studio).Assembly.GetType("ReviewPlanner");
        using(var form=(Form)Activator.CreateInstance(type,All,null,new object[]{Handbook.Load(),74},null)){
            form.Opacity=0;form.ShowInTaskbar=false;form.Show();
            var view=Field(form,"view");
            for(int i=0;i<200&&((Label)Field(form,"status")).Visible;i++)Pump(50);
            if(((Label)Field(form,"status")).Visible){
                Console.WriteLine(Js(view,"[location.href.slice(0,100),document.readyState,document.body?.innerText?.slice(0,100)]"));
            }
            Check(!((Label)Field(form,"status")).Visible, "WebView2 未就绪 "+((Label)Field(form,"status")).Text);
            Wait(view,"!!document.querySelector('.current')");
            Check(Js(view,"document.body.innerText.includes('P74')")=="true","missing current lesson");
            if(first){
                Js(view,"document.querySelector('.current button').click()");
                Wait(view,"!!document.querySelector('.task')");
                Js(view,"document.querySelector('.tick').click()");
                Wait(view,"!!document.querySelector('.done')");
                Js(view,"document.querySelector('.top .primary').click()");
                Wait(view,"document.querySelectorAll('[cmdk-item]').length===104");
                Js(view,"(()=>{const input=document.querySelector('[cmdk-input]');Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set.call(input,' Ｐ７４ ');input.dispatchEvent(new Event('input',{bubbles:true}))})()");
                Wait(view,"document.querySelector('[cmdk-item][data-selected=true]')?.dataset.value==='74'");
                Wait(view,"document.querySelectorAll('[cmdk-item]').length===1");
                Js(view,"(()=>{const input=document.querySelector('[cmdk-input]');Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set.call(input,'折半查找');input.dispatchEvent(new Event('input',{bubbles:true}))})()");
                Wait(view,"document.querySelectorAll('[cmdk-item]').length>1 && document.querySelector('[cmdk-item]')?.dataset.value==='74' && document.querySelector('[cmdk-item][data-selected=true]')?.dataset.value==='74'");
                Js(view,"document.querySelector('dialog button').click()");
                form.Size=new Size(680,510);Pump(140);
                Check(Js(view,"document.documentElement.scrollWidth<=innerWidth")=="true","horizontal overflow");
                form.Close();
            }else{
                Wait(view,"!!document.querySelector('.task.done')");
                Js(view,"document.querySelector('.open-lesson').click()");Pump(150);
                Check((int)type.GetProperty("Target",All).GetValue(form,null)==74,"wrong lecture target");
            }
        }
    }
    static void StoreChecks(){
        Type type=typeof(Studio).Assembly.GetType("PlannerStore");
        Func<object> create=()=>Activator.CreateInstance(type,All,null,new object[]{new[]{12,74}},null);
        var a=create();var b=create();
        var rows=(Array)Call(a,"Load");Call(b,"Load");
        Check(rows.Length==1,"expected the saved P74 task");
        string path=(string)Field(a,"path"), original=File.ReadAllText(path);
        string exported=Path.Combine(Path.GetDirectoryName(path),"plan-export.json");
        Call(a,"Export",exported,original);Call(a,"Export",exported,original);
        Check(File.ReadAllText(exported)==original,"atomic export");
        foreach(string target in new[]{path,path+".bak",Path.Combine(Path.GetDirectoryName(path),"settings.json")}){
            bool blocked=false;
            try{Call(a,"Export",target,"invalid");}catch(TargetInvocationException e){blocked=e.InnerException is InvalidDataException;}
            Check(blocked,"protected path accepted "+target);
        }
        var empty=Array.CreateInstance(rows.GetType().GetElementType(),0);
        Call(a,"Save",(object)empty);
        bool conflict=false;
        try{Call(b,"Save",(object)rows);}catch(TargetInvocationException e){conflict=e.InnerException is InvalidDataException;}
        Check(conflict,"stale write not rejected");
        File.WriteAllText(path,"invalid");
        var recovered=create();
        Check(((Array)Call(recovered,"Load")).Length==1,"last valid plan not recovered");
        bool readOnly=false;
        try{Call(recovered,"Save",(object)empty);}catch(TargetInvocationException e){readOnly=e.InnerException is InvalidDataException;}
        Check(readOnly&&File.ReadAllText(path)=="invalid","failed to protect damaged file");
        Console.WriteLine("PASS export path protection, write conflict and read-only backup recovery");
    }
    [STAThread] static int Main(){
        try{
            Dpi.Enable();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            string env=Environment.GetEnvironmentVariable("APPDATA");
            Check(!string.IsNullOrEmpty(env)&&env.Contains("artifacts"),"Run through build.ps1 -Test with isolated APPDATA");
            Environment.SetEnvironmentVariable("LOCALAPPDATA",env);
            using(var window=new Studio()){
                window.ShowInTaskbar=false;window.Opacity=0;window.Show();Pump(100);
                Call(window,"GoPage",12);Call(window,"SwitchMode",false);
                var before=window.State;before.Act("connect",0,2);Call(window,"ResetLesson");
                var clean=window.State;Check(before!=clean&&clean.pos==0,"reset");
                Call(window,"MoveHistory",-1);Check(window.State==before&&before.pos==1,"undo reset");
                Call(window,"MoveHistory",1);Check(window.State==clean,"redo reset");
                Call(window,"MoveHistory",-1);before.Act("connect",0,1);Call(window,"MoveHistory",1);
                Check(window.State==before&&before.pos==2,"branch after undo");
                // Exercise the native fallback, independent of WebView2 availability.
                Call(window,"OpenSearch");
                var results=(System.Collections.Generic.List<Reading>)Field(window,"searchResults");
                var hits=(ListBox)Field(window,"searchHits");
                Check(results.Count==Handbook.Load().Count,"empty search");
                foreach(string term in new[]{"74","p74"," Ｐ７４ "}){
                    Call(window,"FillHits",term);
                    Check(hits.SelectedIndex==0&&results[0].Page==74,"page priority: "+term);
                }
                Call(window,"FillHits","快慢指针定位环入口");
                Check(results.Any(r=>r.Page==17),"example title lookup");
                Call(window,"FillHits","__no_such_lesson__");
                Check(results.Count==0&&hits.SelectedIndex==-1,"stale selection after no matches");
                Call(window,"CloseSearch");
                window.Close();
            }
            RunPanel(true);RunPanel(false);StoreChecks();
            Console.WriteLine("PASS reset undo/redo, branching, WebView2 planner, save, reload, search, 680 px, P74");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
