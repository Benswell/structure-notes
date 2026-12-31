using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

public partial class Studio : DeskWindow {
    readonly Lesson[] lessons=Lesson.Load();
    readonly Dictionary<string,Session> sessions=new Dictionary<string,Session>();
    public Session State {get;private set;}
    readonly Color paper=Look.Page;
    readonly Font ui=new Font("Microsoft YaHei UI",10.5f), mono=new Font("Consolas",11);
    readonly ListBox chapters=new ListBox();
    readonly Label status=new Label();
    readonly Button readMode=new StudioButton(),labMode=new StudioButton(),guideMode=new StudioButton();
    readonly Panel content=new Panel(),lessonPage=new Panel(),labPage=new Panel();
    readonly RichTextBox article=new RichTextBox();
    readonly RichTextBox function=CodeBox(),calls=CodeBox(),trace=CodeBox();
    readonly ValueStepper input=new ValueStepper();
    readonly Button[] languageButtons=new Button[4];
    readonly ComboBox ops=new FilterPicker{MenuIcon=Glyph.Code};
    int language;
    readonly ToolStrip actions=new ToolStrip(),tools=new ToolStrip();
    readonly TabControl details=new TabControl();
    readonly Panel viewport=new Panel();
    readonly LabCanvas board=new LabCanvas();
    readonly ToolStripLabel zoomLabel=new ToolStripLabel();
    bool tutorial,updating,answer;
    static RichTextBox CodeBox(){return new RichTextBox{Dock=DockStyle.Fill,ReadOnly=true,WordWrap=false,DetectUrls=false,BorderStyle=BorderStyle.None,BackColor=Look.Card,ForeColor=Look.Ink};}
    readonly Label listTitle=LabelText("",9.5f,true,Look.Muted);
    readonly TableLayoutPanel main=Grid(2,1),picks=Grid(6,1);
    readonly Panel sideList=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
    ScrollPane chapterList;
    Reading lastLesson;
    public Studio(){
        Text="结构手记 · 数据结构实验室";Font=ui;ForeColor=Look.Ink;BackColor=paper;StartPosition=FormStartPosition.CenterScreen;
        Size=new Size(1220,820);MinimumSize=new Size(880,600);
        var screen=Screen.PrimaryScreen.WorkingArea;Size=new Size(Math.Min(Width,screen.Width),Math.Min(Height,screen.Height));
        var shell=Grid(1,2);shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,220));shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Controls.Add(shell);
        FindLesson=()=>{if(activeReplay==null)ToggleSearch();};
        var sidebar=Grid(4,1);sidebar.BackColor=Look.Side;sidebar.Padding=new Padding(12,15,12,12);
        Rows(sidebar,54,56,-1,42);
        sidebar.SizeChanged+=delegate{
            bool compact=sidebar.Height<650;
            sidebar.RowStyles[0].Height=compact?45:54;
            for(int j=0;j<Math.Min(5,picks.RowCount-1)&&j<picks.RowStyles.Count;j++)picks.RowStyles[j].Height=compact?38:47;
        };shell.Controls.Add(sidebar,0,0);
        var libraryMode=new StudioButton();
        Button[] nav={guideMode,readMode,labMode,libraryMode};
        for(int i=0;i<nav.Length;i++){
            var btn=(StudioButton)nav[i];
            btn.Text=new[]{"上手指南","课程讲义","交互实验","实例库"}[i];
            btn.Icon=new[]{Glyph.Compass,Glyph.Book,Glyph.Lab,Glyph.Play}[i];btn.Navigation=true;
            btn.TabStyle=true;
            Look.Button(btn,false);
        }
        SetNavigation(nav);
        guideMode.Click+=delegate{OpenStartGuide();};
        readMode.Click+=delegate{SwitchMode(true);};
        labMode.Click+=delegate{SwitchMode(false);};
        libraryMode.Click+=delegate{OpenLibrary();};
        sideHead.Dock=DockStyle.Fill;sideHead.Margin=new Padding(1,4,1,3);
        sidebar.Controls.Add(sideHead,0,1);sideHead.Controls.Add(listTitle);
        sideHead.Paint+=delegate(object o,PaintEventArgs e){
            using(var pen=new Pen(Look.Rule))e.Graphics.DrawLine(pen,6,10,sideHead.Width-6,10);
        };
        listTitle.Padding=new Padding(10,16,0,0);
        chapterPick.DropDownStyle=ComboBoxStyle.DropDownList;chapterPick.Dock=DockStyle.Bottom;
        chapterPick.ItemHeight=23;sideHead.Controls.Add(chapterPick);chapterPick.BringToFront();
        var names=Handbook.Chapters.Select((n,i)=>(i==0?n:"第"+"一二三四五六七八"[i-1]+"章  "+n)).ToArray();chapterPick.Items.AddRange(names);
        var byChapter=book.ToLookup(x=>x.Chapter,x=>x.Page);
        chapterPick.PageRanges=Enumerable.Range(0,names.Length).Select(i=>{
            var pages=byChapter[i];
            if(!pages.Any())return "";
            return "P"+pages.First()+(pages.First()==pages.Last()?"":"–"+pages.Last());
        }).ToArray();
        chapterPick.SelectedIndexChanged+=(o,e)=>{if(tutorial&&!loadingNav)ShowReadingIndex(null);};
        chapters.Dock=DockStyle.Fill;chapters.BorderStyle=BorderStyle.None;chapters.BackColor=Look.Side;chapters.ForeColor=Look.Ink;
        chapters.DrawMode=DrawMode.OwnerDrawFixed;chapters.ItemHeight=38;chapters.DrawItem+=DrawChapter;
        chapters.AccessibleName="章节目录";
        chapterList=new ScrollPane(chapters);sideList.Controls.Add(chapterList);sidebar.Controls.Add(sideList,0,2);
        Rows(picks,47,47,47,47,47,-1);sideList.Controls.Add(picks);
        int k=0;
        foreach(int p in new[]{12,21,63,74,94}){
            int target=p;
            var link=new StudioButton{Navigation=true,Hint="P"+p,Dock=DockStyle.Fill,Text=book.First(r=>r.Page==target).Title,
                Icon=new[]{Glyph.List,Glyph.Stack,Glyph.Graph,Glyph.Search,Glyph.Code}[k],Margin=new Padding(1,1,1,2)};
            Look.Button(link,false);link.Click+=delegate{GoPage(target);};picks.Controls.Add(link,0,k++);
        }
        var planner=new StudioButton{Text="复习计划",Icon=Glyph.Calendar,Hint="Ctrl+K",Navigation=true,Dock=DockStyle.Fill,
            AccessibleName="复习计划 Ctrl+K",Margin=new Padding(1,2,1,5)};
        Look.Button(planner,true);planner.Font=Look.Ui(10.5f,FontStyle.Bold);planner.Click+=delegate{OpenPlanner();};
        sidebar.Controls.Add(planner,0,0);
        var keys=new StudioButton{Text="键盘快捷键",Icon=Glyph.Keys,Hint="F1",Navigation=true,Dock=DockStyle.Fill};
        Look.Button(keys,false);keys.Click+=delegate{ShowShortcuts();};sidebar.Controls.Add(keys,0,3);
        main.Padding=new Padding(28,20,28,24);Rows(main,108,-1);shell.Controls.Add(main,1,0);
        main.SizeChanged+=delegate{main.Padding=main.Height<625?new Padding(18,8,18,8):new Padding(28,20,28,24);};
        main.Controls.Add(hero,0,0);content.Dock=DockStyle.Fill;main.Controls.Add(content,0,1);content.Controls.Add(labPage);content.Controls.Add(lessonPage);
        labPage.Dock=lessonPage.Dock=DockStyle.Fill;
        BuildLab();BuildTutorial();BuildGuide();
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
        language=Math.Max(0,Math.Min(3,prefs.Language));examMode=prefs.ExamMode;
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
            prefs.Lesson=State.lesson.id;prefs.Language=language;prefs.ExamMode=examMode;
            if(!showGuide||!OnStartGuide||readerTab!=0){
                prefs.Page=reading==null?-1:reading.Page;
                prefs.Tutorial=tutorial;prefs.ReaderTab=readerTab;
            }
            prefs.GuideSeen=true;
            prefs.CourseLanguage=courseLanguage;prefs.CourseSpeed=courseSpeed;
            prefs.Zoom=full==null?board.PreferredZoom:windowZoom;
            prefs.Save();
        };
    }
    static TableLayoutPanel Grid(int rows,int cols){return new TableLayoutPanel{RowCount=rows,ColumnCount=cols,Dock=DockStyle.Fill,Margin=Padding.Empty,Padding=Padding.Empty};}
    static void Rows(TableLayoutPanel grid,params int[] heights){foreach(int h in heights)grid.RowStyles.Add(new RowStyle(h<0?SizeType.Percent:SizeType.Absolute,h<0?100:h));}
    static Label LabelText(string text,float size,bool bold,Color color){return new Label{Text=text,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,ForeColor=color,Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular)};}
    void DrawChapter(object sender,DrawItemEventArgs e){
        if(e.Index<0||e.Index>=chapters.Items.Count)return;
        var r=e.Bounds;var g=e.Graphics;bool on=e.Index==chapters.SelectedIndex;
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using(var b=new SolidBrush(Look.Side))g.FillRectangle(b,r);
        if(on){
            Symbols.Box(g,new Rectangle(r.X+1,r.Y+2,r.Width-3,r.Height-4),Look.Pale,13,Color.Transparent);
            Symbols.Box(g,new Rectangle(r.X+1,r.Y+10,3,r.Height-20),Look.Accent,3,Color.Transparent);
        }
        if(!tutorial)NavGlyph.Draw(g,e.Index,r.X+12,r.Y+(r.Height-15)/2,on?Look.Accent:Look.Muted);
        else {
            var entry=chapters.Items[e.Index] as Reading;
            if(entry==null)return;
            Symbols.Text(g,"P"+entry.Page,mono,new Rectangle(r.X+10,r.Y,38,r.Height),on?Look.Accent:Look.Faint);
        }
        int x=tutorial?48:40;
        Symbols.Text(g,chapters.Items[e.Index].ToString(),ui,new Rectangle(r.X+x,r.Y,r.Width-x-4,r.Height),on?Look.Accent:Look.Body);
    }
    static void SetupStrip(ToolStrip t){t.GripStyle=ToolStripGripStyle.Hidden;t.Dock=DockStyle.Fill;t.BackColor=Look.Card;t.ForeColor=Look.Ink;t.Renderer=new DeskRenderer();t.Font=new Font("Microsoft YaHei UI",9.5f);t.Margin=Padding.Empty;}
    static ToolStripButton Tool(ToolStrip t,string text,Action action,bool enabled=true){
        var b=new ToolStripButton(text){DisplayStyle=ToolStripItemDisplayStyle.Text,Enabled=enabled,Margin=new Padding(2,4,2,4),Padding=new Padding(4,0,4,0)};b.Click+=(o,e)=>action();t.Items.Add(b);return b;
    }
    void BuildLab(){
        dashboard.RowStyles.Add(new RowStyle(SizeType.Percent,52));
        dashboard.RowStyles.Add(new RowStyle(SizeType.Absolute,50));
        dashboard.RowStyles.Add(new RowStyle(SizeType.Percent,48));labPage.Controls.Add(dashboard);
        dashboard.SizeChanged+=delegate{LayoutDashboard();};
        var layout=Grid(4,1);Rows(layout,38,-1,42,32);dashboard.Controls.Add(Surface.Wrap(layout,new Padding(10,6,10,8)),0,0);
        canvasLayout=layout;SetupStrip(tools);tools.AccessibleName="画布工具";linkTool=Tool(tools,"连线",()=>SetMove(false));moveTool=Tool(tools,"移动",()=>SetMove(true));fullTool=Tool(tools,"全屏  F11",ToggleFull);tools.Items.Add(new ToolStripSeparator());
        Tool(tools,"−",()=>ScaleBoard(-.25f));tools.Items.Add(zoomLabel);Tool(tools,"＋",()=>ScaleBoard(.25f));Tool(tools,"居中",()=>{board.CenterView();board.Zoom=1;ScaleBoard(0);});
        Tool(tools,"重置本节",ResetLesson).ToolTipText="重置本节，可用 Ctrl+Z 恢复";
        Tool(tools,"重做",()=>MoveHistory(1));Tool(tools,"撤销",()=>MoveHistory(-1));
        // Keep history actions together on the right, separate from drawing modes.
        foreach(var item in tools.Items.OfType<ToolStripButton>().Where(b=>b.Text=="重置本节"||b.Text=="重做"||b.Text=="撤销"))
            item.Alignment=ToolStripItemAlignment.Right;
        layout.Controls.Add(tools,0,0);
        viewport.Dock=DockStyle.Fill;viewport.AutoScroll=false;viewport.BackColor=Look.Card;board.Dock=DockStyle.Fill;viewport.Controls.Add(board);viewport.SizeChanged+=(o,e)=>{if(board.Data!=null && !resizing){resizing=true;try{board.LayoutCells();board.FitViewport(viewport.ClientSize,false);UpdateZoomLabel();}finally{resizing=false;}}};layout.Controls.Add(viewport,0,1);
        board.MouseUp+=(sender,e)=>{if(e.Button==MouseButtons.Right)SetMove(!board.Moving);};board.DeleteSelection=RemoveSelection;board.Drop=OnDrop;board.Preview=OnPreview;board.Pick=()=>{
            if(actionSelection!=ActionSelection)UpdateActions();
            UpdateStatus();
            if(examMode&&State.lesson.id=="array")ShowCurrentExam();
        };
        SetupStrip(actions);layout.Controls.Add(actions,0,2);
        input.Font=ui;
        input.ValueChanged+=delegate{
            if(examMode&&State!=null&&State.lesson.id=="array"&&board.HasNode)ShowCurrentExam();
        };
        var editorSize=new Size(96,28);
        valueHost=new ToolStripControlHost(input){AutoSize=false,Size=editorSize};
        valueLabel=actions.Items.Add("数值");actions.Items.Add(valueHost);
        status.Padding=new Padding(10,0,0,0);status.BackColor=Look.Card;status.Dock=DockStyle.Fill;status.TextAlign=ContentAlignment.MiddleLeft;status.AutoEllipsis=true;status.ForeColor=Look.Muted;layout.Controls.Add(status,0,3);
        var choices=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};dashboard.Controls.Add(choices,0,1);choices.Padding=new Padding(0,7,0,0);
        choices.Margin=Padding.Empty;
        choices.Controls.Add(examButton);
        examButton.Click+=delegate{examMode=true;SyncLanguages();RefreshCode();};
        ops.DropDownWidth=226;
        ops.DropDownStyle=ComboBoxStyle.DropDownList;
        var languages=new FlowLayoutPanel{AutoSize=true,WrapContents=false,BackColor=Look.Page,Margin=new Padding(0,1,11,0),Padding=new Padding(2,1,2,1)};
        foreach(var name in new[]{"C","C++","Java","Python"}){
            int index=languages.Controls.Count;var b=new StudioButton{Text=name,Width=name=="Python"?62:46,Margin=new Padding(1,0,1,0),AccessibleName="切换到 "+name};
            languageButtons[index]=b;Look.Button(b,index==0);b.Padding=Padding.Empty;b.Width=name=="Python"?66:(name=="C"?34:52);b.Height=29;b.Click+=(o,e)=>{examMode=false;language=index;SyncLanguages();RefreshCode();};
            languages.Controls.Add(b);
        }
        choices.Controls.Add(languages);ops.AccessibleName="函数实现";ops.Width=155;ops.ItemHeight=23;ops.Margin=new Padding(0,3,10,0);choices.Controls.Add(ops);
        Look.Button(exportButton,false);choices.Controls.Add(exportButton);
        exportButton.Click+=delegate{if(examMode)CopyExam();else Export();};
        ops.SelectedIndexChanged+=(o,e)=>{
            if(updating||State==null||ops.SelectedIndex<0)return;
            if(examMode)ShowExam(ExamCode.For(State,State.lesson.ops[ops.SelectedIndex].name));
            else DisplayFunction();
        };
        var host=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
        dashboard.Controls.Add(host,0,2);
        host.Controls.Add(columns);host.Controls.Add(examPane);BuildExamPanels();
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        var left=Grid(2,1);Rows(left,41,-1);
        left.Controls.Add(LabelText("函数实现",11,true,Look.Ink),0,0);left.Controls.Add(new ScrollPane(function),0,1);
        var leftCard=Surface.Wrap(left,new Padding(16,7,14,10));leftCard.Margin=new Padding(0,0,5,0);columns.Controls.Add(leftCard,0,0);
        var right=Grid(2,1);Rows(right,41,-1);
        var modes=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,BackColor=Look.Card};
        right.Controls.Add(modes,0,0);
        foreach(var item in new[]{new{Title="本步展开",Box=trace},new{Title="调用记录",Box=calls}}){
            int idx=details.TabPages.Count;var page=new TabPage(item.Title);details.TabPages.Add(page);
            var chip=new StudioButton{Text=item.Title,AutoSize=true};Look.Button(chip,idx==0);chip.Margin=new Padding(1,0,5,3);
            chip.Click+=(o,e)=>details.SelectedIndex=idx;modes.Controls.Add(chip);
        }
        var codeHost=new Panel{Dock=DockStyle.Fill,BackColor=Look.Card};var callsPane=new ScrollPane(calls);var tracePane=new ScrollPane(trace);codeHost.Controls.Add(callsPane);codeHost.Controls.Add(tracePane);tracePane.BringToFront();right.Controls.Add(codeHost,0,1);
        details.SelectedIndex=0;details.SelectedIndexChanged+=(o,e)=>{
            (details.SelectedIndex==0?tracePane:callsPane).BringToFront();
            for(int i=0;i<modes.Controls.Count;i++)Look.Button((Button)modes.Controls[i],i==details.SelectedIndex);
        };
        var rightCard=Surface.Wrap(right,new Padding(14,7,12,10));rightCard.Margin=new Padding(5,0,0,0);columns.Controls.Add(rightCard,1,0);
        function.Font=calls.Font=trace.Font=mono;foreach(var box in new[]{function,trace,calls})box.TextChanged+=(o,e)=>CodeTint.Apply((RichTextBox)o);
    }
    void RefreshView(){
        if(State==null)return;
        if(State.lesson.id=="list"||State.lesson.id=="graph"){
            int bound=State.lesson.id=="list"?State.m.Nodes.Count:State.m.vertices;
            if(State.selected<0||State.selected>=bound||State.m.Removed.Contains(State.selected))State.selected=Enumerable.Range(0,bound).Where(n=>!State.m.Removed.Contains(n)).DefaultIfEmpty(-1).First();
        }
        Look.Button(readMode,tutorial&&!OnStartGuide);Look.Button(labMode,!tutorial);Look.Button(guideMode,OnStartGuide);
        bool home=OnStartGuide;
        if(tutorial&&!home)lastLesson=reading;
        chapterPick.Visible=tutorial&&!home;
        listTitle.Visible=!tutorial||home;listTitle.Text=home?"推荐讲义":"实验目录";
        chapterList.Visible=!home;picks.Visible=home;
        hero.Section=home?"上手指南     /     单向链表":tutorial?"课程讲义     /     "+Handbook.Chapters[reading.Chapter]+"     /     P"+reading.Page:"交互实验     /     "+State.lesson.group;
        hero.Heading=home?"改写指针，B 还在吗？":tutorial?reading.Title:State.lesson.title;
        hero.Intro=home?"":tutorial?"":State.lesson.desc;
        main.RowStyles[0].Height=home?87:tutorial?73:106;
        readerAction.Visible=home;
        hero.Kind=tutorial?reading.Lab:State.lesson.id;UpdatePractice();
        lessonPage.Visible=tutorial&&!home;labPage.Visible=!tutorial;welcome.Visible=home;
        if(home){
            welcome.BringToFront();ShowDemo(false);EnsureMap();
            changingTask=true;taskPick.Items.Clear();tasksFor=null;changingTask=false;
            readerAction.Text=sessions["list"].pos==0?"开始链表练习   →":"继续链表练习   →";
            return;
        }
        if(tutorial){lessonPage.BringToFront();RenderTutorial();return;}
        labPage.BringToFront();LayoutDashboard();board.ShowSession(State,viewport.ClientSize);UpdateZoomLabel();RefreshCode();UpdateActions();SetMove(board.Moving);
        tools.Items.OfType<ToolStripButton>().First(b=>b.Text=="撤销").Enabled=State.pos>0||State.PreviousReset!=null;
        tools.Items.OfType<ToolStripButton>().First(b=>b.Text=="重做").Enabled=State.pos<State.actions.Count||State.NextReset!=null;
    }
    void ScaleBoard(float delta){board.Zoom=Math.Min(2.5f,Math.Max(.5f,board.Zoom+delta));board.LayoutCells();board.FitViewport(viewport.ClientSize,false);UpdateZoomLabel();}
    void ResetLesson(){
        board.CancelGesture();
        UseSession(State.ResetWithHistory());
        status.Text="已重置本节    ·    按 Ctrl+Z 恢复重置前的画布";
    }
    void UseSession(Session target){
        board.Deselect();
        State=sessions[target.lesson.id]=target;
        board.ResetDrag();RefreshView();board.Focus();
    }
    void MoveHistory(int d){
        if(d<0&&State.pos==0&&State.PreviousReset!=null){UseSession(State.PreviousReset);return;}
        if(d>0&&State.NextReset!=null&&State.pos==State.ResetAt){UseSession(State.NextReset);return;}
        int n=State.NextHistoryPosition(d);if(n==State.pos)return;
        board.BeforeEdit();board.Deselect();State.pos=n;State.Replay();State.selected=0;RefreshView();board.AfterEdit();
    }
    void SyncLanguages(){
        examPane.Visible=examMode;columns.Visible=!examMode;LayoutDashboard();
        Look.Button(examButton,examMode);examButton.Height=29;
        exportButton.Text=examMode?"复制参考代码":"导出源码";
        exportButton.AccessibleName=exportButton.Text;
        ops.AccessibleName=examMode?"选择考研算法":"函数实现";
        for(int i=0;i<4;i++){
            var b=languageButtons[i];Look.Button(b,!examMode&&i==language);
            b.Padding=Padding.Empty;b.Height=29;
            if(examMode||i!=language){b.BackColor=Look.Page;b.ForeColor=Look.Muted;}
        }
    }
    void DisplayFunction(){if(ops.SelectedIndex>=0)function.Text=State.lesson.ops[ops.SelectedIndex].code[language];}
    void RefreshCode(){
        if(State==null)return;
        var spec=State.lesson;
        if(menuLesson!=spec||menuExam!=examMode){
            menuLesson=spec;menuExam=examMode;
            updating=true;ops.BeginUpdate();
            try{
                ops.Items.Clear();
                ops.Items.AddRange(spec.ops.Select(o=>(object)(examMode?ExamLabel(spec,o):o.name)).ToArray());
            }finally{ops.EndUpdate();updating=false;}
        }
        if(examMode){ShowCurrentExam();return;}
        SelectOperation(State.Last.name);DisplayFunction();
        calls.Text=State.Calls(language);calls.SelectionStart=calls.TextLength;calls.ScrollToCaret();
        string expanded=State.LastCall(language)+"\n"+State.Expanded(language);
        if(State.lesson.id=="list"&&State.pos>0&&State.m.Nodes.Count>State.m.Removed.Count){
            bool loop;
            var path=State.Reachable(out loop);
            var remaining=State.m.Nodes.Where((node,i)=>!State.m.Removed.Contains(i)&&!path.Contains(node)).ToList();
            string result=remaining.Count==0?loop?"沿 next 走会回到已访问的节点。":"从 head 能访问所有剩余节点。":
                remaining.Count>4?"有 "+remaining.Count+" 个节点从 head 走不到。":
                "从 head 走不到 "+string.Join("、",remaining.Select(n=>n.Name))+"，节点还在。";
            expanded+="\n"+(language==3?"# ":"// ")+result;
        }
        trace.Text=expanded;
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
        if(id=="array"&&board.HasNode){
            int k=State.selected;
            status.Text="第 "+(k+1)+" 位    ·    下标 ["+k+"]    ·    值 "+State.m.values[k]+
                (board.Moving?"    ·    拖动整组平移":State.m.count>=32?"    ·    表已满，可删除元素":"    ·    插入位置在此元素之前");
            return;
        }
        if(board.HasNode){status.Text="已选下标 ["+State.selected+"]    ·    Backspace 删除元素";return;}
        if(board.Moving){
            status.Text=((id=="graph"||id=="list"||id=="heap"||id=="bst")?"拖动节点调整布局，拖动空白处平移画布":"拖动整组平移，元素顺序保持不变")+"    ·    "+State.Summary();return;
        }
        status.Text=State.Summary()+(id=="list"?"　｜　拖动 next 圆点到目标节点":id=="array"?"　｜　拖格子交换，单击选择插入位置":id=="graph"?"　｜　拖到另一顶点以添加或移除边":"");
    }
    void Execute(string name,params int[] args){board.BeforeEdit();board.Deselect();State.Act(name,args);RefreshView();board.AfterEdit();}
    void InsertSuccessor(int parent){
        board.BeforeEdit();board.Deselect();
        State.ActPair(new Command("makeNode",input.Value),new Command("insertAfter",parent,State.m.Nodes.Count));
        RefreshView();board.AfterEdit();
    }
    void AddTreeChild(int parent,int side){
        int key=input.Value;
        if(!State.m.CanAddChild(parent,side,key)){
            status.Text="值 "+key+" 不适合所选位置。沿根节点比较：较小走左边，相等或较大走右边。";return;
        }
        Execute("addChild",parent,side,key);
    }
    int ActionSelection {get{return (State.lesson.id=="bst"||State.lesson.id=="array")&&!board.HasNode?-1:State.selected;}}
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
            Tool(actions,"插入后继",()=>InsertSuccessor(i),m.Nodes.Count<32);
            Tool(actions,"断开 next",()=>Execute("connect",i,-1),m.Nodes[i].next!=null);
            Tool(actions,"跳过后继",()=>Execute("skipNext",i),m.Nodes[i].next!=null);
            Tool(actions,"设为表头",()=>Execute("setHead",i));bool cycle;State.Reachable(out cycle);
            Tool(actions,"反转",()=>Execute("reverseList"),!cycle);break;
        case "array":
            Tool(actions,"追加",()=>Execute("appendValue",v()),room);
            bool selected=board.HasNode&&i>=0&&i<m.count;
            Tool(actions,"在此插入",()=>Execute("insertAt",i,v()),room&&selected);
            Tool(actions,"删除所选",()=>{State.selected=Math.Max(0,i-1);Execute("eraseAt",i);},selected);
            if(State.pos>0&&(State.Last.name=="insertAt"||State.Last.name=="appendValue"||State.Last.name=="eraseAt")){
                var review=Tool(actions,"分步回看",ReviewShifts);
                review.BackColor=Look.Pale;review.ForeColor=Look.Accent;
                review.ToolTipText="回看上一次插入或删除的每次赋值";
            }
            break;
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
        var c=Gesture(a,b);int n=0;SelectOperation(c.name);
        if(examMode){
            var preview=ExamCode.Preview(State,c);
            ShowExam(preview);status.Text="松开后执行    "+preview.Call+"    ·    Esc 取消";
            return;
        }
        DisplayFunction();
        trace.Text=(language==3?"# ":"// ")+"松开后执行\n"+State.Call(c,language,ref n);
        if(State.lesson.id=="list")trace.AppendText("\n\n"+Model.Name(a)+(language<2?"->":".")+"next = "+Model.Name(b)+(language==3?"":";"));
        if(full!=null)status.Text="松开后执行   "+State.Call(c,language,ref n);details.SelectedIndex=0;
    }
    void OnDrop(int a,int b){var c=Gesture(a,b);details.SelectedIndex=0;Execute(c.name,c.args);if(c.name=="connect"&&a==0&&b==2)status.Text="已连接 A → C     ·     "+State.Summary()+(examMode?"     ·     查看右下角解析":"     ·     查看本步展开");
        if(full!=null){int made=0;status.Text=State.Call(c,language,ref made)+"     |     "+State.Summary();}}
    void Export(){
        using(var dialog=new SaveFileDialog{Filter=new[]{"C 源码|*.c","C++ 源码|*.cpp","Java 源码|*.java","Python 源码|*.py"}[language],FileName=language==2?"Main.java":State.lesson.id+new[]{".c",".cpp",".java",".py"}[language]}){
            if(dialog.ShowDialog(this)==DialogResult.OK){try{File.WriteAllText(dialog.FileName,State.ProgramText(language),new UTF8Encoding(false));status.Text="已导出 "+dialog.FileName;}catch(IOException ex){MessageBox.Show(this,ex.Message);}}
        }
    }
    [STAThread] public static void Main(){Dpi.Enable();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Studio());}
}
