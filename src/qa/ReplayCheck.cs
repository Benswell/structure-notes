using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

class ReplayCheck {
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static T Get<T>(object o, string name) { return (T)o.GetType().GetField(name, Private).GetValue(o); }
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    static void Pump(int milliseconds) {
        var sw = Stopwatch.StartNew();
        do { Application.DoEvents(); Thread.Sleep(4); } while (sw.ElapsedMilliseconds < milliseconds);
    }
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr handle, IntPtr dc, uint flags);
    static Bitmap Capture(Control control) {
        control.Refresh(); Application.DoEvents();
        var bitmap = new Bitmap(control.ClientSize.Width, control.ClientSize.Height);
        using (var g = Graphics.FromImage(bitmap)) {
            var dc = g.GetHdc();
            try { Check(PrintWindow(control.Handle, dc, 3), "PrintWindow"); } finally { g.ReleaseHdc(dc); }
        }
        return bitmap;
    }
    static void Save(Control c,string path) { using(var b=Capture(c))b.Save(path, ImageFormat.Png); }
    static int Differences(Bitmap a, Bitmap b) {
        int d=0;for(int y=0;y<a.Height;y+=2) for(int x=0;x<a.Width;x+=2) if(a.GetPixel(x,y)!=b.GetPixel(x,y))d++;
        return d;
    }
    static void Key(Studio w, Keys key) {
        var message = Message.Create(w.Handle, 0x100, (IntPtr)key, IntPtr.Zero);
        Check((bool)typeof(Studio).GetMethod("ProcessCmdKey",Private).Invoke(w, new object[]{message,key}), "key routing "+key);
    }
    static void Click(object obj,string f) { Get<Button>(obj,f).PerformClick(); }
    static void Rail(StepRail rail,int x) {
        var args = new object[]{ new MouseEventArgs(MouseButtons.Left,1,x,rail.Height/2,0) };
        foreach(string action in new[]{"OnMouseDown","OnMouseMove","OnMouseUp"})
            typeof(StepRail).GetMethod(action,Private).Invoke(rail,args);
    }
    static void Fits(Control child) {
        for(Control p=child.Parent; p!=null; p=p.Parent)
            Check(p.RectangleToScreen(p.ClientRectangle).Contains(child.RectangleToScreen(child.ClientRectangle)),child.Text+" "+child.RectangleToScreen(child.ClientRectangle)+" clipped at "+p.GetType().Name+" "+p.RectangleToScreen(p.ClientRectangle)+" in "+child.FindForm().Size);
    }
    static void Run(bool record) {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Directory.CreateDirectory("qa/capture");
        using (var w = new Studio()) {
            w.ShowInTaskbar=false;w.Opacity=0;w.Show();Pump(160);
            Click(w,"readMode");
            var chapter=Get<ComboBox>(w,"chapterPick");chapter.SelectedIndex=3;
            var lessons=Get<ListBox>(w,"chapters");
            lessons.SelectedItem=lessons.Items.Cast<Reading>().Single(r=>r.Page==21);
            Get<Button[]>(w,"readerButtons")[1].PerformClick();
            var task=Get<ComboBox>(w,"taskPick");task.SelectedItem=task.Items.Cast<Exercise>().Single(t=>t.Id=="P1449");
            var samples=Get<ComboBox>(w,"samplePick");
            Check(samples.Items.Count==2, "both samples");
            Click(w,"replay");
            var player=Get<ReplayPlayer>(w,"activeReplay");
            Check(player!=null && player.Playing && player.Index==0 && player.Sample.Frames[0].Values.Length==0,"empty stack autoplay from lesson");
            var timeout=Stopwatch.StartNew();while(player.Index==0 && timeout.ElapsedMilliseconds<4000) Pump(12);
            Check(player.Index==1 && player.Stage.Phase<1,"autoplay starts motion");
            player.Seek(6,false);Click(player,"right");Pump(65);
            Check(player.Index==7 && player.Sample.Frames[7].Action=="popRight","manual step pops right");
            using(var early=Capture(player.Stage)){
                Pump(220);using(var mid=Capture(player.Stage)){
                    int diff=Differences(early,mid);Console.WriteLine("Actual moving-stage sampled pixel delta "+diff);
                    Check(diff>45,"stationary stage during right operand transfer");
                }
            }
            player.Toggle();Key(w,Keys.Space);float at=player.Stage.Phase;Pump(220);
            Check(!player.Playing && at==player.Stage.Phase && at>0 && at<1,"pause in flight");
            Key(w,Keys.Space);Pump(170);Check(player.Playing && player.Stage.Phase>at,"resume in flight");
            Key(w,Keys.Left);Check(player.Index==6 && !player.Playing && player.Stage.Previous==7,"reverse step");Pump(725);
            var rail=Get<StepRail>(player,"rail");Rail(rail,rail.Width-8);
            Check(player.Index==21 && Get<Label>(player,"result").Text.Contains("16"),"seek to answer");
            Click(player,"rate");Check(Get<Button>(player,"rate").Text.Contains("1.5"),"playback speed");
            Click(player,"play");Check(player.Playing && player.Index==0,"replay");
            Key(w,Keys.End);Click(player,"viewCode");var full=Get<RichTextBox>(player,"fullCode");
            Check(full.Parent.Controls.GetChildIndex(full)==0 && full.Text.Contains("stack.pop()"),"complete code");
            Click(player,"io");var input=Get<RichTextBox>(player,"sampleText");Check(input.Parent.Controls.GetChildIndex(input)==0 && input.Text.Contains(player.Sample.Input),"sample input");
            Click(player,"io");Click(player,"viewCode");player.Seek(9,false);
            var menu=Get<ContextMenuStrip>(player,"languageMenu");
            foreach(string lang in new[]{"C","C++","Java","Python"}){
                Click(player,"languageButton");Check(menu.Visible,"language menu");
                menu.Items.Cast<ToolStripMenuItem>().Single(x=>x.Text==lang).PerformClick();menu.Close();
                Check(player.Index==9 && full.Lines[Get<CodeContext>(player,"contextCode").CurrentLine].Contains("left - right"),"subtraction mapping "+lang);
                Check(full.Text.Contains(lang=="Python"?"sys.stdin":lang=="Java"?"void main(":"int main("),"copyable runnable program "+lang);
                Fits(Get<Button>(player,"languageButton"));
            }
            foreach(Size s in new[]{new Size(880,600),new Size(1220,820)}){
                w.Size=s;Pump(100);Save(w,"qa/capture/window-"+s.Width+".png");foreach(string button in new[]{"leave","play","left","right","rate","viewCode","io","copy"})Fits(Get<Button>(player,button));
                Fits(Get<Label>(player,"counter"));Fits(Get<StepRail>(player,"rail"));
            }
            if(record){
                w.Size=new Size(1100,720);Pump(100);
                player.Seek(6,false);Save(player,"qa/capture/frame-000.png");
                int n=1;
                for(int i=7;i<=10;i++){
                    Click(player,"right");
                    for(int j=0;j<10;j++){Pump(48);Save(player,"qa/capture/frame-"+(n++).ToString("000")+".png");}
                    Pump(170);Save(player,"qa/capture/frame-"+(n++).ToString("000")+".png");
                }
            }
            Key(w,Keys.Escape);Check(Get<ReplayPlayer>(w,"activeReplay")==null && player.IsDisposed && ((Reading)lessons.SelectedItem).Page==21 && Get<int>(w,"readerTab")==1,"return to same page");
            samples.SelectedIndex=1;Click(w,"replay");player=Get<ReplayPlayer>(w,"activeReplay");Check(player.Playing,"autoplay when entering next sample");
            typeof(Form).GetMethod("OnDeactivate", Private).Invoke(w,new object[]{EventArgs.Empty});
            Check(!player.Playing,"background pause");player.Seek(20,false);Click(player,"rate");Click(player,"rate");Click(player,"play");
            var endTimer=Stopwatch.StartNew();while(player.Playing && endTimer.ElapsedMilliseconds<3500)Pump(12);
            Check(!player.Playing && player.Index==21 && player.Stage.Phase==1 && Get<Label>(player,"result").Text.Contains("-7"),"autoplay naturally reaches second answer and stops");
            Click(player,"leave");Check(Get<ReplayPlayer>(w,"activeReplay")==null,"return button");
            var seen=new HashSet<string>();int cases=0,frames=0;
            for(int c=0;c<chapter.Items.Count;c++) {
                chapter.SelectedIndex=c;
                for(int l=0;l<lessons.Items.Count;l++){
                    lessons.SelectedIndex=l;Get<Button[]>(w,"readerButtons")[1].PerformClick();
                    for(int t=0;t<task.Items.Count;t++){
                        task.SelectedIndex=t;var ex=(Exercise)task.SelectedItem;
                        if(!seen.Add(ex.Id))continue;
                        for(int k=0;k<samples.Items.Count;k++) {
                            samples.SelectedIndex=k;Click(w,"replay");player=Get<ReplayPlayer>(w,"activeReplay");
                            for(int i=0;i<player.Sample.Frames.Length;i++){
                                player.Seek(i,false);var f=player.Sample.Frames[i];Check(f.Line>=0 && f.Line<ex.Code.Split('\n').Length,"invalid line "+ex.Id);
                                Check(f.Edges.All(e=>e.Length==2 && e.All(v=>v>=0 && v<f.Values.Length)),"invalid edge "+ex.Id);
                                Check(Get<CodeContext>(player,"contextCode").CurrentLine==f.Line,"code highlighting");
                                using(var bmp=new Bitmap(player.Stage.Width,player.Stage.Height)){
                                    player.Stage.DrawToBitmap(bmp,player.Stage.ClientRectangle);
                                }
                                frames++;
                            }
                            Check(Get<Label>(player,"result").Text.Contains(player.Sample.Answer.Replace("\n","   /   ")),"wrong final output "+ex.Id);
                            Click(player,"leave");cases++;
                        }
                    }
                }
            }
            Check(seen.Count==19 && cases==22,"reachable exercises");Console.WriteLine("Verified "+seen.Count+" exercises, "+cases+" cases, "+frames+" rendered states from lesson UI.");
        }
    }
    [STAThread] static void Main(string[] args){try{Run(args.Contains("--record"));}catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}}
}
