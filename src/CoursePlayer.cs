using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

public partial class Studio {
    int courseLanguage=-1,courseSpeed=1;
    void AddCourseMenu(FlowLayoutPanel choices){
        var open=new Button{Text="课程实例库",AutoSize=true,AccessibleName="打开课程实例库"};
        Look.Button(open,true);open.BackColor=Look.Pale;open.ForeColor=Look.Accent;
        open.Click+=(o,e)=>{
            using(var library=new ExampleLibrary(sessions,lessons,State,input.Value,courseLanguage<0?language:courseLanguage,courseSpeed)){
                library.ShowDialog(this);
                courseLanguage=library.SelectedLanguage;courseSpeed=library.SelectedSpeed;
            }
        };
        choices.Controls.Add(open);
    }
}

public sealed class CoursePlayer : Form {
    readonly CourseExample example;
    readonly Session preview;
    readonly int initialPosition;
    readonly DemoBoard board=new DemoBoard();
    readonly CodeContext code=new CodeContext{Dock=DockStyle.Fill};
    readonly Label note=new Label(),counter=new Label();
    readonly Button back=new Button(),play=new Button(),next=new Button();
    readonly FilterPicker languages=new FilterPicker();
    readonly StepRail rail=new StepRail();
    readonly Timer clock=new Timer{Interval=1400};
    readonly int[] intervals={2400,1400,870,500};
    readonly string[] rateNames={"0.6×","1×","1.6×","2.8×"};
    readonly Button speedButton=new Button();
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
        }
        Text="课程示例 · P"+example.Page+" "+example.Title;
        StartPosition=FormStartPosition.CenterParent;Size=new Size(1040,620);MinimumSize=new Size(740,440);
        BackColor=Look.Page;ForeColor=Look.Ink;Font=Look.Ui(10,FontStyle.Regular);KeyPreview=true;
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(16),ColumnCount=1,RowCount=5};
        foreach(int h in new[]{48,-1,48,24,48})layout.RowStyles.Add(new RowStyle(h<0?SizeType.Percent:SizeType.Absolute,h<0?100:h));
        Controls.Add(layout);
        var header=new Panel{Dock=DockStyle.Fill};layout.Controls.Add(header,0,0);
        var title=new Label{Text="P"+example.Page+"　"+example.Title,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Font=Look.Ui(15,FontStyle.Bold)};
        header.Controls.Add(title);languages.Width=110;languages.Dock=DockStyle.Right;languages.DropDownStyle=ComboBoxStyle.DropDownList;
        languages.Items.AddRange(new object[]{"C","C++","Java","Python"});header.Controls.Add(languages);
        var columns=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,52));columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,48));
        layout.Controls.Add(columns,0,1);columns.Controls.Add(Surface.Wrap(board,new Padding(7)),0,0);
        var listing=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty};
        listing.RowStyles.Add(new RowStyle(SizeType.Absolute,36));listing.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var codeBar=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,BackColor=Look.Card};
        var toggle=new Button{Text="查看全部代码",AutoSize=true};var copy=new Button{Text="复制",AutoSize=true};
        foreach(var b in new[]{toggle,copy}){Look.Button(b,false);b.Margin=new Padding(1,0,4,2);b.Height=29;codeBar.Controls.Add(b);}
        var codeBody=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
        fullCode.Font=Look.Mono(10,FontStyle.Regular);
        var fullPane=new ScrollPane(fullCode);codeBody.Controls.Add(fullPane);codeBody.Controls.Add(code);code.BringToFront();
        listing.Controls.Add(codeBar,0,0);listing.Controls.Add(codeBody,0,1);
        columns.Controls.Add(Surface.Wrap(listing,new Padding(10)),1,0);
        toggle.Click+=(o,e)=>{
            showFull=!showFull;toggle.Text=showFull?"跟随执行":"查看全部代码";
            if(showFull){Pause();fullPane.BringToFront();}else code.BringToFront();
            if(index>=0)MarkLine();
        };
        copy.Click+=(o,e)=>{try{Clipboard.SetText(fullCode.Text);copy.Text="已复制";}catch(System.Runtime.InteropServices.ExternalException){copy.Text="重试";}};
        note.Dock=DockStyle.Fill;note.TextAlign=ContentAlignment.MiddleLeft;layout.Controls.Add(note,0,2);
        rail.Count=example.Steps.Count;rail.Seek=i=>{Pause();ShowStep(i);};layout.Controls.Add(rail,0,3);
        var controls=new FlowLayoutPanel{Dock=DockStyle.Fill};layout.Controls.Add(controls,0,4);
        foreach(var b in new[]{back,play,next}){Look.Button(b,b==play);b.AutoSize=true;controls.Controls.Add(b);}
        back.Text="上一步";next.Text="下一步";play.Text="播放";counter.AutoSize=true;counter.Margin=new Padding(14,9,0,0);controls.Controls.Add(counter);
        Look.Button(speedButton,false);speedButton.AutoSize=true;SetSpeed(speed);
        speedButton.Click+=(o,e)=>SetSpeed((SpeedIndex+1)%intervals.Length);controls.Controls.Add(speedButton);
        back.Click+=(o,e)=>{Pause();ShowStep(index-1);};next.Click+=(o,e)=>{Pause();ShowStep(index+1);};
        play.Click+=(o,e)=>Toggle();
        clock.Tick+=(o,e)=>{ShowStep(index+1);if(index==example.Steps.Count-1)Pause();};
        languages.SelectedIndexChanged+=(o,e)=>{
            var text=string.Join("\n",example.Rows.Select(r=>r[languages.SelectedIndex]));
            code.Bind(text);fullCode.Text=text;CodeTint.Apply(fullCode);copy.Text="复制";
            if(index>=0)MarkLine();
        };
        languages.SelectedIndex=language;Shown+=(o,e)=>{ShowStep(0);if(example.Steps.Count>1)Toggle();};
        board.Resize+=(o,e)=>{board.Arrange();};
        Deactivate+=(o,e)=>Pause();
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
        index=target;board.LayoutCells();board.Arrange();
        if(forward && step.Edits.Length>0)board.AfterEdit();
        board.VertexLabels=step.VertexLabels;board.Highlight(step.Node);note.Text=step.Note;MarkLine();
        rail.Current=index;rail.Invalidate();counter.Text=(index+1)+" / "+example.Steps.Count;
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
    protected override void Dispose(bool disposing){if(disposing)clock.Dispose();base.Dispose(disposing);}

    sealed class DemoBoard : LabCanvas {
        public string[] VertexLabels;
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
        int previous=-1,current=-1;
        public DemoBoard(){motion.Tick+=(o,e)=>{Invalidate();if(time.ElapsedMilliseconds>=360)motion.Stop();};}
        public void Highlight(int id){previous=current;current=id;time.Restart();motion.Start();Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            var transform=e.Graphics.Save();base.OnPaint(e);e.Graphics.Restore(transform);
            if(!HasCell(current))return;
            var to=Position(current,false);var from=HasCell(previous)?Position(previous,false):to;
            float t=Math.Min(1,time.ElapsedMilliseconds/360f);t=t*t*(3-2*t);
            float x=from.X+(to.X-from.X)*t,y=from.Y+(to.Y-from.Y)*t;
            float h=CellHeight(current)*Zoom/2;
            using(var brush=new SolidBrush(Look.Warn)){
                e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
                e.Graphics.FillPolygon(brush,new[]{new PointF(x,y-h-2),new PointF(x-5,y-h-10),new PointF(x+5,y-h-10)});
            }
        }
        protected override void OnMouseDown(MouseEventArgs e){}
        protected override void Dispose(bool disposing){if(disposing)motion.Dispose();base.Dispose(disposing);}
    }
}
