using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

// All embedded views use the same offline page. Only the host chooses the active tool.
internal static class StudyPanel {
    internal static void Setup(WebView2 view,Color background){
        view.Dock=DockStyle.Fill;
        view.DefaultBackgroundColor=background;
        view.CreationProperties=new CoreWebView2CreationProperties{
            UserDataFolder=Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA")??Prefs.Folder,"StructureNotes","ReviewView")
        };
    }
    internal static void Load(WebView2 view,EventHandler<CoreWebView2WebMessageReceivedEventArgs> onMessage,Action fail){
        var core=view.CoreWebView2;
        core.Settings.AreDefaultContextMenusEnabled=false;
        core.Settings.AreDevToolsEnabled=false;
        core.Settings.AreBrowserAcceleratorKeysEnabled=false;
        core.Settings.IsZoomControlEnabled=false;
        core.Settings.IsStatusBarEnabled=false;
        core.Settings.AreHostObjectsAllowed=false;
        bool initial=true;
        core.NavigationStarting+=(s,e)=>{
            bool local=e.Uri=="about:blank"||e.Uri.StartsWith("data:text/html",StringComparison.OrdinalIgnoreCase);
            e.Cancel=!initial||!local;
            initial=false;
        };
        core.NavigationCompleted+=(s,e)=>{if(!e.IsSuccess&&!view.IsDisposed)fail();};
        core.NewWindowRequested+=(s,e)=>e.Handled=true;
        core.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
        core.WebMessageReceived+=onMessage;
        core.ProcessFailed+=(s,e)=>{if(!view.IsDisposed)fail();};
        using(var input=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Planner.html"),Encoding.UTF8)){
            core.NavigateToString(input.ReadToEnd());
        }
    }
}

public partial class Studio {
    readonly Panel mapHost=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty,BackColor=Look.Card};
    WebView2 mapView;
    bool mapAvailable,mapReady;
    void EnsureMap(){
        if(!mapAvailable||!OnStartGuide||mapView!=null)return;
        try{StartMap();}catch(Exception){MapFallback();}
    }
    async void StartMap(){
        try{
            mapView=new WebView2{AccessibleName="链表访问路径"};
            StudyPanel.Setup(mapView,Look.Card);
            mapHost.Controls.Add(mapView);mapView.SendToBack();
            await mapView.EnsureCoreWebView2Async(null);
            if(IsDisposed||mapView.IsDisposed)return;
            StudyPanel.Load(mapView,OnMapRequest,MapFallback);
        }catch(Exception){MapFallback();}
    }
    void MapFallback(){
        mapReady=false;
        if(IsDisposed||diagram.IsDisposed)return;
        diagram.Visible=true;diagram.BringToFront();
        if(mapView!=null&&!mapView.IsDisposed)mapView.Visible=false;
    }
    void OnMapRequest(object sender,CoreWebView2WebMessageReceivedEventArgs e){
        if(IsDisposed||e.Source!="about:blank")return;
        switch(e.WebMessageAsJson){
            case "{\"type\":\"ready\"}":mapReady=true;SyncMap();return;
            case "{\"type\":\"drawn\"}":
                if(mapReady){diagram.Visible=false;mapView.Visible=true;mapView.BringToFront();}
                return;
        }
        if(!mapReady||!OnStartGuide||!Enabled)return;
        switch(e.WebMessageAsJson){
            case "{\"type\":\"before\"}":ShowDemo(false);break;
            case "{\"type\":\"after\"}":ShowDemo(true);break;
            case "{\"type\":\"find\"}":BeginInvoke(new Action(ToggleSearch));break;
            case "{\"type\":\"plan\"}":BeginInvoke(new Action(()=>OpenPlanner()));break;
            case "{\"type\":\"keys\"}":BeginInvoke(new Action(ShowShortcuts));break;
        }
    }
    void SyncMap(){
        if(!mapReady||mapView==null||mapView.IsDisposed)return;
        try{
            mapView.CoreWebView2.PostWebMessageAsJson("{\"type\":\"map\",\"after\":"+(diagram.Changed?"true":"false")+"}");
        }catch(Exception){MapFallback();}
    }
}
