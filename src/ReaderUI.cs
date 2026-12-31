using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

public partial class Studio {
    readonly BookHeader hero=new BookHeader();
    readonly Panel sideHead=new Panel();
    readonly FilterPicker chapterPick=new FilterPicker{AccessibleName="课程章节",MenuIcon=Glyph.Book};
    readonly List<Reading> book=Handbook.Load();
    readonly Button[] readerButtons={new StudioButton(),new StudioButton(),new StudioButton()};
    readonly Dictionary<string,Exercise> tasks=Exercise.Load();
    readonly ComboBox taskPick=new FilterPicker{AccessibleName="选择例题",MenuIcon=Glyph.Code},samplePick=new FilterPicker{AccessibleName="样例输入",MenuIcon=Glyph.Play};
    readonly FlowLayoutPanel problemBar=new FlowLayoutPanel();
    readonly LinkLabel original=new LinkLabel();
    readonly Button replay=new StudioButton();
    Reading tasksFor;bool changingTask;
    readonly Button labAction=new StudioButton(),runDemo=new StudioButton(),checkAnswer=new StudioButton();
    readonly Panel footer=new Panel();
    readonly Font smallHeading=Look.Ui(10,FontStyle.Bold),numeric=Look.Mono(12,FontStyle.Regular);
    readonly Font spacer=Look.Ui(6,FontStyle.Regular);
    readonly Label pageNumber=new Label();
    ExampleEntry related;
    readonly Font bodyFont=new Font("Microsoft YaHei UI",11),sectionFont=new Font("Microsoft YaHei UI",13,FontStyle.Bold);
    Reading reading;
    int readerTab;
    bool loadingNav,resizing;
    TableLayoutPanel canvasLayout;
    ToolStripButton linkTool,moveTool,fullTool;
    Form full;
    float windowZoom;
    Font fullFont;
    readonly StudioButton videoLink=new StudioButton{Icon=Glyph.Film};
    void UpdateZoomLabel(){zoomLabel.Text=(board.Zoom*100).ToString("0")+"%";}
    Reading ReadingForLab(){return book.FirstOrDefault(x=>x.Lab==State.lesson.id)??book[0];}
    bool OnStartGuide {get{return tutorial&&reading!=null&&reading.Page==1;}}
    void OpenStartGuide(){
        var guide=book.FirstOrDefault(page=>page.Page==1);
        if(guide==null)return;
        tutorial=true;answer=false;readerTab=0;
        NavigateToReading(guide);
    }
    void NavigateToReading(Reading target){
        loadingNav=true;chapterPick.SelectedIndex=target.Chapter;loadingNav=false;
        ShowReadingIndex(target);
    }
    void SwitchMode(bool read){
        if(read&&OnStartGuide){NavigateToReading(lastLesson??book.First(x=>x.Page>1));return;}
        if(tutorial==read)return;
        tutorial=read;answer=false;readerTab=0;
        if(read){
            NavigateToReading(reading!=null&&reading.Page>1&&(reading.Lab==State.lesson.id||reading.Lab=="")?reading:ReadingForLab());return;
        }
        if(reading!=null && reading.Lab!="")State=sessions[reading.Lab];
        loadingNav=true;chapters.Items.Clear();chapters.Items.AddRange(lessons);chapters.SelectedItem=State.lesson;loadingNav=false;
        board.ResetDrag();RefreshView();
    }
    void ShowReadingIndex(Reading chosen){
        var pages=book.Where(x=>x.Chapter==chapterPick.SelectedIndex).ToArray();if(pages.Length==0)return;
        reading=chosen??pages[0];answer=false;readerTab=0;loadingNav=true;
        chapters.BeginUpdate();chapters.Items.Clear();chapters.Items.AddRange(pages);chapters.SelectedItem=reading;chapters.EndUpdate();loadingNav=false;RefreshView();
    }
    void BuildTutorial(){
        var layout=Grid(4,1);Rows(layout,50,0,-1,53);lessonPage.Controls.Add(layout);
        var top=Grid(1,2);Rows(top,50);top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,155));
        var nav=new FlowLayoutPanel{Dock=DockStyle.Fill,BackColor=paper,Margin=Padding.Empty,WrapContents=false};
        for(int i=0;i<3;i++){int index=i;var b=readerButtons[i];b.Text=new[]{"讲义","例题练习","题解与答案"}[i];b.AutoSize=true;Look.Button(b,false);b.Margin=new Padding(0,2,7,0);
            b.Click+=(o,e)=>{readerTab=index;answer=false;RenderTutorial();};nav.Controls.Add(b);}
        top.Controls.Add(nav,0,0);layout.Controls.Add(top,0,0);
        var sheet=new Panel{Dock=DockStyle.Fill,Padding=new Padding(29,22,29,14),BackColor=Look.Card};layout.Controls.Add(Surface.Wrap(sheet,new Padding(6)),0,2);
        videoLink.Dock=DockStyle.Fill;videoLink.Margin=new Padding(0,2,2,14);Look.Button(videoLink,false);
        videoLink.BackColor=Look.Page;videoLink.ForeColor=Look.Muted;
        videoLink.Click+=(o,e)=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(reading.Url){UseShellExecute=true});}
            catch(System.ComponentModel.Win32Exception ex){MessageBox.Show(this,ex.Message+"\\n"+reading.Url);}};
        top.Controls.Add(videoLink,1,0);
        problemBar.Dock=DockStyle.Fill;problemBar.WrapContents=false;taskPick.DropDownStyle=samplePick.DropDownStyle=ComboBoxStyle.DropDownList;
        problemBar.Margin=Padding.Empty;taskPick.Width=216;samplePick.Width=90;taskPick.ItemHeight=samplePick.ItemHeight=23;problemBar.Controls.Add(taskPick);problemBar.Controls.Add(samplePick);
        replay.Text="播放推演";replay.AutoSize=true;Look.Primary(replay);problemBar.Controls.Add(replay);
        original.Text="洛谷原题 ↗";original.LinkBehavior=LinkBehavior.HoverUnderline;original.AutoSize=true;original.LinkColor=Look.Accent;original.Margin=new Padding(7,7,1,1);problemBar.Controls.Add(original);
        layout.Controls.Add(problemBar,0,1);
        taskPick.SelectedIndexChanged+=(o,e)=>{if(!changingTask){changingTask=true;FillSamples();changingTask=false;answer=false;RenderTutorial();}};
        samplePick.SelectedIndexChanged+=(o,e)=>{if(!changingTask){answer=false;RenderTutorial();}};
        replay.Click+=(o,e)=>{var t=(Exercise)taskPick.SelectedItem;if(t!=null)OpenReplay(t,samplePick.SelectedIndex);};
        original.LinkClicked+=(o,e)=>{var t=(Exercise)taskPick.SelectedItem;if(t!=null){try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(t.Url){UseShellExecute=true});}catch(System.ComponentModel.Win32Exception ex){MessageBox.Show(this,ex.Message+"\\n"+t.Url);}}};
        article.Dock=DockStyle.Fill;article.BorderStyle=BorderStyle.None;article.ReadOnly=true;article.BackColor=Look.Card;article.ForeColor=Look.Ink;article.DetectUrls=false;sheet.Controls.Add(new ScrollPane(article));
        footer.Dock=DockStyle.Fill;footer.Margin=Padding.Empty;layout.Controls.Add(footer,0,3);
        var left=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(0,10,0,0),WrapContents=false};
        footer.Controls.Add(left);
        foreach(var b in new[]{labAction,runDemo,checkAnswer}){
            b.AutoSize=true;b.Margin=new Padding(0,3,8,0);
            Look.Button(b,true);left.Controls.Add(b);
        }
        Look.Primary(labAction);labAction.Text="进入实验   →";
        labAction.Click+=delegate{SwitchMode(false);};
        runDemo.AutoSize=false;
        left.SizeChanged+=delegate{FitDemoButton();};
        runDemo.Click+=delegate{if(related!=null)PlaySample(related);};
        checkAnswer.Click+=delegate{answer=!answer;RenderTutorial();};
        var nextPrev=Grid(1,3);nextPrev.Dock=DockStyle.Right;nextPrev.Width=255;
        nextPrev.Padding=new Padding(0,10,0,0);
        foreach(int size in new[]{82,91,82})nextPrev.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,size));
        footer.Controls.Add(nextPrev);
        foreach(int delta in new[]{-1,1}){
            int d=delta;
            var b=new StudioButton{Text=d<0?"上一节":"下一节",Tag=d,Dock=DockStyle.Fill,Margin=new Padding(3,3,0,6)};
            Look.Button(b,false);nextPrev.Controls.Add(b,d<0?0:2,0);
            b.Click+=delegate{int n=book.IndexOf(reading)+d;if(n>=0&&n<book.Count)NavigateToReading(book[n]);};
        }
        pageNumber.Dock=DockStyle.Fill;pageNumber.ForeColor=Look.Accent;pageNumber.TextAlign=ContentAlignment.MiddleCenter;
        nextPrev.Controls.Add(pageNumber,1,0);
    }
    void Append(string text,Font font,Color ink){
        article.SelectionStart=article.TextLength;
        article.SelectionFont=font;article.SelectionColor=ink;article.AppendText(text);
    }
    void Block(string heading,string text,int number=0,bool sample=false){
        if(article.TextLength>0)Append("\n\n",spacer,Look.Body);
        if(number>0)Append(number.ToString("00")+"    ",smallHeading,Look.Accent);
        Append(heading+"\n",sectionFont,Look.Ink);
        Append("\n",spacer,Look.Body);
        Append(text,sample?numeric:bodyFont,sample?Look.Accent:Look.Body);
    }
    void FillSamples(){
        samplePick.Items.Clear();var t=taskPick.SelectedItem as Exercise;if(t!=null){for(int i=0;i<t.Cases.Length;i++)samplePick.Items.Add("样例 "+(i+1));samplePick.SelectedIndex=0;}
    }
    void FitDemoButton(){
        if(related==null||runDemo.Parent==null)return;
        int free=runDemo.Parent.ClientSize.Width-(reading.Lab!=""?labAction.Width+8:0)-12;
        runDemo.Text="播放「"+related.Title+"」";
        int needed=TextRenderer.MeasureText(runDemo.Text,runDemo.Font).Width+26;
        if(needed>free){runDemo.Text="播放本节实例";needed=121;}
        runDemo.Width=needed;
    }
    void RenderTutorial(){
        if(OnStartGuide)return;
        for(int i=0;i<3;i++)Look.Button(readerButtons[i],readerTab==i);
        if(tasksFor!=reading){
            changingTask=true;taskPick.Items.Clear();
            // Prefer any built-in problem actually mentioned in this lesson.
            var cited=System.Text.RegularExpressions.Regex.Matches(string.Join(" ",reading.Notes),@"P\d{4,}")
                .Cast<System.Text.RegularExpressions.Match>().Select(m=>m.Value).Where(tasks.ContainsKey);
            foreach(var id in cited.Concat(Exercise.Choices(reading.Page)).Distinct())taskPick.Items.Add(tasks[id]);
            if(taskPick.Items.Count>0)taskPick.SelectedIndex=0;
            FillSamples();tasksFor=reading;changingTask=false;
        }
        var ex=taskPick.SelectedItem as Exercise;
        videoLink.Text="本节视频   ↗";videoLink.AccessibleName=reading.Title+" 视频 P"+reading.Page;
        labAction.Visible=readerTab==0&&reading.Lab!="";
        related=ExampleCatalog.All.Where(a=>a.Page==reading.Page).OrderBy(a=>a.Id=="search-lower"?0:1).FirstOrDefault();
        runDemo.Visible=readerTab==0&&related!=null;
        FitDemoButton();
        checkAnswer.Visible=readerTab==1;checkAnswer.Text=answer?"收起提示":"查看提示";
        ((TableLayoutPanel)problemBar.Parent).RowStyles[1].Height=readerTab==0?0:48;problemBar.Visible=readerTab!=0;
        bool freeze=article.IsHandleCreated&&article.Visible;
        if(freeze)Redraw.Freeze(article);
        try{
            article.Clear();
            if(readerTab==0){
                Append(reading.Lead,sectionFont,Look.Accent);
                int number=0;string title="";
                foreach(var line in reading.Notes.Skip(2)){
                    if(line.StartsWith("#")){title=line.TrimStart('#');continue;}
                    if(title.Length==0)Append("\n"+line,bodyFont,Look.Body);
                    else Block(title,line,++number);
                    title="";
                }
            }else if(ex!=null&&samplePick.SelectedIndex>=0){
                var sample=ex.Cases[samplePick.SelectedIndex];
                Append(ex.ToString(),sectionFont,Look.Accent);
                if(readerTab==1){
                    Block("题目要求",ex.Brief);
                    Block("样例输入",sample.Input,0,true);
                    Block("先算一遍","把每次操作后的状态写下来，预测最后的输出。可以先看提示，或直接播放推演。");
                    if(answer)Block("解题提示",ex.Why);
                }else{
                    Block("样例输出",sample.Answer,0,true);
                    Block("解题思路",ex.Why);
                    Block("步骤记录",string.Join("\n",sample.Frames.Select((f,i)=>(i+1).ToString("00")+"    "+f.Text)));
                }
            }
            article.Select(readerTab==1&&answer?article.TextLength:0,0);article.ScrollToCaret();
        }finally{if(freeze)Redraw.Thaw(article);}
        int n=book.IndexOf(reading);pageNumber.Text=(n+1)+" / "+book.Count;
        foreach(Button b in pageNumber.Parent.Controls.OfType<Button>().Where(b=>b.Tag is int))b.Enabled=n+(int)b.Tag>=0&&n+(int)b.Tag<book.Count;
    }
    ReplayPlayer activeReplay;
    void OpenReplay(Exercise task,int sampleIndex){
        if(activeReplay!=null)return;
        activeReplay=new ReplayPlayer(task,sampleIndex);SearchSuspended=true;
        activeReplay.CloseRequested=CloseReplay;
        Controls.Add(activeReplay);activeReplay.BringToFront();activeReplay.Focus();
        Deactivate+=PauseReplay;
    }
    void PauseReplay(object sender,EventArgs e){if(activeReplay!=null)activeReplay.Pause();}
    void CloseReplay(){
        if(activeReplay==null)return;
        Deactivate-=PauseReplay;
        var old=activeReplay;activeReplay=null;SearchSuspended=false;Controls.Remove(old);old.Dispose();replay.Focus();
    }
    void SetMove(bool move){
        board.ResetDrag();board.Moving=move;
        string id=State.lesson.id;linkTool.Text=id=="graph"||id=="list"?"连线":id=="array"?"交换":"选择";
        linkTool.Checked=!move;moveTool.Checked=move;
        foreach(var b in new[]{linkTool,moveTool}){b.BackColor=b.Checked?Look.Pale:Look.Card;b.ForeColor=b.Checked?Look.Accent:Look.Ink;}
        board.Cursor=move?Cursors.SizeAll:id=="list"||id=="graph"?Cursors.Cross:Cursors.Hand;
        UpdateStatus();
        if(examMode&&id=="array"&&board.HasNode)ShowCurrentExam();
    }
    void ToggleFull(){
        if(tutorial)return;
        if(full!=null){full.Close();return;}
        board.ResetDrag();board.CenterView();windowZoom=board.PreferredZoom;full=new Form{Text="全屏画布 · "+State.lesson.title,FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Bounds=Screen.FromControl(this).Bounds,ShowInTaskbar=false,KeyPreview=true,BackColor=Look.Page,Font=ui};
        float dpi;using(var graphics=CreateGraphics())dpi=graphics.DpiX/96f;
        float scale=Math.Max(1f,Math.Min(1.65f,Math.Min(full.Width/(1250f*dpi),full.Height/(780f*dpi))));
        fullFont=new Font(ui.FontFamily,10.5f*scale);var previousFont=tools.Font;var previousActionFont=actions.Font;
        tools.Font=actions.Font=input.Font=status.Font=fullFont; status.AutoEllipsis=false;
        var layout=Grid(5,1);int bar=(int)Math.Ceiling(fullFont.GetHeight()*2.9);
        Rows(layout,bar+8,bar,-1,bar,bar+8);layout.Padding=new Padding(Math.Max(12,bar/3));full.Controls.Add(layout);
        var headline=LabelText(State.lesson.title+"   /   全屏画布",14*scale,true,Look.Ink);
        layout.Controls.Add(headline,0,0);
        layout.Controls.Add(tools,0,1);layout.Controls.Add(viewport,0,2);layout.Controls.Add(actions,0,3);layout.Controls.Add(status,0,4);
        fullTool.Text="退出全屏  Esc";
        full.KeyDown+=(o,e)=>{
            if(e.KeyCode==Keys.Escape&&board.CancelGesture()){e.Handled=e.SuppressKeyPress=true;return;}
            if(HistoryKey(e.KeyData)){e.Handled=e.SuppressKeyPress=true;return;}
            if(e.KeyCode==Keys.Escape||e.KeyCode==Keys.F11){e.Handled=e.SuppressKeyPress=true;full.Close();}
        };
        full.FormClosing+=(o,e)=>{
            board.ResetDrag();board.CenterView();tools.Font=previousFont;actions.Font=previousActionFont;input.Font=status.Font=ui;status.AutoEllipsis=true;board.Zoom=windowZoom;canvasLayout.SuspendLayout();canvasLayout.Controls.Add(tools,0,0);canvasLayout.Controls.Add(viewport,0,1);canvasLayout.Controls.Add(actions,0,2);canvasLayout.Controls.Add(status,0,3);canvasLayout.ResumeLayout(true);
            fullTool.Text="全屏  F11";full=null;fullFont.Dispose();UpdateStatus();viewport.AutoScrollPosition=Point.Empty;board.LayoutCells();board.FitViewport(viewport.ClientSize,true);UpdateZoomLabel();
        };
        full.Show(this);board.Focus();board.Zoom=Math.Max(board.Zoom,1.25f*scale*dpi);viewport.AutoScrollPosition=Point.Empty;board.LayoutCells();board.FitViewport(viewport.ClientSize,true);UpdateZoomLabel();
    }
    bool HistoryKey(Keys key){
        if(tutorial||!board.ContainsFocus)return false;
        if(key!=(Keys.Control|Keys.Z)&&key!=(Keys.Control|Keys.Y))return false;
        board.CancelGesture();MoveHistory(key==(Keys.Control|Keys.Z)?-1:1);return true;
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(activeReplay!=null)return activeReplay.HandleKey(key)||base.ProcessCmdKey(ref msg,key);
        if(key==Keys.F1){ShowShortcuts();return true;}
        if(key==(Keys.Control|Keys.K)){OpenPlanner();return true;}
        if(key==(Keys.Control|Keys.F)){ToggleSearch();return true;}
        if(searchOpen){
            if(key==Keys.Escape){CloseSearch();return true;}
            if(key==Keys.Enter){JumpToHit();return true;}
            return base.ProcessCmdKey(ref msg,key);
        }
        if(HistoryKey(key))return true;
        if(key==Keys.F11&&!tutorial){ToggleFull();return true;}return base.ProcessCmdKey(ref msg,key);
    }
}
