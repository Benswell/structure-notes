using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

public partial class Studio {
    readonly BookHeader hero=new BookHeader();
    readonly Panel sideHead=new Panel();
    readonly ComboBox chapterPick=new FilterPicker();
    readonly List<Reading> book=Handbook.Load();
    readonly Button[] readerButtons={new Button(),new Button(),new Button()};
    readonly Dictionary<string,Exercise> tasks=Exercise.Load();
    readonly ComboBox taskPick=new FilterPicker(),samplePick=new FilterPicker();
    readonly FlowLayoutPanel problemBar=new FlowLayoutPanel();
    readonly LinkLabel original=new LinkLabel();
    readonly Button replay=new Button();
    Reading tasksFor;bool changingTask;
    readonly Button readerAction=new Button(),checkAnswer=new Button();
    readonly Label pageNumber=new Label();
    readonly Font bodyFont=new Font("Microsoft YaHei UI",11),sectionFont=new Font("Microsoft YaHei UI",13,FontStyle.Bold);
    Reading reading;
    int readerTab;
    bool loadingNav,resizing;
    TableLayoutPanel canvasLayout;
    ToolStripButton linkTool,moveTool,fullTool;
    Form full;
    float windowZoom;
    Font fullFont;
    readonly LinkLabel videoLink=new LinkLabel();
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
        if(tutorial==read)return;
        tutorial=read;answer=false;readerTab=0;
        if(read){
            NavigateToReading(reading!=null&&(reading.Lab==State.lesson.id||reading.Lab=="")?reading:ReadingForLab());return;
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
        var layout=Grid(5,1);Rows(layout,48,34,0,-1,46);lessonPage.Controls.Add(layout);
        var nav=new FlowLayoutPanel{Dock=DockStyle.Fill,BackColor=paper};
        for(int i=0;i<3;i++){int index=i;var b=readerButtons[i];b.Text=new[]{"知识讲解","例题推演","题解与答案"}[i];b.AutoSize=true;Look.Button(b,false);
            b.Click+=(o,e)=>{readerTab=index;RenderTutorial();};nav.Controls.Add(b);}
        layout.Controls.Add(nav,0,0);
        var sheet=new Panel{Dock=DockStyle.Fill,Padding=new Padding(26,18,24,12),BackColor=Look.Card};layout.Controls.Add(Surface.Wrap(sheet,new Padding(3)),0,3);
        videoLink.Dock=DockStyle.Fill;videoLink.TextAlign=ContentAlignment.MiddleLeft;videoLink.LinkColor=Look.Accent;
        videoLink.LinkClicked+=(o,e)=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(reading.Url){UseShellExecute=true});}
            catch(System.ComponentModel.Win32Exception ex){MessageBox.Show(this,ex.Message+"\\n"+reading.Url);}};
        layout.Controls.Add(videoLink,0,1);
        problemBar.Dock=DockStyle.Fill;problemBar.WrapContents=false;taskPick.DropDownStyle=samplePick.DropDownStyle=ComboBoxStyle.DropDownList;
        taskPick.Width=220;samplePick.Width=80;problemBar.Controls.Add(taskPick);problemBar.Controls.Add(samplePick);
        replay.Text="播放代码动画";replay.AutoSize=true;Look.Button(replay,true);problemBar.Controls.Add(replay);
        original.Text="查看洛谷原题 ↗";original.AutoSize=true;original.LinkColor=Look.Accent;original.Margin=new Padding(7,7,1,1);problemBar.Controls.Add(original);
        layout.Controls.Add(problemBar,0,2);
        taskPick.SelectedIndexChanged+=(o,e)=>{if(!changingTask){changingTask=true;FillSamples();changingTask=false;RenderTutorial();}};
        samplePick.SelectedIndexChanged+=(o,e)=>{if(!changingTask)RenderTutorial();};
        replay.Click+=(o,e)=>{var t=(Exercise)taskPick.SelectedItem;if(t!=null)OpenReplay(t,samplePick.SelectedIndex);};
        original.LinkClicked+=(o,e)=>{var t=(Exercise)taskPick.SelectedItem;if(t!=null){try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(t.Url){UseShellExecute=true});}catch(System.ComponentModel.Win32Exception ex){MessageBox.Show(this,ex.Message+"\\n"+t.Url);}}};
        article.Dock=DockStyle.Fill;article.BorderStyle=BorderStyle.None;article.ReadOnly=true;article.BackColor=Look.Card;article.ForeColor=Look.Ink;article.DetectUrls=false;sheet.Controls.Add(new ScrollPane(article));
        var footer=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(0,4,0,0),WrapContents=false};layout.Controls.Add(footer,0,4);
        foreach(var b in new[]{readerAction,checkAnswer}){b.AutoSize=true;Look.Button(b,b==readerAction);footer.Controls.Add(b);}
        readerAction.Click+=(o,e)=>{
            if(OnStartGuide)State=sessions["list"];
            SwitchMode(false);
        };
        checkAnswer.Click+=(o,e)=>{answer=!answer;RenderTutorial();};
        foreach(int delta in new[]{-1,1}){int d=delta;var b=new Button{Text=d<0?"上一节":"下一节",AutoSize=true,Tag=d};Look.Button(b,false);footer.Controls.Add(b);
            b.Click+=(o,e)=>{int n=book.IndexOf(reading)+d;if(n<0||n>=book.Count)return;loadingNav=true;chapterPick.SelectedIndex=book[n].Chapter;loadingNav=false;ShowReadingIndex(book[n]);};}
        pageNumber.AutoSize=true;pageNumber.ForeColor=Look.Muted;pageNumber.Margin=new Padding(8,9,0,0);footer.Controls.Add(pageNumber);
    }
    void Paragraph(string text,bool heading){
        article.SelectionStart=article.TextLength;article.SelectionFont=heading?sectionFont:bodyFont;
        article.SelectionColor=heading?Look.Ink:Color.FromArgb(198,201,211);article.AppendText(text+"\n\n");
    }
    void FillSamples(){
        samplePick.Items.Clear();var t=taskPick.SelectedItem as Exercise;if(t!=null){for(int i=0;i<t.Cases.Length;i++)samplePick.Items.Add("样例 "+(i+1));samplePick.SelectedIndex=0;}
    }
    void RenderTutorial(){
        for(int i=0;i<3;i++)Look.Button(readerButtons[i],readerTab==i);
        if(tasksFor!=reading){changingTask=true;taskPick.Items.Clear();foreach(var id in Exercise.Choices(reading.Page))taskPick.Items.Add(tasks[id]);taskPick.SelectedIndex=0;FillSamples();tasksFor=reading;changingTask=false;}
        var ex=taskPick.SelectedItem as Exercise;
        videoLink.Text="本节视频    "+reading.Url;videoLink.AccessibleName=reading.Part+"   "+reading.Url;
        readerAction.Text=OnStartGuide?"开始链表练习 →":"进入对应实验 →";
        readerAction.Visible=readerTab==0&&(OnStartGuide||reading.Lab!="");checkAnswer.Visible=false;article.Clear();
        ((TableLayoutPanel)problemBar.Parent).RowStyles[2].Height=readerTab==0?0:40;problemBar.Visible=readerTab!=0;
        if(readerTab==0){foreach(var s in reading.Notes)Paragraph(s.TrimStart('#'),s.StartsWith("#"));}
        else if(ex!=null){
            var sample=ex.Cases[samplePick.SelectedIndex];Paragraph("本章洛谷练习  /  "+ex,true);
            if(readerTab==1){Paragraph(ex.Brief,false);Paragraph("选题与方法",true);Paragraph(ex.Why,false);Paragraph("原题样例输入",true);Paragraph(sample.Input,false);}
            else {Paragraph("解题过程",true);Paragraph(ex.Why,false);
                foreach(var f in sample.Frames.Take(5))Paragraph(f.Text,false);
                if(sample.Frames.Length>5)Paragraph("完整的 "+sample.Frames.Length+" 步可在代码图中逐步查看。",false);}
            Paragraph("原题样例答案",true);Paragraph(sample.Answer,false);
        }
        int n=book.IndexOf(reading);pageNumber.Text=(n+1)+" / "+book.Count+" 节";
        foreach(Button b in pageNumber.Parent.Controls.OfType<Button>().Where(b=>b.Tag is int))b.Enabled=n+(int)b.Tag>=0&&n+(int)b.Tag<book.Count;
        article.Select(0,0);article.ScrollToCaret();
    }
    ReplayPlayer activeReplay;
    void OpenReplay(Exercise task,int sampleIndex){
        if(activeReplay!=null)return;
        activeReplay=new ReplayPlayer(task,sampleIndex);
        activeReplay.CloseRequested=CloseReplay;
        Controls.Add(activeReplay);activeReplay.BringToFront();activeReplay.Focus();
        Deactivate+=PauseReplay;
    }
    void PauseReplay(object sender,EventArgs e){if(activeReplay!=null)activeReplay.Pause();}
    void CloseReplay(){
        if(activeReplay==null)return;
        Deactivate-=PauseReplay;
        var old=activeReplay;activeReplay=null;Controls.Remove(old);old.Dispose();replay.Focus();
    }
    void SetMove(bool move){
        board.ResetDrag();board.Moving=move;
        string id=State.lesson.id;linkTool.Text=id=="graph"||id=="list"?"连线":id=="array"?"交换":"选择";
        linkTool.Checked=!move;moveTool.Checked=move;
        foreach(var b in new[]{linkTool,moveTool}){b.BackColor=b.Checked?Look.Pale:Look.Card;b.ForeColor=b.Checked?Look.Accent:Look.Ink;}
        board.Cursor=move?Cursors.SizeAll:id=="list"||id=="graph"?Cursors.Cross:Cursors.Hand;
        UpdateStatus();
    }
    void ToggleFull(){
        if(tutorial)return;
        if(full!=null){full.Close();return;}
        board.ResetDrag();board.CenterView();windowZoom=board.Zoom;full=new Form{Text="全屏画布 · "+State.lesson.title,FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Bounds=Screen.FromControl(this).Bounds,ShowInTaskbar=false,KeyPreview=true,BackColor=Look.Page,Font=ui};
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
        full.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Escape||e.KeyCode==Keys.F11){e.Handled=true;e.SuppressKeyPress=true;full.Close();}};
        full.FormClosing+=(o,e)=>{
            board.ResetDrag();board.CenterView();tools.Font=previousFont;actions.Font=previousActionFont;input.Font=status.Font=ui;status.AutoEllipsis=true;board.Zoom=windowZoom;canvasLayout.SuspendLayout();canvasLayout.Controls.Add(tools,0,0);canvasLayout.Controls.Add(viewport,0,1);canvasLayout.Controls.Add(actions,0,2);canvasLayout.Controls.Add(status,0,3);canvasLayout.ResumeLayout(true);
            fullTool.Text="全屏  F11";full=null;fullFont.Dispose();UpdateStatus();viewport.AutoScrollPosition=Point.Empty;board.LayoutCells();board.FitViewport(viewport.ClientSize,true);UpdateZoomLabel();
        };
        full.Show(this);board.Focus();board.Zoom=Math.Max(board.Zoom,1.25f*scale*dpi);viewport.AutoScrollPosition=Point.Empty;board.LayoutCells();board.FitViewport(viewport.ClientSize,true);UpdateZoomLabel();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(activeReplay!=null)return activeReplay.HandleKey(key)||base.ProcessCmdKey(ref msg,key);
        if(key==(Keys.Control|Keys.F)){ToggleSearch();return true;}
        if(searchOpen){
            if(key==Keys.Escape){CloseSearch();return true;}
            if(key==Keys.Enter){JumpToHit();return true;}
            return base.ProcessCmdKey(ref msg,key);
        }
        if(key==Keys.F11&&!tutorial){ToggleFull();return true;}return base.ProcessCmdKey(ref msg,key);
    }
}
