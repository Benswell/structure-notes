using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

public partial class Studio : Form {
    readonly Lesson[] lessons=Lesson.Load();
    readonly Dictionary<string,Session> sessions=new Dictionary<string,Session>();
    public Session State {get;private set;}
    readonly Color dark=Look.Ink, paper=Look.Page;
    readonly Font ui=new Font("Microsoft YaHei UI",10), mono=new Font("Consolas",11);
    readonly ListBox chapters=new ListBox();
    readonly Label status=new Label();
    readonly Button readMode=new Button(),labMode=new Button(),guideMode=new Button();
    readonly Panel content=new Panel(),lessonPage=new Panel(),labPage=new Panel();
    readonly RichTextBox article=new RichTextBox();
    readonly RichTextBox function=CodeBox(),calls=CodeBox(),trace=CodeBox();
    readonly ValueStepper input=new ValueStepper();
    readonly Button[] languageButtons=new Button[4];
    readonly ComboBox ops=new FilterPicker();
    int language;
    readonly ToolStrip actions=new ToolStrip(),tools=new ToolStrip();
    readonly TabControl details=new TabControl();
    readonly Panel viewport=new Panel();
    readonly LabCanvas board=new LabCanvas();
    readonly ToolStripLabel zoomLabel=new ToolStripLabel();
    bool tutorial,updating,answer;
    static RichTextBox CodeBox(){return new RichTextBox{Dock=DockStyle.Fill,ReadOnly=true,WordWrap=false,DetectUrls=false,BorderStyle=BorderStyle.None,BackColor=Look.Card,ForeColor=Look.Ink};}
    public Studio(){
        Text="结构手记 · 王道数据结构学习版";Font=ui;ForeColor=Look.Ink;BackColor=paper;StartPosition=FormStartPosition.CenterScreen;
        Size=new Size(1220,820);MinimumSize=new Size(880,600);
        var screen=Screen.PrimaryScreen.WorkingArea;Size=new Size(Math.Min(Width,screen.Width),Math.Min(Height,screen.Height));
        var shell=Grid(1,2);shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,236));shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Controls.Add(shell);
        var sidebar=Grid(6,1);sidebar.BackColor=Look.Side;sidebar.Padding=new Padding(16,15,16,12);
        Rows(sidebar,62,42,42,40,48,-1);shell.Controls.Add(sidebar,0,0);
        sidebar.Controls.Add(new Wordmark(),0,0);
        ModeButton(readMode,"数据结构教程",true);ModeButton(labMode,"代码可视化",false);
        sidebar.Controls.Add(readMode,0,1);sidebar.Controls.Add(labMode,0,2);
        guideMode.Text="上手指南";guideMode.Dock=DockStyle.Fill;guideMode.TextAlign=ContentAlignment.MiddleLeft;
        Look.Button(guideMode,false);guideMode.Click+=(o,e)=>OpenStartGuide();sidebar.Controls.Add(guideMode,0,3);
        sideHead.Dock=DockStyle.Fill;sidebar.Controls.Add(sideHead,0,4);sideHead.Controls.Add(LabelText("实验目录",10,true,Look.Muted));
        chapterPick.DropDownStyle=ComboBoxStyle.DropDownList;chapterPick.Dock=DockStyle.Bottom;sideHead.Controls.Add(chapterPick);chapterPick.BringToFront();
        var names=Handbook.Chapters.Select((n,i)=>(i==0?n:"第"+"一二三四五六七八"[i-1]+"章  "+n)).ToArray();chapterPick.Items.AddRange(names);
        chapterPick.SelectedIndexChanged+=(o,e)=>{if(tutorial&&!loadingNav)ShowReadingIndex(null);};
        chapters.Dock=DockStyle.Fill;chapters.BorderStyle=BorderStyle.None;chapters.BackColor=Look.Side;chapters.ForeColor=Look.Ink;
        chapters.DrawMode=DrawMode.OwnerDrawFixed;chapters.ItemHeight=40;chapters.DrawItem+=DrawChapter;
        chapters.AccessibleName="章节目录";sidebar.Controls.Add(new ScrollPane(chapters),0,5);
        var main=Grid(2,1);main.Padding=new Padding(22,17,22,16);Rows(main,102,-1);shell.Controls.Add(main,1,0);
        main.Controls.Add(hero,0,0);content.Dock=DockStyle.Fill;main.Controls.Add(content,0,1);content.Controls.Add(labPage);content.Controls.Add(lessonPage);
        labPage.Dock=lessonPage.Dock=DockStyle.Fill;
        BuildLab();BuildTutorial();
        foreach(var l in lessons){sessions[l.id]=new Session(l);chapters.Items.Add(l);}
        chapters.SelectedIndexChanged+=(o,e)=>{
            if(loadingNav||chapters.SelectedIndex<0)return;
            if(tutorial){reading=(Reading)chapters.SelectedItem;answer=false;readerTab=0;}
            else{State=sessions[((Lesson)chapters.SelectedItem).id];board.ResetDrag();}
            RefreshView();chapters.Invalidate();chapters.Update();
        };
        RestorePreferences();
    }
    void RestorePreferences(){
        var prefs=Prefs.Load();
        bool showGuide=!prefs.GuideSeen;
        var area=Screen.PrimaryScreen.WorkingArea;
        if(prefs.Left.HasValue && prefs.Top.HasValue){
            var location=new Point(prefs.Left.Value,prefs.Top.Value);
            area=Screen.FromPoint(location).WorkingArea;
            StartPosition=FormStartPosition.Manual;
        }
        Size=new Size(Math.Min(area.Width,Math.Max(MinimumSize.Width,prefs.Width)),
                      Math.Min(area.Height,Math.Max(MinimumSize.Height,prefs.Height)));
        if(StartPosition==FormStartPosition.Manual)
            Location=new Point(Math.Max(area.Left,Math.Min(prefs.Left.Value,area.Right-Width)),
                               Math.Max(area.Top,Math.Min(prefs.Top.Value,area.Bottom-Height)));
        language=Math.Max(0,Math.Min(3,prefs.Language));
        courseLanguage=prefs.CourseLanguage;courseSpeed=prefs.CourseSpeed;
        SyncLanguages();
        chapters.SelectedIndex=Math.Max(0,Array.FindIndex(lessons,l=>l.id==prefs.Lesson));
        reading=book.FirstOrDefault(page=>page.Page==prefs.Page);
        if(showGuide)OpenStartGuide();
        else if(prefs.Tutorial && book.Count>0){
            tutorial=true;
            NavigateToReading(reading??ReadingForLab());
            readerTab=Math.Max(0,Math.Min(2,prefs.ReaderTab));
            RenderTutorial();
        }
        if(prefs.Maximized)WindowState=FormWindowState.Maximized;
        Shown+=(o,e)=>{
            board.Zoom=prefs.Zoom>0 && prefs.Zoom<=2.5f ? prefs.Zoom : 1f;
            board.FitViewport(viewport.ClientSize,false);
            UpdateZoomLabel();
        };
        FormClosed+=(o,e)=>{
            var bounds=WindowState==FormWindowState.Normal?Bounds:RestoreBounds;
            prefs.Left=bounds.X;prefs.Top=bounds.Y;prefs.Width=bounds.Width;prefs.Height=bounds.Height;
            if(WindowState!=FormWindowState.Minimized)prefs.Maximized=WindowState==FormWindowState.Maximized;
            prefs.Lesson=State.lesson.id;prefs.Language=language;
            if(!showGuide||!OnStartGuide||readerTab!=0){
                prefs.Page=reading==null?-1:reading.Page;
                prefs.Tutorial=tutorial;prefs.ReaderTab=readerTab;
            }
            prefs.GuideSeen=true;
            prefs.CourseLanguage=courseLanguage;prefs.CourseSpeed=courseSpeed;
            prefs.Zoom=full==null?board.Zoom:windowZoom;
            prefs.Save();
        };
    }
    static TableLayoutPanel Grid(int rows,int cols){return new TableLayoutPanel{RowCount=rows,ColumnCount=cols,Dock=DockStyle.Fill,Margin=Padding.Empty,Padding=Padding.Empty};}
    static void Rows(TableLayoutPanel grid,params int[] heights){foreach(int h in heights)grid.RowStyles.Add(new RowStyle(h<0?SizeType.Percent:SizeType.Absolute,h<0?100:h));}
    static Label LabelText(string text,float size,bool bold,Color color){return new Label{Text=text,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,ForeColor=color,Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular)};}
    void ModeButton(Button b,string label,bool read){
        b.Text=label;b.Dock=DockStyle.Fill;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.TextAlign=ContentAlignment.MiddleLeft;
        b.Click+=(o,e)=>SwitchMode(read);
    }
    void DrawChapter(object sender,DrawItemEventArgs e){
        if(e.Index<0)return;bool on=e.Index==chapters.SelectedIndex;
        using(var bg=new SolidBrush(Look.Side))e.Graphics.FillRectangle(bg,e.Bounds);
        if(on){using(var path=Look.Round(new RectangleF(e.Bounds.X+2,e.Bounds.Y+2,e.Bounds.Width-4,e.Bounds.Height-5),14))using(var brush=new SolidBrush(Look.Raised))e.Graphics.FillPath(brush,path);}
        if(!tutorial)NavGlyph.Draw(e.Graphics,e.Index,e.Bounds.X+12,e.Bounds.Y+(e.Bounds.Height-15)/2,on?Look.Accent:Look.Muted);
        TextRenderer.DrawText(e.Graphics,(tutorial?"P"+((Reading)chapters.Items[e.Index]).Page+"   ":"")+chapters.Items[e.Index].ToString(),ui,new Rectangle(e.Bounds.X+(tutorial?10:39),e.Bounds.Y,e.Bounds.Width-(tutorial?13:42),e.Bounds.Height),on?Look.Ink:Look.Muted,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
    }
    static void SetupStrip(ToolStrip t){t.GripStyle=ToolStripGripStyle.Hidden;t.Dock=DockStyle.Fill;t.BackColor=Look.Card;t.ForeColor=Look.Ink;t.Renderer=new DeskRenderer();t.Font=new Font("Microsoft YaHei UI",9);}
    static ToolStripButton Tool(ToolStrip t,string text,Action action,bool enabled=true){
        var b=new ToolStripButton(text){DisplayStyle=ToolStripItemDisplayStyle.Text,Enabled=enabled,Margin=new Padding(2,4,2,4),Padding=new Padding(4,0,4,0)};b.Click+=(o,e)=>action();t.Items.Add(b);return b;
    }
    void BuildLab(){
        var dashboard=Grid(3,1);
        dashboard.RowStyles.Add(new RowStyle(SizeType.Percent,56));dashboard.RowStyles.Add(new RowStyle(SizeType.Absolute,49));dashboard.RowStyles.Add(new RowStyle(SizeType.Percent,44));labPage.Controls.Add(dashboard);
        var layout=Grid(4,1);Rows(layout,38,-1,42,32);dashboard.Controls.Add(Surface.Wrap(layout,new Padding(10,6,10,8)),0,0);
        canvasLayout=layout;SetupStrip(tools);tools.Items.Add("交互画布").ToolTipText="拖动空白处或按住鼠标中键平移画布";tools.Items.Add(new ToolStripSeparator());linkTool=Tool(tools,"连线",()=>SetMove(false));moveTool=Tool(tools,"移动",()=>SetMove(true));fullTool=Tool(tools,"全屏  F11",ToggleFull);tools.Items.Add(new ToolStripSeparator());
        Tool(tools,"−",()=>ScaleBoard(-.25f));tools.Items.Add(zoomLabel);Tool(tools,"＋",()=>ScaleBoard(.25f));Tool(tools,"居中",()=>{board.CenterView();board.Zoom=1;ScaleBoard(0);});
        tools.Items.Add(new ToolStripSeparator());Tool(tools,"撤销",()=>MoveHistory(-1));Tool(tools,"重做",()=>MoveHistory(1));Tool(tools,"重置本节",()=>{State=sessions[State.lesson.id]=new Session(State.lesson);RefreshView();});
        layout.Controls.Add(tools,0,0);
        viewport.Dock=DockStyle.Fill;viewport.AutoScroll=false;viewport.BackColor=Look.Card;board.Dock=DockStyle.Fill;viewport.Controls.Add(board);viewport.SizeChanged+=(o,e)=>{if(board.Data!=null && !resizing){resizing=true;try{board.LayoutCells();board.FitViewport(viewport.ClientSize,false);UpdateZoomLabel();}finally{resizing=false;}}};layout.Controls.Add(viewport,0,1);
        board.MouseUp+=(sender,e)=>{if(e.Button==MouseButtons.Right)SetMove(!board.Moving);};board.DeleteSelection=RemoveSelection;board.Drop=OnDrop;board.Preview=OnPreview;board.Pick=()=>{
            if(actionSelection!=ActionSelection)UpdateActions();
            UpdateStatus();
        };
        SetupStrip(actions);layout.Controls.Add(actions,0,2);
        input.Font=ui;
        var editorSize=new Size(108,28);
        valueHost=new ToolStripControlHost(input){AutoSize=false,Size=editorSize};
        valueLabel=actions.Items.Add("数值");actions.Items.Add(valueHost);
        status.Padding=new Padding(10,0,0,0);status.BackColor=Look.Card;status.Dock=DockStyle.Fill;status.TextAlign=ContentAlignment.MiddleLeft;status.AutoEllipsis=true;status.ForeColor=Look.Muted;layout.Controls.Add(status,0,3);
        var choices=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};dashboard.Controls.Add(choices,0,1);choices.Padding=new Padding(0,8,0,0);
        AddCourseMenu(choices);
        ops.DropDownStyle=ComboBoxStyle.DropDownList;
        var languages=new FlowLayoutPanel{AutoSize=true,WrapContents=false,BackColor=Look.Card,Margin=new Padding(3,0,4,0),Padding=new Padding(2,1,2,1)};
        foreach(var name in new[]{"C","C++","Java","Python"}){
            int index=languages.Controls.Count;var b=new Button{Text=name,Width=name=="Python"?62:46,Margin=new Padding(1,0,1,0),AccessibleName="切换到 "+name};
            languageButtons[index]=b;Look.Button(b,index==0);b.Padding=Padding.Empty;b.Width=name=="Python"?66:(name=="C"?34:52);b.Height=29;b.Click+=(o,e)=>{language=index;SyncLanguages();RefreshCode();};
            languages.Controls.Add(b);
        }
        SyncLanguages();choices.Controls.Add(languages);ops.AccessibleName="函数实现";ops.Width=120;choices.Controls.Add(ops);
        var export=new Button{Text="导出完整源码",AutoSize=true,FlatStyle=FlatStyle.Flat};Look.Button(export,false);choices.Controls.Add(export);export.Click+=(o,e)=>Export();
        ops.SelectedIndexChanged+=(o,e)=>{if(!updating && State!=null)DisplayFunction();};
        var columns=Grid(1,2);columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));dashboard.Controls.Add(columns,0,2);
        var left=Grid(2,1);Rows(left,32,-1);
        left.Controls.Add(LabelText("函数实现",11,true,Look.Ink),0,0);left.Controls.Add(new ScrollPane(function),0,1);
        var leftCard=Surface.Wrap(left,new Padding(16,8,14,12));leftCard.Margin=new Padding(0,0,5,0);columns.Controls.Add(leftCard,0,0);
        var right=Grid(2,1);Rows(right,35,-1);
        var modes=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,BackColor=Look.Card};
        right.Controls.Add(modes,0,0);
        foreach(var item in new[]{new{Title="本步展开",Box=trace},new{Title="函数调用记录",Box=calls}}){
            int idx=details.TabPages.Count;var page=new TabPage(item.Title);details.TabPages.Add(page);
            var chip=new Button{Text=item.Title,AutoSize=true};Look.Button(chip,idx==0);
            chip.Click+=(o,e)=>details.SelectedIndex=idx;modes.Controls.Add(chip);
        }
        var codeHost=new Panel{Dock=DockStyle.Fill,BackColor=Look.Card};var callsPane=new ScrollPane(calls);var tracePane=new ScrollPane(trace);codeHost.Controls.Add(callsPane);codeHost.Controls.Add(tracePane);tracePane.BringToFront();right.Controls.Add(codeHost,0,1);
        details.SelectedIndex=0;details.SelectedIndexChanged+=(o,e)=>{
            (details.SelectedIndex==0?tracePane:callsPane).BringToFront();
            for(int i=0;i<modes.Controls.Count;i++)Look.Button((Button)modes.Controls[i],i==details.SelectedIndex);
        };
        var rightCard=Surface.Wrap(right,new Padding(15,7,12,12));rightCard.Margin=new Padding(5,0,0,0);columns.Controls.Add(rightCard,1,0);
        function.Font=calls.Font=trace.Font=mono;foreach(var box in new[]{function,trace,calls})box.TextChanged+=(o,e)=>CodeTint.Apply((RichTextBox)o);
    }
    void RefreshView(){
        if(State==null)return;
        if(State.lesson.id=="list"||State.lesson.id=="graph"){
            int bound=State.lesson.id=="list"?State.m.Nodes.Count:State.m.vertices;
            if(State.selected<0||State.selected>=bound||State.m.Removed.Contains(State.selected))State.selected=Enumerable.Range(0,bound).Where(n=>!State.m.Removed.Contains(n)).DefaultIfEmpty(-1).First();
        }
        Look.Button(readMode,tutorial&&!OnStartGuide);Look.Button(labMode,!tutorial);Look.Button(guideMode,OnStartGuide);
        chapterPick.Visible=tutorial;foreach(var caption in sideHead.Controls.OfType<Label>())caption.Visible=!tutorial;
        hero.Section=tutorial?"王道数据结构   /   "+Handbook.Chapters[reading.Chapter]+"     P"+reading.Page+" / "+book.Count:"交互实验   /   "+State.lesson.group;
        hero.Heading=tutorial?reading.Title:State.lesson.title;hero.Intro=tutorial?reading.Part:(State.lesson.id=="list"?"试一试：将 A 的 next 连到 C，观察从 head 出发能访问哪些节点。":State.lesson.desc);
        hero.Kind=tutorial?reading.Lab:State.lesson.id;UpdatePractice();
        lessonPage.Visible=tutorial;labPage.Visible=!tutorial;if(tutorial){lessonPage.BringToFront();RenderTutorial();return;}
        labPage.BringToFront();board.Data=State;board.LayoutCells();if(board.OutsideViewport(viewport.ClientSize))board.FitViewport(viewport.ClientSize,false);UpdateZoomLabel();RefreshCode();UpdateActions();SetMove(board.Moving);
        tools.Items.OfType<ToolStripButton>().First(b=>b.Text=="撤销").Enabled=State.pos>0;
        tools.Items.OfType<ToolStripButton>().First(b=>b.Text=="重做").Enabled=State.pos<State.actions.Count;
    }
    void ScaleBoard(float delta){board.Zoom=Math.Min(2.5f,Math.Max(.5f,board.Zoom+delta));board.LayoutCells();board.FitViewport(viewport.ClientSize,false);UpdateZoomLabel();}
    void MoveHistory(int d){
        int n=State.pos+d;if(n<0 || n>State.actions.Count)return;
        board.BeforeEdit();board.Deselect();State.pos=n;State.Replay();State.selected=0;RefreshView();board.AfterEdit();
    }
    void SyncLanguages(){
        for(int i=0;i<4;i++){var b=languageButtons[i];b.BackColor=i==language?Look.Pale:Look.Card;b.ForeColor=i==language?Look.Accent:Look.Muted;}
    }
    void DisplayFunction(){if(ops.SelectedIndex>=0)function.Text=State.lesson.ops[ops.SelectedIndex].code[language];}
    void RefreshCode(){
        if(State==null)return;updating=true;ops.Items.Clear();ops.Items.AddRange(State.lesson.ops.Select(o=>(object)o.name).ToArray());
        ops.SelectedItem=State.Last.name;updating=false;DisplayFunction();calls.Text=State.Calls(language);calls.SelectionStart=calls.TextLength;calls.ScrollToCaret();
        int made=State.m.Nodes.Count-(State.Last.name=="makeNode"?1:0);
        trace.Text=State.Call(State.Last,language,ref made)+"\n\n"+State.Expanded(language);
    }
    void UpdateStatus(){
        string id=State.lesson.id;
        if(board.SelectedFrom>=0 && (id=="bst"||id=="heap")){
            status.Text="已选连线 ["+board.SelectedFrom+"] → ["+board.SelectedTo+"]    ·    Backspace 断开";return;
        }
        if(State.m.editing!=0){
            status.Text="自由编辑中    ·    Backspace 删除所选节点或线    ·    重建后继续算法";return;
        }
        if(id=="bst"){
            status.Text=board.HasNode?"父节点 ["+State.selected+"]  值 "+State.m.values[State.selected]+"    ·    左孩子较小，右孩子可相等    ·    Backspace 删除":
                "点选父节点可添加左、右孩子    ·    "+State.Summary();return;
        }
        if(board.SelectedFrom>=0){status.Text="已选连线    "+Model.Name(board.SelectedFrom)+(id=="graph"?" — ":" → ")+Model.Name(board.SelectedTo)+"     ·     Backspace（退格键） 断开连接";return;}
        if(board.HasNode && (id=="list"||id=="graph")){status.Text="已选节点    "+Model.Name(State.selected)+"     ·     Backspace（退格键） 移除节点及其连线";return;}
        if(board.HasNode){status.Text="已选下标 ["+State.selected+"]    ·    Backspace 删除元素";return;}
        if(board.Moving){status.Text="拖动节点调整布局，拖动空白处平移画布     |     "+State.Summary();return;}status.Text=State.Summary()+(id=="list"?"　｜　拖动蓝色 next 圆点到目标节点":id=="array"?"　｜　拖格子交换，单击选择插入位置":id=="graph"?"　｜　拖到另一顶点以添加或移除边":"");
    }
    void Execute(string name,params int[] args){board.BeforeEdit();board.Deselect();State.Act(name,args);RefreshView();board.AfterEdit();}
    void AddTreeChild(int parent,int side){
        int key=input.Value;
        if(!State.m.CanAddChild(parent,side,key)){
            status.Text="值 "+key+" 不适合所选位置。沿根节点比较：较小走左边，相等或较大走右边。";return;
        }
        Execute("addChild",parent,side,key);
    }
    int ActionSelection {get{return State.lesson.id=="bst"&&!board.HasNode?-1:State.selected;}}
    void UpdateActions(){
        actionSelection=ActionSelection;
        // Only the operation buttons change when another node is selected.
        while(actions.Items.Count>2){var item=actions.Items[actions.Items.Count-1];actions.Items.Remove(item);item.Dispose();}
        var m=State.m;var id=State.lesson.id;int i=State.selected;bool room=m.count<32;
        valueLabel.Available=valueHost.Available=id!="graph";
        Func<int> v=()=>input.Value;
        if(m.editing!=0 && (id=="bst"||id=="heap")){
            Tool(actions,"用剩余节点重建",()=>Execute(id=="bst"?"rebuildBst":"rebuildHeap"));
            return;
        }
        switch(id){
        case "list":
            Tool(actions,"新建节点",()=>Execute("makeNode",v()),m.Nodes.Count<32);
            if(i<0)break;
            Tool(actions,"插入后继",()=>{State.Act("makeNode",v());Execute("insertAfter",i,State.m.Nodes.Count-1);},m.Nodes.Count<32);
            Tool(actions,"断开 next",()=>Execute("connect",i,-1),m.Nodes[i].next!=null);
            Tool(actions,"跳过后继",()=>Execute("skipNext",i),m.Nodes[i].next!=null);
            Tool(actions,"设为表头",()=>Execute("setHead",i));bool cycle;State.Reachable(out cycle);
            Tool(actions,"反转",()=>Execute("reverseList"),!cycle);break;
        case "array":
            Tool(actions,"追加",()=>Execute("appendValue",v()),room);
            Tool(actions,"在此插入",()=>Execute("insertAt",Math.Min(i,m.count),v()),room);
            Tool(actions,"删除所选",()=>{State.selected=Math.Max(0,i-1);Execute("eraseAt",i);},i<m.count);break;
        case "stack":Tool(actions,"压栈",()=>Execute("push",v()),room);Tool(actions,"弹栈",()=>Execute("pop"),m.count>0);Tool(actions,"读取栈顶",()=>Execute("peek"),m.count>0);break;
        case "queue":Tool(actions,"入队",()=>Execute("enqueue",v()),m.count<8);Tool(actions,"出队",()=>Execute("dequeue"),m.count>0);Tool(actions,"读取队首",()=>Execute("frontValue"),m.count>0);break;
        case "hash":Tool(actions,"插入键",()=>Execute("putKey",v()));Tool(actions,"查找键",()=>Execute("findKey",v()));break;
        case "bst":
            bool parent=board.HasNode && i>0 && i<=m.count;
            Tool(actions,"添加左孩子",()=>AddTreeChild(i,0),room&&parent&&m.left[i]==0);
            Tool(actions,"添加右孩子",()=>AddTreeChild(i,1),room&&parent&&m.right[i]==0);
            Tool(actions,"自动插入",()=>Execute("insertKey",v()),room);
            Tool(actions,"查找节点",()=>Execute("searchTree",v()));break;
        case "heap":Tool(actions,"插入堆",()=>Execute("heapPush",v()),room);Tool(actions,"取出堆顶",()=>Execute("heapPop"),m.count>0);break;
        case "graph":Tool(actions,"新建顶点",()=>Execute("addVertex"),m.vertices<16||m.Removed.Count>0);Tool(actions,"从所选顶点广度优先遍历",()=>Execute("breadthFirst",i),i>=0);break;
        case "sort":Tool(actions,"追加数值",()=>Execute("appendSort",v()),room);Tool(actions,"比较下一对",()=>Execute("bubbleStep"),m.roundIndex<m.count-1);break;
        case "search":Tool(actions,"有序插入",()=>Execute("insertSorted",v()),room);Tool(actions,"开始查找",()=>Execute("beginSearch",v()));Tool(actions,"比较中点",()=>Execute("binaryStep"),m.found<0&&m.low<=m.high);break;
        }
    }
    ToolStripControlHost valueHost;
    ToolStripItem valueLabel;
    int actionSelection;
    Command Gesture(int a,int b){
        switch(State.lesson.id){
        case "list":return new Command("connect",a,b);
        case "array":return new Command("swapAt",a,b);
        default:return new Command("setEdge",a,b,1-State.m.edges[a*16+b]);
        }
    }
    void OnPreview(int a,int b){
        if(a<0||b<0){RefreshCode();UpdateStatus();return;}
        var c=Gesture(a,b);int n=0;ops.SelectedItem=c.name;
        trace.Text=(language==3?"# ":"// ")+"松开后执行\n"+State.Call(c,language,ref n);
        if(State.lesson.id=="list")trace.AppendText("\n\n"+Model.Name(a)+(language<2?"->":".")+"next = "+Model.Name(b)+(language==3?"":";"));
        if(full!=null)status.Text="松开后执行   "+State.Call(c,language,ref n);details.SelectedIndex=0;
    }
    void OnDrop(int a,int b){var c=Gesture(a,b);details.SelectedIndex=0;Execute(c.name,c.args);if(c.name=="connect"&&a==0&&b==2)status.Text="已连接 A → C     ·     "+State.Summary()+"     ·     观察本步展开";
        if(full!=null){int made=0;status.Text=State.Call(c,language,ref made)+"     |     "+State.Summary();}}
    void Export(){
        using(var dialog=new SaveFileDialog{Filter=new[]{"C 源码|*.c","C++ 源码|*.cpp","Java 源码|*.java","Python 源码|*.py"}[language],FileName=language==2?"Main.java":State.lesson.id+new[]{".c",".cpp",".java",".py"}[language]}){
            if(dialog.ShowDialog(this)==DialogResult.OK){try{File.WriteAllText(dialog.FileName,State.ProgramText(language),new UTF8Encoding(false));status.Text="已导出 "+dialog.FileName;}catch(IOException ex){MessageBox.Show(this,ex.Message);}}
        }
    }
    [STAThread] public static void Main(){Dpi.Enable();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Studio());}
}
