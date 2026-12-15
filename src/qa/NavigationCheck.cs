using System;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

internal static class NavigationCheck {
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd,int index);
    static void CheckFrame(DeskWindow w){
        const int nativeBorder=0x00C40000; // WS_BORDER, WS_DLGFRAME or WS_THICKFRAME
        Require((GetWindowLong(w.Handle,-16)&nativeBorder)==0,"native frame overlaps dark chrome");
        Require(w.RectangleToScreen(w.ClientRectangle)==w.Bounds,"visible frame outside client");
    }
    static void CheckGrips(){
        var resize=typeof(DeskWindow).GetMethod("ResizeBounds",BindingFlags.Static|BindingFlags.NonPublic);
        var initial=new Rectangle(300,220,1260,850);var min=new Size(880,600);
        for(int edge=10;edge<=17;edge++){
            bool left=edge==10||edge==13||edge==16,right=edge==11||edge==14||edge==17;
            bool top=edge>=12&&edge<=14,bottom=edge>=15;
            var r=(Rectangle)resize.Invoke(null,new object[]{initial,min,edge,left?900:-900,top?900:-900});
            Require(r.Width==(left||right?min.Width:initial.Width)&&r.Height==(top||bottom?min.Height:initial.Height),"grip "+edge);
            Require((left?r.Right==initial.Right:r.Left==initial.Left)&&(top?r.Bottom==initial.Bottom:r.Top==initial.Top),"opposite edge "+edge);
        }
    }
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static T Get<T>(Studio w,string field){return (T)typeof(Studio).GetField(field,Private).GetValue(w);}
    static void Run(Studio w,string method,params object[] args){typeof(Studio).GetMethod(method,Private).Invoke(w,args);Pump();}
    static void Pump(){for(int k=0;k<4;k++){Application.DoEvents();Thread.Sleep(12);}}
    static void Click(Studio w,string field){Get<Button>(w,field).PerformClick();Pump();}
    static void Require(bool valid,string detail){if(!valid)throw new Exception(detail);}
    [STAThread] static int Main(){
        Dpi.Enable();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try{
            CheckGrips();new Prefs{GuideSeen=false}.Save();
            using(var w=new Studio()){
                w.ShowInTaskbar=false;w.Opacity=0;w.Show();Pump();CheckFrame(w);
                w.Size=new Size(880,600);Pump();
                Rectangle normal=w.Bounds;
                for(int k=0;k<3;k++){
                    w.WindowState=FormWindowState.Maximized;Pump();
                    Require(w.RectangleToScreen(w.ClientRectangle)==Screen.FromControl(w).WorkingArea,"maximized area");
                    w.WindowState=FormWindowState.Normal;Pump();
                    CheckFrame(w);Require(w.Bounds==normal,"restored size "+w.Bounds+" expected "+normal);
                }
                Click(w,"afterDemo");
                Require(Get<Label>(w,"demoHint").Text.Contains("走不到 B"),"guide after");
                Click(w,"beforeDemo");
                Require(Get<Label>(w,"demoTrace").Text.Contains("B"),"guide before");
                Click(w,"readMode");
                Require(Get<Reading>(w,"reading").Page==2,"guide to course");
                Require(((Exercise)Get<ComboBox>(w,"taskPick").SelectedItem).Id=="P1160","prefer cited task");
                Run(w,"OpenSearch");Get<TextBox>(w,"searchQuery").Text="折半";
                Run(w,"JumpToHit");Require(Get<Reading>(w,"reading").Page==74,"title ranking");
                var pages=new[]{17,46,64,91,94,98};
                foreach(int page in pages){
                    Run(w,"GoPage",page);
                    Require(Get<Button>(w,"runDemo").Visible&&Get<ExampleEntry>(w,"related").Page==page,"direct demo P"+page);
                }
                Run(w,"GoPage",21);
                var tabs=Get<Button[]>(w,"readerButtons");
                tabs[1].PerformClick();Pump();
                var article=Get<RichTextBox>(w,"article");
                Require(!article.Text.Contains("样例输出")&&!article.Text.Contains("解题思路"),"solution exposed");
                Click(w,"checkAnswer");Require(article.Text.Contains("解题提示"),"hint");
                tabs[2].PerformClick();Pump();
                var task=(Exercise)Get<ComboBox>(w,"taskPick").SelectedItem;
                var frames=task.Cases[0].Frames;
                Require(article.Text.Contains(frames[frames.Length-1].Text),"truncated solution");
                Click(w,"guideMode");Click(w,"readerAction");
                foreach(ToolStripItem item in Get<ToolStrip>(w,"actions").Items){
                    Require(item.Placement==ToolStripItemPlacement.Main,"action clipped: "+item.Text);
                }
                Click(w,"readMode");Require(Get<Reading>(w,"reading").Page==12,"lab to lesson");
            }
            Console.WriteLine("PASS window bounds, guide, search, lesson links, hints, solution and compact toolbar");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
