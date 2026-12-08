using System;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

internal static class StartupGuideCheck {
    const BindingFlags Instance=BindingFlags.Instance|BindingFlags.NonPublic;
    static T Field<T>(object target,string name){
        return (T)target.GetType().GetField(name,Instance).GetValue(target);
    }
    static void Need(bool condition,string message){
        if(!condition)throw new InvalidOperationException(message);
    }
    [STAThread] static int Main(){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        new Prefs{Lesson="graph",Page=66,Tutorial=false,GuideSeen=false}.Save();
        using(var studio=new Studio()){
            studio.Opacity=0;
            studio.Show();
            Application.DoEvents();
            Thread.Sleep(45);
            Need(Field<bool>(studio,"tutorial"),"first launch did not open the course guide");
            Need(Field<Reading>(studio,"reading").Page==1,"first launch did not open the opening lesson");
            var start=Field<Button>(studio,"readerAction");
            Need(start.Visible&&start.Text.Contains("链表练习"),"guide's first experiment action is missing");
            start.PerformClick();
            Need(!Field<bool>(studio,"tutorial")&&studio.State.lesson.id=="list","guide did not enter the linked-list canvas");
            Field<Button>(studio,"guideMode").PerformClick();
            Need(Field<bool>(studio,"tutorial")&&Field<Reading>(studio,"reading").Page==1,"persistent guide entry did not reopen the guide");
        }
        Console.WriteLine("PASS first-run guide, linked-list start action, and persistent guide entry");
        return 0;
    }
}
