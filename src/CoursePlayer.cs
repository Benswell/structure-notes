using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

public partial class Studio {
    int courseLanguage=-1,courseSpeed=1;
    void OpenLibrary(string preferredId=null){
        using(var library=new ExampleLibrary(sessions,lessons,State,input.Value,courseLanguage<0?language:courseLanguage,courseSpeed,preferredId)){
            library.ShowDialog(this);
            courseLanguage=library.SelectedLanguage;courseSpeed=library.SelectedSpeed;
        }
    }
}

public sealed class CoursePlayer : DeskWindow {
    readonly CourseExample example;
    readonly Session preview;
    readonly int initialPosition;
    readonly DemoBoard board=new DemoBoard();
    readonly CodeContext code=new CodeContext{Dock=DockStyle.Fill};
    readonly Label note=new Label(),counter=new Label();
    readonly Button back=new StudioButton(),play=new StudioButton(),next=new StudioButton();
    readonly FilterPicker languages=new FilterPicker{MenuIcon=Glyph.Code};
    readonly StepRail rail=new StepRail();
    readonly Timer clock=new Timer{Interval=1400};
    readonly int[] intervals={2400,1400,870,500};
    readonly string[] rateNames={"0.6×","1×","1.6×","2.8×"};
    readonly Button speedButton=new StudioButton();
    readonly Label slowLabel=new Label(),fastLabel=new Label();
    readonly Point[] pointers;
    readonly ToolTip hints=new ToolTip();
    readonly RichTextBox fullCode=new RichTextBox{ReadOnly=true,WordWrap=true,BorderStyle=BorderStyle.None,DetectUrls=false,
        BackColor=Look.Card,ForeColor=Look.Ink,Dock=DockStyle.Fill};
    bool showFull;
    int index=-1;
    public int SpeedIndex {get;private set;}
    public int LanguageIndex {get{return languages.SelectedIndex;}}
    public CoursePlayer(Session source,CourseExample example,int language,int speed=1){
        this.example=example;preview=new Session(source.lesson);
        preview.actions.AddRange(source.actions.Take(source.pos));preview.pos=initialPosition=source.pos;
        preview.Replay();board.Data=preview;board.LayoutCells();
        if(source.lesson.id=="list"){
            var final=new Session(source.lesson);final.actions.AddRange(preview.actions);final.pos=initialPosition;final.Replay();
            foreach(var step in example.Steps)foreach(var c in step.Edits)final.Act(c.name,c.args);
            bool cycle;var chain=final.Reachable(out cycle).Select(n=>final.m.Nodes.IndexOf(n));
            board.ListOrder=chain.Concat(Enumerable.Range(0,final.m.Nodes.Count).Where(i=>!final.m.Removed.Contains(i))).Distinct().ToArray();
            if(example.Page==17)pointers=CyclePositions(example);
        }
        Text=example.IsShiftReview?"顺序表 · 分步回看":"课程示例 · P"+example.Page+" "+example.Title;
        StartPosition=FormStartPosition.CenterParent;Size=new Size(1040,635);MinimumSize=new Size(740,455);
        BackColor=Look.Page;ForeColor=Look.Ink;Font=Look.Ui(10,FontStyle.Regular);KeyPreview=true;
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(18,10,18,12),ColumnCount=1,RowCount=5};
        foreach(int h in new[]{57,-1,58,24,48})layout.RowStyles.Add(new RowStyle(h<0?SizeType.Percent:SizeType.Absolute,h<0?100:h));
        Controls.Add(layout);
        var header=new Panel{Dock=DockStyle.Fill,Padding=new Padding(0,5,0,12),Margin=Padding.Empty};layout.Controls.Add(header,0,0);
        var title=new Label{Text=example.Title,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Font=Look.Ui(15,FontStyle.Bold),AutoEllipsis=true};
        header.Controls.Add(title);
        header.Controls.Add(new Label{Text=example.IsShiftReview?"408":"P"+example.Page,ForeColor=Look.Accent,Font=Look.Mono(13,FontStyle.Bold),Width=58,Dock=DockStyle.Left,TextAlign=ContentAlignment.MiddleLeft});
        var leave=new StudioButton{Text="←  返回",Dock=DockStyle.Right,Width=95};
        Look.Button(leave,false);leave.Click+=(o,e)=>Close();header.Controls.Add(leave);
        var columns=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,52));columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,48));
        layout.Controls.Add(columns,0,1);
        var diagram=new Panel{Dock=DockStyle.Fill};
        board.Dock=DockStyle.Fill;diagram.Controls.Add(board);
        if(pointers!=null){
            var legend=new TableLayoutPanel{Dock=DockStyle.Top,Height=32,ColumnCount=2,RowCount=1,BackColor=Look.Card};
            foreach(var b in new[]{slowLabel,fastLabel}){
                legend.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
                b.Dock=DockStyle.Fill;b.TextAlign=ContentAlignment.MiddleCenter;
                b.ForeColor=b==slowLabel?Look.Accent:Look.Warn;
                b.Font=Look.Ui(10,FontStyle.Bold);legend.Controls.Add(b);
            }
            diagram.Controls.Add(legend);
        }
        var visual=Surface.Wrap(diagram,new Padding(9));visual.Margin=new Padding(0,0,6,0);columns.Controls.Add(visual,0,0);
        var listing=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty};
        listing.RowStyles.Add(new RowStyle(SizeType.Absolute,40));listing.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var codeBar=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,BackColor=Look.Card,Margin=Padding.Empty};
        languages.Width=91;languages.DropDownStyle=ComboBoxStyle.DropDownList;languages.AccessibleName="代码语言";
        if(example.IsShiftReview){
            languages.Items.Add("考研 C++");languages.Visible=false;
            codeBar.Controls.Add(new Label{Text="考研 C++",TextAlign=ContentAlignment.MiddleCenter,ForeColor=Look.Accent,Width=95,Height=31});
        }else languages.Items.AddRange(new object[]{"C","C++","Java","Python"});
        codeBar.Controls.Add(languages);
        var toggle=new StudioButton{Text="完整代码",Width=94};var copy=new StudioButton{Text="复制",Width=70};
        foreach(var b in new[]{toggle,copy}){Look.Button(b,false);b.Margin=new Padding(2,1,2,2);b.Height=29;codeBar.Controls.Add(b);}
        var codeBody=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
        fullCode.Font=Look.Mono(10,FontStyle.Regular);
        var fullPane=new ScrollPane(fullCode);codeBody.Controls.Add(fullPane);codeBody.Controls.Add(code);code.BringToFront();
        listing.Controls.Add(codeBar,0,0);listing.Controls.Add(codeBody,0,1);
        var codeCard=Surface.Wrap(listing,new Padding(10));codeCard.Margin=new Padding(6,0,0,0);columns.Controls.Add(codeCard,1,0);
        toggle.Click+=(o,e)=>{
            showFull=!showFull;toggle.Text=showFull?"跟随执行":"完整代码";
            if(showFull){Pause();fullPane.BringToFront();}else code.BringToFront();
            if(index>=0)MarkLine();
        };
        copy.Click+=(o,e)=>{try{Clipboard.SetText(fullCode.Text);copy.Text="已复制";}catch(System.Runtime.InteropServices.ExternalException){copy.Text="重试";}};
        var explanation=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0,5,0,0)};
        counter.Dock=DockStyle.Left;counter.Width=112;counter.TextAlign=ContentAlignment.MiddleLeft;
        counter.ForeColor=Look.Accent;counter.Font=Look.Ui(10,FontStyle.Bold);
        note.Dock=DockStyle.Fill;note.TextAlign=ContentAlignment.MiddleLeft;note.AutoEllipsis=true;note.Font=Look.Ui(11,FontStyle.Regular);
        explanation.Controls.Add(note);explanation.Controls.Add(counter);layout.Controls.Add(explanation,0,2);
        rail.Count=example.Steps.Count;rail.Seek=i=>{Pause();ShowStep(i);};layout.Controls.Add(rail,0,3);
        var bar=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};layout.Controls.Add(bar,0,4);
        bar.Controls.Add(new Label{Text="空格键播放或暂停      ←  →  单步",TextAlign=ContentAlignment.MiddleRight,ForeColor=Look.Muted,Dock=DockStyle.Fill,AutoEllipsis=true});
        var controls=new FlowLayoutPanel{Dock=DockStyle.Left,Width=386,WrapContents=false,Padding=new Padding(0,4,0,0)};bar.Controls.Add(controls);
        foreach(var b in new[]{back,play,next,speedButton}){
            if(b==play)Look.Primary(b);else Look.Button(b,false);
            b.Size=new Size(b==speedButton?100:84,35);b.Margin=new Padding(0,3,8,0);controls.Controls.Add(b);
        }
        back.Text="上一步";next.Text="下一步";play.Text="播放";
        SetSpeed(speed);
        speedButton.Click+=(o,e)=>SetSpeed((SpeedIndex+1)%intervals.Length);
        hints.SetToolTip(speedButton,"点击切换速度");hints.SetToolTip(rail,"点击或拖动到指定步骤");
        hints.SetToolTip(copy,"复制当前语言的算法片段");hints.SetToolTip(leave,"按 Esc 返回上一页");
        back.Click+=(o,e)=>{Pause();ShowStep(index-1);};next.Click+=(o,e)=>{Pause();ShowStep(index+1);};
        play.Click+=(o,e)=>Toggle();
        clock.Tick+=(o,e)=>{ShowStep(index+1);if(index==example.Steps.Count-1)Pause();};
        languages.SelectedIndexChanged+=(o,e)=>{
            var text=string.Join("\n",example.Rows.Select(r=>r[languages.SelectedIndex]));
            code.Bind(text);fullCode.Text=text;CodeTint.Apply(fullCode);copy.Text="复制";
            if(index>=0)MarkLine();
        };
        languages.SelectedIndex=example.IsShiftReview?0:language;Shown+=(o,e)=>{ShowStep(0);if(example.Steps.Count>1)Toggle();};
        board.Resize+=(o,e)=>{board.Arrange();};
        Deactivate+=(o,e)=>Pause();
    }
    // CycleEntry records a step for each pointer assignment. Cache both positions so
    // stepping backwards and seeking are independent of the previous frame.
    static Point[] CyclePositions(CourseExample example){
        int slow=-1,fast=-1;
        return example.Steps.Select(step=>{
            switch(step.Row){
            case 0:slow=fast=step.Node;break;
            case 2:case 5:case 7:slow=step.Node;break;
            case 3:case 8:fast=step.Node;break;
            }
            return new Point(slow,fast);
        }).ToArray();
    }
    void SetSpeed(int speed){
        SpeedIndex=Math.Max(0,Math.Min(intervals.Length-1,speed));
        clock.Interval=intervals[SpeedIndex];speedButton.Text=rateNames[SpeedIndex]+" 速度";
    }
    void Pause(){clock.Stop();play.Text=index==example.Steps.Count-1?"重播":"播放";}
    void Toggle(){if(clock.Enabled){Pause();return;}if(index==example.Steps.Count-1)ShowStep(0);clock.Start();play.Text="暂停";}
    void MarkLine(){
        int row=example.Steps[index].Row;
        code.CurrentLine=row;code.Invalidate();
        if(showFull){
            int offset=0;
            for(int i=0;i<row;i++)offset+=example.Rows[i][LanguageIndex].Length+1;
            fullCode.SelectAll();fullCode.SelectionBackColor=Look.Card;
            fullCode.Select(offset,example.Rows[row][LanguageIndex].Length);fullCode.SelectionBackColor=Look.Pale;
            fullCode.Select(offset,0);fullCode.ScrollToCaret();
        }
    }
    void ShowStep(int target){
        if(target<0||target>=example.Steps.Count)return;
        bool forward=target==index+1;
        if(!forward){
            preview.actions.RemoveRange(initialPosition,preview.actions.Count-initialPosition);
            preview.pos=initialPosition;preview.Replay();
        }
        var step=example.Steps[target];
        if(forward && step.Edits.Length>0)board.BeforeEdit();
        for(int i=forward?target:0;i<=target;i++)
            foreach(var c in example.Steps[i].Edits)preview.Act(c.name,c.args);
        board.Shift=step.Shift;
        if(step.Shift!=null){
            preview.m.count=step.Shift.Slots.Length;
            step.Shift.Slots.CopyTo(preview.m.values,0);
        }
        index=target;board.LayoutCells();board.Arrange();
        if(forward && step.Edits.Length>0)board.AfterEdit();
        board.VertexLabels=step.VertexLabels;
        board.CurrentStep=step;
        if(pointers==null)board.Highlight(step.Node);
        else{
            var pair=pointers[index];
            slowLabel.Text="慢指针  slow  →  "+(pair.X<0?"空":Model.Name(pair.X));
            fastLabel.Text="快指针  fast  →  "+(pair.Y<0?"空":Model.Name(pair.Y));
            board.Highlight(pair.Y,pair.X);
        }
        note.Text=step.Note;MarkLine();
        rail.Current=index;rail.Invalidate();counter.Text=(index+1)+" / "+example.Steps.Count+" 步";
        if(!clock.Enabled)play.Text=index==example.Steps.Count-1?"重播":"播放";
        back.Enabled=index>0;next.Enabled=index+1<example.Steps.Count;
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(languages.DroppedDown)return base.ProcessCmdKey(ref msg,key);
        if(key==Keys.Escape){Close();return true;}
        if(key==Keys.Home||key==Keys.End){Pause();ShowStep(key==Keys.Home?0:example.Steps.Count-1);return true;}
        if(key==Keys.Space){Toggle();return true;}
        if(key==Keys.Left||key==Keys.Right){Pause();ShowStep(index+(key==Keys.Left?-1:1));return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
    protected override void Dispose(bool disposing){if(disposing){clock.Dispose();hints.Dispose();}base.Dispose(disposing);}

    sealed class DemoBoard : LabCanvas {
        public string[] VertexLabels;
        public CourseStep CurrentStep;
        protected override bool AlgorithmFocus(int i,bool fallback){
            return CurrentStep!=null && CurrentStep.Focused(i);
        }
        protected override string VertexCaption(int id){
            return VertexLabels!=null && id<VertexLabels.Length?VertexLabels[id]:base.VertexCaption(id);
        }
        public int[] ListOrder;
        public void Arrange(){
            if(ListOrder==null){FitViewport(ClientSize,false);return;}
            ArrangeListPreview(ListOrder);
        }
        readonly Timer motion=new Timer{Interval=16};
        readonly System.Diagnostics.Stopwatch time=new System.Diagnostics.Stopwatch();
        int previous=-1,current=-1,oldSlow=-1,slow=-1;
        public DemoBoard(){motion.Tick+=(o,e)=>{Invalidate();if(time.ElapsedMilliseconds>=360)motion.Stop();};}
        public void Highlight(int id,int slowId=-1){previous=current;current=id;oldSlow=slow;slow=slowId;time.Restart();motion.Start();Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            var transform=e.Graphics.Save();base.OnPaint(e);e.Graphics.Restore(transform);
            float t=Math.Min(1,time.ElapsedMilliseconds/360f);t=t*t*(3-2*t);
            int split=slow==current?7:0;
            Marker(e.Graphics,previous,current,t,split,Look.Warn);
            Marker(e.Graphics,oldSlow,slow,t,-split,Look.Accent);
        }
        void Marker(Graphics g,int before,int now,float t,int offset,Color color){
            if(!HasCell(now))return;
            var to=Position(now,false);var from=HasCell(before)?Position(before,false):to;
            float x=from.X+(to.X-from.X)*t+offset,y=from.Y+(to.Y-from.Y)*t;
            float h=CellHeight(now)*Zoom/2;
            using(var brush=new SolidBrush(color)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.FillPolygon(brush,new[]{new PointF(x,y-h-2),new PointF(x-6,y-h-13),new PointF(x+6,y-h-13)});
            }
        }
        protected override void OnMouseDown(MouseEventArgs e){}
        protected override void Dispose(bool disposing){if(disposing)motion.Dispose();base.Dispose(disposing);}
    }
}
