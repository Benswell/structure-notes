using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// These messages target only the temporary, transparent test controls.
static class PickerCheck {
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr window,int message,IntPtr wParam,IntPtr lParam);
    static void Pump(){
        var end=DateTime.UtcNow.AddMilliseconds(65);
        while(DateTime.UtcNow<end){Application.DoEvents();Thread.Sleep(4);}
    }
    static void Check(bool test,string error){if(!test)throw new Exception(error);}
    static void Press(Control target,Keys key){
        PostMessage(target.Handle,0x100,(IntPtr)key,(IntPtr)1);
        PostMessage(target.Handle,0x101,(IntPtr)key,(IntPtr)1);
        Pump();
    }
    static void Click(Control target,Point pos) {
        IntPtr xy=(IntPtr)(pos.X | (pos.Y<<16));
        PostMessage(target.Handle,0x200,IntPtr.Zero,xy);
        PostMessage(target.Handle,0x201,(IntPtr)1,xy);
        PostMessage(target.Handle,0x202,IntPtr.Zero,xy);
        Pump();
    }
    static int Active(ContextMenuStrip menu) {
        for(int i=0;i<menu.Items.Count;i++)if(menu.Items[i].Selected)return i;
        return -1;
    }
    [STAThread] static int Main() {
        try {
            Dpi.Enable();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            using(var frame=new Form{StartPosition=FormStartPosition.Manual,Location=new Point(40,40),ClientSize=new Size(480,360),Opacity=0,ShowInTaskbar=false}){
                var picker=new FilterPicker{AccessibleName="实践操作",Location=new Point(314,310),Width=152,DropDownWidth=252};
                frame.Controls.Add(picker);
                for(int i=0;i<25;i++)picker.Items.Add("第 "+i+" 步");
                picker.SelectedIndex=7;
                var menu=(ContextMenuStrip)typeof(FilterPicker).GetField("Menu",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(picker);
                menu.Opacity=0;
                int changes=0,commits=0;
                picker.SelectedIndexChanged+=delegate{changes++;};
                picker.SelectionChangeCommitted+=delegate{commits++;};
                frame.Show();picker.Focus();Pump();
                Click(picker,new Point(35,12));
                Check(menu.Visible && picker.DroppedDown,"Open by pointer");
                Check(frame.RectangleToScreen(frame.ClientRectangle).Contains(menu.Bounds),"Outside client area");
                Check(menu.Bottom<picker.PointToScreen(Point.Empty).Y,"Wrong placement");
                Check(Active(menu)==7,"Initial selection");
                Press(picker,Keys.Up);
                Check(Active(menu)==6 && picker.SelectedIndex==7,"Arrow key preview");
                Press(picker,Keys.Escape);
                Check(!picker.DroppedDown && picker.SelectedIndex==7 && changes==0 && commits==0,"Cancel without commit");
                Press(picker,Keys.F4);
                Check(menu.Visible,"Open via F4");
                Press(picker,Keys.End);
                Check(Active(menu)==24&&menu.Items[24].Available,"Last option in a scrollable menu");
                Press(picker,Keys.Home);
                Check(Active(menu)==0&&menu.Items[0].Available,"First option");
                Press(picker,Keys.Down);
                Press(picker,Keys.Enter);
                Check(!menu.Visible&&picker.SelectedIndex==1&&changes==1&&commits==1,"Single keyboard commit");
                picker.DroppedDown=true;Pump();
                var item=menu.Items[3].Bounds;
                Click(menu,new Point(item.Left+22,item.Top+13));
                Check(!menu.Visible&&picker.SelectedIndex==3&&changes==2&&commits==2,"Single mouse commit");
                picker.DroppedDown=true;Pump();
                var pos=menu.PointToScreen(new Point(20,80));
                PostMessage(menu.Handle,0x20a,(IntPtr)(-120<<16),(IntPtr)(pos.X|(pos.Y<<16)));
                Pump();
                Check(Active(menu)==4&&picker.SelectedIndex==3&&!menu.Items[0].Available,"Wheel preview");
                Click(frame,new Point(10,10));
                Check(!menu.Visible&&picker.SelectedIndex==3&&changes==2,"Cancel on outside click");
                Console.WriteLine("PASS picker placement, pointer and keyboard selection, scrolling, cancellation and single commit");
            }
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}