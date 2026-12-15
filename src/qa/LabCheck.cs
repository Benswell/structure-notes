using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal static class LabCheck {
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    static T Field<T>(object value, string field) {
        return (T)value.GetType().GetField(field, Instance).GetValue(value);
    }
    static void Need(bool condition, string message) {
        if (!condition) throw new InvalidOperationException(message);
    }
    static void Pump(int ms) {
        var watch = Stopwatch.StartNew();
        do { Application.DoEvents(); Thread.Sleep(3); } while (watch.ElapsedMilliseconds < ms);
    }
    static void SelectLesson(Studio studio, string id) {
        var chapters = Field<ListBox>(studio, "chapters");
        chapters.SelectedItem = chapters.Items.Cast<Lesson>().Single(lesson => lesson.id == id);
        Button(studio, "tools", "重置本节");
        Field<ToolStripButton>(studio, "linkTool").PerformClick();
        Pump(60);
    }
    static void Button(Studio studio, string strip, string label) {
        var button = Field<ToolStrip>(studio, strip).Items.OfType<ToolStripButton>().Single(b => b.Text == label);
        Need(button.Enabled, label + " disabled");
        button.PerformClick();
    }
    static void Mouse(LabCanvas canvas, string eventName, Point p) {
        var args = new MouseEventArgs(MouseButtons.Left, 1, p.X, p.Y, 0);
        typeof(LabCanvas).GetMethod("OnMouse" + eventName, Instance).Invoke(canvas, new object[]{args});
    }
    static void Delete(LabCanvas canvas) {
        var handler = typeof(LabCanvas).GetMethod("OnKeyDown", Instance);
        var oldKey = new KeyEventArgs(Keys.Delete);
        handler.Invoke(canvas, new object[]{oldKey});
        Need(!oldKey.Handled, "Delete still invokes the removal shortcut");
        var key = new KeyEventArgs(Keys.Back);
        typeof(LabCanvas).GetMethod("OnKeyDown", Instance).Invoke(canvas, new object[]{key});
        Need(key.Handled, "Backspace key not handled by selected canvas");
    }
    static void Click(LabCanvas canvas, Point point) { Mouse(canvas, "Down", point); Mouse(canvas, "Up", point); }
    static void ClickEdge(LabCanvas canvas, int from, int to) {
        var pts = (PointF[])typeof(LabCanvas).GetMethod("Curve", Instance).Invoke(canvas, new object[]{from, to});
        // Several points of a user-drawn curve can lie beneath a node.
        foreach (var fraction in new[]{.5f, .25f, .75f, .125f, .875f}) {
            var pt = pts[(int)((pts.Length - 1) * fraction)];
            Click(canvas, new Point((int)(pt.X * canvas.Zoom), (int)(pt.Y * canvas.Zoom)));
            if (canvas.SelectedFrom == from && canvas.SelectedTo == to) return;
        }
        throw new InvalidOperationException("could not select edge " + from + "->" + to);
    }
    static Bitmap Render(LabCanvas canvas) {
        var image = new Bitmap(canvas.ClientSize.Width, canvas.ClientSize.Height);
        canvas.DrawToBitmap(image, canvas.ClientRectangle);
        return image;
    }
    static int[] Pixels(Bitmap bitmap) {
        var area = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
        var data = bitmap.LockBits(area, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try {
            int[] pixels = new int[bitmap.Width * bitmap.Height];
            for (int y = 0; y < bitmap.Height; y++)
                Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), pixels, y * bitmap.Width, bitmap.Width);
            return pixels;
        } finally { bitmap.UnlockBits(data); }
    }
    static int PixelDelta(Bitmap first, Bitmap second) {
        int[] a = Pixels(first), b = Pixels(second);
        int changed = 0;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) changed++;
        return changed;
    }
    static void VisibleTransition(LabCanvas canvas, string name) {
        Need(canvas.ChangeAnimating, "timer did not start: " + name);
        using (var start = Render(canvas)) {
            Pump(225);
            using (var during = Render(canvas)) {
                int change = PixelDelta(start, during);
                Need(change > 18, "no visible intermediate motion: " + name + " (" + change + " pixels)");
                Pump(700);
                using (var finished = Render(canvas)) {
                    int finish = PixelDelta(during, finished);
                    Need(finish > 18, "intermediate and finished frames identical: " + name + " (" + finish + " pixels)");
                    Console.WriteLine(name + ": " + change + " / " + finish + " changed pixels between first, middle, and final renders");
                }
            }
        }
        Need(!canvas.ChangeAnimating, "timer did not finish: " + name);
    }
    static void CheckView(LabCanvas canvas, Panel viewport) {
        Need(!viewport.HorizontalScroll.Visible && !viewport.VerticalScroll.Visible && viewport.ClientSize == canvas.Size, "canvas / scrollbar bounds");
        foreach (var cell in Field<Dictionary<int, RectangleF>>(canvas, "cells").Values) {
            var r = new RectangleF(cell.X * canvas.Zoom, cell.Y * canvas.Zoom, cell.Width * canvas.Zoom, (cell.Height + 18) * canvas.Zoom);
            Need(viewport.ClientRectangle.Contains(Rectangle.Ceiling(r)), "cell and label clipped: " + r + " in " + viewport.ClientSize);
        }
    }
    static void Linked(Studio studio, LabCanvas canvas) {
        SelectLesson(studio, "list");
        Field<Button[]>(studio,"languageButtons")[0].PerformClick();
        var a = canvas.Position(0, true);
        var c = canvas.Position(2, false);
        Mouse(canvas, "Down", a);
        Mouse(canvas, "Move", new Point(a.X+25, Math.Max(8, a.Y-45)));
        Mouse(canvas, "Move", new Point(c.X-35, Math.Max(8, c.Y-60)));
        Mouse(canvas, "Move", c);
        Need(studio.State.pos == 0, "committed preview before release");
        Mouse(canvas, "Up", c);
        Need(studio.State.m.Nodes[0].next == studio.State.m.Nodes[2] && studio.State.Last.name == "connect", "freehand commit A->C");
        Need(Field<RichTextBox>(studio, "calls").Text.Contains("connect(A, C)") &&
             Field<RichTextBox>(studio, "trace").Text.Contains("A->next"), "code did not update with pointer");
        VisibleTransition(canvas, "redirect pointer");
        ClickEdge(canvas, 0, 2);
        Delete(canvas);
        Need(studio.State.m.Nodes[0].next == null && studio.State.m.Removed.Count == 0, "Delete edge removed a node");
        VisibleTransition(canvas, "delete edge");
        Button(studio, "tools", "撤销");
        Need(studio.State.m.Nodes[0].next == studio.State.m.Nodes[2], "undo edge");
        VisibleTransition(canvas, "undo edge delete");
        Button(studio, "tools", "重做");
        Need(studio.State.m.Nodes[0].next == null, "redo edge");
        VisibleTransition(canvas, "redo edge delete");
        Click(canvas, canvas.Position(2, false));
        Delete(canvas);
        Need(studio.State.m.Removed.Contains(2) && studio.State.m.Nodes[1].next == null, "Delete node incident edges");
        VisibleTransition(canvas, "delete node");
        Button(studio, "tools", "撤销");
        VisibleTransition(canvas, "undo node delete");
        Button(studio, "actions", "新建节点");
        VisibleTransition(canvas, "append node");
        Button(studio, "actions", "插入后继");
        Need(studio.State.m.Nodes[0].next == studio.State.m.Nodes.Last(), "insert successor");
        VisibleTransition(canvas, "insert successor");
        int count=studio.State.m.Nodes.Count,position=studio.State.pos;
        Button(studio,"tools","撤销");
        Need(studio.State.m.Nodes.Count==count-1 && studio.State.pos==position-2,"undo entire insertion");
        Button(studio,"tools","重做");
        Need(studio.State.m.Nodes.Count==count && studio.State.m.Nodes[0].next==studio.State.m.Nodes.Last(),"redo entire insertion");
    }
    static void ExamSequence(Studio studio,LabCanvas canvas){
        SelectLesson(studio,"array");
        Field<Button>(studio,"examButton").PerformClick();
        var ops=Field<ComboBox>(studio,"ops");
        var host=Field<ToolStripControlHost>(studio,"valueHost");
        var call=Field<RichTextBox>(studio,"examNote");
        var source=Field<RichTextBox>(studio,"examSource");
        var stage=Field<Label>(studio,"examStage");
        var actions=Field<ToolStrip>(studio,"actions");
        Need(!actions.Items.OfType<ToolStripButton>().Any(b=>(b.Text=="在此插入"||b.Text=="删除所选")&&b.Enabled),"unselected array actions");
        Click(canvas,canvas.Position(1,false));
        host.Control.Controls.OfType<TextBox>().Single().Text="20";
        Need(stage.Text=="操作预览" && call.Text.Contains("ListInsert(L, 2, 20);") && call.Text.Contains("48、34、27"),"preview text");
        Need(studio.State.pos==0&&studio.State.m.count==4&&ops.Text=="在此插入","preview committed");
        Field<Button>(studio,"typesTab").PerformClick();
        Need(source.Text.Contains("typedef struct"),"type declaration");
        Field<Button>(studio,"algorithmTab").PerformClick();
        Need(source.Text.Contains("L.data[i - 1]"),"function body");
        Button(studio,"actions","在此插入");
        Need(stage.Text=="本步结果"&&studio.State.m.values.Take(5).SequenceEqual(new[]{12,20,27,34,48}),"commit");
        var demo=CourseExample.ReviewArray(studio.State);
        Need(demo.Steps.Count==7 && demo.Steps[3].Shift.Slots.SequenceEqual(new[]{12,27,34,34,48}),"copy order");
        using(var player=new CoursePlayer(studio.State,demo,0)){
            player.Opacity=0;player.ShowInTaskbar=false;player.Show();Pump(80);
            typeof(CoursePlayer).GetMethod("Pause",Instance).Invoke(player,null);
            foreach(int i in new[]{3,0,6,4,1,5,2}){
                typeof(CoursePlayer).GetMethod("ShowStep",Instance).Invoke(player,new object[]{i});
                var f=demo.Steps[i];
                Need(Field<Session>(player,"preview").m.values.Take(5).SequenceEqual(f.Shift.Slots),"seek to step "+i);
                Need(Field<CodeContext>(player,"code").CurrentLine==f.Row,"line "+i);
            }
            player.Close();
        }
        Need(studio.State.pos==1&&studio.State.m.values[1]==20,"review mutated history");
        studio.Size=new Size(880,600);Pump(70);
        Field<Button>(studio,"expandCode").PerformClick();Pump(70);
        Need(source.Width>=540,"compact expanded listing");
        Field<Button>(studio,"expandCode").PerformClick();Pump(70);
        Need(call.Visible&&canvas.Height>=80,"restore preview");
        Click(canvas,canvas.Position(1,false));Button(studio,"actions","删除所选");
        Need(call.Text.Contains("ListDelete(L, 2, e)")&&studio.State.m.count==4,"erase selection");
        demo=CourseExample.ReviewArray(studio.State);
        Need(demo.Steps.Last().Shift.Length==4&&demo.Steps.Last().Shift.Slots.Take(4).SequenceEqual(new[]{12,27,34,48}),"left shift");
        Button(studio,"tools","撤销");Need(studio.State.m.count==5&&call.Text.Contains("ListInsert"),"undo deletion");
        Button(studio,"tools","重做");Need(studio.State.m.count==4&&call.Text.Contains("ListDelete"),"redo deletion");
        ops.SelectedIndex=studio.State.lesson.ops.ToList().FindIndex(op=>op.name=="swapAt");
        Need(stage.Text=="函数示例" && studio.State.pos==2,"browse example");
    }
    static void ArraySwap(Studio studio, LabCanvas canvas) {
        SelectLesson(studio, "array");
        var a = canvas.Position(0, false);
        var b = canvas.Position(2, false);
        Mouse(canvas, "Down", a); Mouse(canvas, "Move", b); Mouse(canvas, "Up", b);
        Need(studio.State.Last.name == "swapAt" && studio.State.m.values[0] == 34 && studio.State.m.values[2] == 12, "array swap");
        VisibleTransition(canvas, "array swap by drag");
        foreach (var button in Field<Button[]>(studio, "languageButtons")) {
            button.PerformClick();
            Need(Field<RichTextBox>(studio, "calls").Text.Contains("swapAt(0, 2)") &&
                 Field<RichTextBox>(studio, "function").Text.Contains("swapAt"), "language switch after swap: " + button.Text);
        }
        Button(studio, "actions", "追加");
        Need(canvas.ChangeAnimating, "append animation");
        Field<ToolStripButton>(studio, "moveTool").PerformClick();
        var pos = studio.State.pos;
        a = canvas.Position(3, false);
        b = new Point(a.X, a.Y+18);
        Mouse(canvas, "Down", a); Mouse(canvas, "Move", b); Mouse(canvas, "Up", b);
        Need(studio.State.selected == 3 && studio.State.pos == pos && !canvas.ChangeAnimating, "drag during animation");
        Need(canvas.Position(3, false) != a, "moving tool did not reposition node");
    }
    static void Graph(Studio studio, LabCanvas canvas) {
        SelectLesson(studio, "graph");
        ClickEdge(canvas, 0, 1); Delete(canvas);
        Need(studio.State.m.edges[1] == 0 && studio.State.m.edges[16] == 0, "undirected edge deletion symmetry");
        VisibleTransition(canvas, "undirected edge delete");
        Button(studio, "tools", "撤销");
        VisibleTransition(canvas, "undo undirected edge delete");
        Click(canvas, canvas.Position(0, false)); Delete(canvas);
        VisibleTransition(canvas, "graph vertex delete");
        Need(studio.State.m.Removed.Contains(0) && studio.State.m.edges[2] == 0 && studio.State.m.edges[32] == 0, "graph incident edges");
    }
    static void Fullscreen(Studio studio, LabCanvas canvas) {
        SelectLesson(studio, "list");
        var view = Field<Panel>(studio, "viewport");
        var full = Field<ToolStripButton>(studio, "fullTool");
        foreach (Size size in new[]{new Size(1220,820), new Size(880,600)}) {
            studio.Size = size; Pump(100);
            full.PerformClick();
            var window = Field<Form>(studio, "full"); window.Opacity = 0; Pump(350);
            Need(Field<ToolStrip>(studio, "tools").Font.SizeInPoints >= 10.5f, "fullscreen font");
            Field<ToolStripButton>(studio, "moveTool").PerformClick();
            var start = canvas.Position(2, false);
            var target = new Point(canvas.Width-28, canvas.Height-34);
            Mouse(canvas,"Down",start); Mouse(canvas,"Move",target); Mouse(canvas,"Up",target);
            Need(canvas.Position(2,false) != start && studio.State.pos == 0, "fullscreen move mutated code or did not move");
            full.PerformClick(); Pump(360);
            CheckView(canvas, view);
            for (int i = 0; i < 3; i++) {
                var p = canvas.Position(i,false);
                Click(canvas,p); Need(studio.State.selected == i, "unreachable after fullscreen: " + i);
            }
        }
        Console.WriteLine("Two fullscreen/move/restore cycles, with nodes and labels inside the canvas at 1220x820 and 880x600.");
    }
    static void TreeEditing(Studio studio, LabCanvas canvas) {
        SelectLesson(studio,"bst");
        var host=Field<ToolStripControlHost>(studio,"valueHost");
        var editor=host.Control;
        var number=editor.Controls.OfType<TextBox>().Single();
        int width=editor.Width, hostWidth=host.Width;
        Need(width<=140 && width>=75,"initial numeric editor width "+width);
        for(int k=0;k<120;k++){
            Click(canvas,canvas.Position(k%5+1,false));
            Need(editor.Width==width && host.Width==hostWidth,"numeric editor grew on selection");
        }
        Click(canvas,canvas.Position(5,false)); // key 6, below root 8
        number.Text="10";Button(studio,"actions","添加右孩子");
        Need(studio.State.pos==0,"accepted value outside ancestor range");
        number.Text="6";Button(studio,"actions","添加右孩子");
        Need(studio.State.m.right[5]==6 && studio.State.m.values[6]==6,"equal right child");
        Click(canvas,canvas.Position(5,false));
        var items=Field<ToolStrip>(studio,"actions").Items.OfType<ToolStripButton>();
        Need(!items.Single(b=>b.Text=="添加右孩子").Enabled,"occupied slot enabled");
        number.Text="5";Button(studio,"actions","添加左孩子");
        Need(studio.State.m.left[5]==7 && studio.State.m.values[7]==5,"direct left child");
        Need(canvas.Position(7,false).X<canvas.Position(5,false).X && canvas.Position(6,false).X>canvas.Position(5,false).X,"child layout reversed");
        Button(studio,"tools","撤销");Need(studio.State.m.left[5]==0,"undo direct child");
        Button(studio,"tools","重做");Need(studio.State.m.left[5]==7,"redo direct child");
        for(int k=0;k<6;k++){number.Text="40";Button(studio,"actions","自动插入");Need(editor.Width==width && host.Width==hostWidth,"numeric width after insert");}
        Need(studio.State.m.count==13 && studio.State.m.values.Count(x=>x==40)==6,"duplicate insertion");
        Console.WriteLine("120 selection changes and repeated insertions: editor width "+width+" px");
    }
    static void CourseAndEdits(Studio studio,LabCanvas board){
        int examples=0,steps=0;
        foreach(var lesson in Lesson.Load()){
            SelectLesson(studio,lesson.id);
            var s=studio.State;
            int id=lesson.id=="bst"?s.m.root:lesson.id=="hash"?2:0;
            if(lesson.id=="graph"){Button(studio,"actions","新建顶点");id=5;}
            Click(board,board.Position(id,false));
            int before=s.pos;Delete(board);
            Need(s.pos==before+1,"Backspace history in "+lesson.id);
            switch(lesson.id){
            case "list":case "graph":Need(s.m.Removed.Contains(id),"removed membership");break;
            case "hash":Need(s.m.findKey(2)==-1,"deleted hash key");break;
            case "heap":case "bst":Need(s.m.missing[id]==1,"deleted tree node");break;
            default:Need(s.m.count==lesson.init.Count(x=>x.name=="appendValue"||x.name=="enqueue"||x.name=="push")-1,"one fewer element");break;
            }
            Button(studio,"tools","撤销");Need(s.pos==before,"undo edit");
            if(lesson.id=="bst"||lesson.id=="heap"){
                int parent=lesson.id=="bst"?s.m.root:0,child=lesson.id=="bst"?s.m.left[parent]:1;
                var a=board.Position(parent,false);var b=board.Position(child,false);
                Click(board,new Point((a.X+b.X)/2,(a.Y+b.Y)/2));
                Need(board.SelectedFrom==parent && board.SelectedTo==child,"pick tree edge "+lesson.id);
                int count=s.m.count;Delete(board);
                Need(s.m.count==count&&s.m.editing!=0,"cut preserves vertices");
                Need(lesson.id=="bst"?s.m.left[parent]==0:s.m.cut[child]==1,"edge really removed");
                Button(studio,"actions","用剩余节点重建");Need(s.m.count==count&&s.m.editing==0,"tree rebuilt");
            }
            if(lesson.id=="list"){
                var execute=typeof(Studio).GetMethod("Execute",Instance);
                execute.Invoke(studio,new object[]{"makeNode",new[]{72}});
                execute.Invoke(studio,new object[]{"connect",new[]{2,3}});
                Click(board,board.Position(2,false));
            }
            if(lesson.id=="graph")s.Act("setEdge",0,5,1);
            foreach(var entry in ExampleCatalog.All.Where(x=>x.LessonId==lesson.id)){
                var demo=entry.Build(s,entry.Id=="basic"?72:entry.SuggestedValue);
                int pos=s.pos;
                using(var p=new CoursePlayer(s,demo,0)){
                    p.Opacity=0;p.ShowInTaskbar=false;p.Show(studio);Pump(50);
                    var nav=typeof(CoursePlayer).GetMethod("ShowStep",Instance);
                    foreach(int lang in new[]{0,1,2,3}){
                        Field<FilterPicker>(p,"languages").SelectedIndex=lang;
                        for(int k=0;k<demo.Steps.Count;k++){
                            nav.Invoke(p,new object[]{k});
                            Need(!string.IsNullOrWhiteSpace(demo.Rows[demo.Steps[k].Row][lang]),"empty highlighted statement");
                            steps++;
                        }
                        nav.Invoke(p,new object[]{0});
                    }
                    if(lesson.id=="list"&&entry.Id=="basic")Need(demo.Steps.Last().Node==3,"custom node participates in example");
                    if(lesson.id=="graph"&&entry.Id=="basic")Need(demo.Steps.Any(f=>f.Node==5),"new graph vertex visited");
                    Need(s.pos==pos,"example mutated user's history");p.Close();examples++;
                }
            }
        }
        Console.WriteLine("10 labs, "+examples+" course examples, "+steps+" step/language combinations.");
    }
    [STAThread] static int Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        new Prefs{Lesson="list",Tutorial=false,GuideSeen=true}.Save();
        int failures=0;
        foreach (var test in new Action<Studio,LabCanvas>[]{CourseAndEdits,TreeEditing, Linked, ExamSequence, ArraySwap, Graph, Fullscreen}) {
            try {
                using (var studio = new Studio()) {
                    studio.ShowInTaskbar = false; studio.Opacity = 0; studio.Show(); Pump(100);
                    test(studio, Field<LabCanvas>(studio,"board"));
                }
                Console.WriteLine("PASS " + test.Method.Name);
            } catch (Exception e) { Console.Error.WriteLine("FAIL " + test.Method.Name + ": " + e); failures++; }
        }
        return failures == 0 ? 0 : 1;
    }
}
