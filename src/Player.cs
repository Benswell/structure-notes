using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

public sealed class StepRail:Control{
    public int Count,Current;
    public Action<int> Seek;
    public StepRail(){DoubleBuffered=true;Dock=DockStyle.Fill;Cursor=Cursors.Hand;AccessibleName="步骤时间轴";}
    protected override void OnPaint(PaintEventArgs e){
        if(Count<2||Width<18)return;var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float y=Height/2f;
        using(var p=new Pen(Look.Rule,4))g.DrawLine(p,8,y,Width-8,y);
        float x=8+Current*(Width-16f)/(Count-1);
        using(var p=new Pen(Look.Accent,4))g.DrawLine(p,8,y,x,y);
        int tickLimit=Math.Max(2,(Width-16)/8);
        int tickEvery=Math.Max(1,(int)Math.Ceiling((Count-1f)/(tickLimit-1)));
        using(var tick=new SolidBrush(Look.Muted)){
            for(int i=0;i<Count;i+=tickEvery){
                tick.Color=i<=Current?Look.Accent:Look.Muted;
                float position=8+i*(Width-16f)/(Count-1);
                g.FillEllipse(tick,position-2,y-2,4,4);
            }
            int last=Count-1;
            if(last%tickEvery!=0){
                tick.Color=last<=Current?Look.Accent:Look.Muted;
                g.FillEllipse(tick,Width-10,y-2,4,4);
            }
        }
        using(var b=new SolidBrush(Look.Ink))g.FillEllipse(b,x-6,y-6,12,12);
    }
    void At(int x){if(Count<2||Seek==null)return;Seek(Math.Max(0,Math.Min(Count-1,(int)Math.Round((x-8f)/(Width-16f)*(Count-1)))));}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Capture=true;At(e.X);}}
    protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture)At(e.X);}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);Capture=false;}
}
public sealed class CodeContext:Control{
    string[] lines=new string[0];public int CurrentLine;
    readonly Font mono=new Font("Consolas",13,FontStyle.Regular,GraphicsUnit.Pixel),small=new Font("Consolas",11,FontStyle.Regular,GraphicsUnit.Pixel);
    public CodeContext(){DoubleBuffered=true;Dock=DockStyle.Fill;BackColor=Look.Card;}
    public void Bind(string code){lines=code.Split('\n');Invalidate();}
    protected override void Dispose(bool d){if(d){mono.Dispose();small.Dispose();}base.Dispose(d);}
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);int rowHeight=23,n=Math.Max(1,(Height-10)/rowHeight),start=Math.Max(0,Math.Min(lines.Length-n,CurrentLine-n/2));
        for(int i=start;i<Math.Min(start+n,lines.Length);i++){
            var r=new Rectangle(0,5+(i-start)*rowHeight,Width,rowHeight);bool on=i==CurrentLine;
            if(on){using(var br=new SolidBrush(Look.Pale))e.Graphics.FillRectangle(br,r);using(var br=new SolidBrush(Look.Accent))e.Graphics.FillRectangle(br,0,r.Y,3,r.Height);}
            TextRenderer.DrawText(e.Graphics,(i+1).ToString(),small,new Rectangle(5,r.Y,24,r.Height),on?Look.Accent:Look.Muted,TextFormatFlags.Right|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
            string line=lines[i].Replace("    ","  ");TextRenderer.DrawText(e.Graphics,line,mono,new Rectangle(37,r.Y,Width-39,r.Height),on?Color.FromArgb(179,211,255):Look.Ink,TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding);
        }
    }
}
public sealed class ReplayPlayer:UserControl{
    public readonly Exercise Task;public readonly ExampleCase Sample;
    public int Index {get;private set;}public bool Playing {get;private set;}
    public readonly PlaybackStage Stage=new PlaybackStage();
    readonly Timer clock=new Timer{Interval=16};readonly Stopwatch watch=new Stopwatch();
    readonly StepRail rail=new StepRail();readonly CodeContext contextCode=new CodeContext();readonly RichTextBox fullCode=new RichTextBox();
    readonly Button play=new Button(),left=new Button(),right=new Button(),rate=new Button(),viewCode=new Button(),leave=new Button(),io=new Button(),copy=new Button();
    readonly Button languageButton=new Button();
    readonly ContextMenuStrip languageMenu=new ContextMenuStrip();
    readonly ToolTip hints=new ToolTip();
    string language="Python";
    readonly Label state=new Label(),description=new Label(),counter=new Label(),result=new Label();
    readonly RichTextBox sampleText=new RichTextBox();
    readonly Panel editor=new Panel();
    readonly ScrollPane fullPane, samplePane;readonly TableLayoutPanel main=Table(1,2);
    readonly double[] speeds={.65,1,1.5,2};int speed=1;double time;long last;bool moving,all,showIO;
    const double MotionMs=690,HoldMs=1950;
    public Action CloseRequested;
    public ReplayPlayer(Exercise task,int sampleIndex){
        Task=task;Sample=task.Cases[sampleIndex];Dock=DockStyle.Fill;BackColor=Look.Page;ForeColor=Look.Ink;Font=new Font("Microsoft YaHei UI",10);Padding=new Padding(22,12,22,13);
        var shell=Table(5,1);Heights(shell,63,39,-1,76,74);Controls.Add(shell);
        var title=Table(1,2);title.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));title.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,112));shell.Controls.Add(title,0,0);
        var name=Label("洛谷 "+task.Id+"   /   "+task.Title,17,true);title.Controls.Add(name,0,0);
        Style(leave,"←  返回例题",false);leave.Dock=DockStyle.Fill;leave.Margin=new Padding(0,13,0,13);leave.Click+=(o,e)=>{if(CloseRequested!=null)CloseRequested();};title.Controls.Add(leave,1,0);
        var brief=Label("样例 "+(sampleIndex+1)+"   ·   "+task.Brief,10,false);brief.ForeColor=Look.Muted;shell.Controls.Add(brief,0,1);
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));shell.Controls.Add(main,0,2);
        var visual=Surface.Wrap(Stage,new Padding(9,8,9,8));visual.Margin=new Padding(0,0,6,0);main.Controls.Add(visual,0,0);
        var codePanel=Table(2,1);Heights(codePanel,38,-1);var opts=Table(1,4);opts.BackColor=Look.Card;
        foreach(int width in new[]{26,33,22,19})opts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,width));
        Style(viewCode,"完整代码",false);Style(io,"输入",false);Style(copy,"复制",false);
        {
            Style(languageButton,"Python ▾",false);
            languageButton.Dock=DockStyle.Fill;languageButton.AutoSize=false;languageButton.Padding=Padding.Empty;languageButton.Margin=new Padding(0,2,0,3);
            languageButton.ForeColor=Look.Accent;languageButton.BackColor=Look.Pale;
            languageButton.AccessibleName="选择推演代码的语言";opts.Controls.Add(languageButton,0,0);
            languageMenu.BackColor=Look.ControlFill;languageMenu.ForeColor=Look.Ink;languageMenu.ShowImageMargin=false;
            foreach(string option in new[]{"Python","C","C++","Java"}){
                var item=new ToolStripMenuItem(option){BackColor=Look.ControlFill,ForeColor=Look.Ink};
                item.Click+=(o,e)=>ChangeLanguage(item.Text);languageMenu.Items.Add(item);
            }
            languageButton.Click+=(o,e)=>{Pause();languageMenu.Show(languageButton,new Point(0,languageButton.Height));};
        }
        int j=1;foreach(var b in new[]{viewCode,io,copy}){b.AutoSize=false;b.Dock=DockStyle.Fill;b.Padding=Padding.Empty;b.Margin=new Padding(1,2,1,3);opts.Controls.Add(b,j++,0);}codePanel.Controls.Add(opts,0,0);
        editor.Dock=DockStyle.Fill;editor.Controls.Add(contextCode);contextCode.Bind(task.Code);
        fullCode.ReadOnly=true;fullCode.BorderStyle=BorderStyle.None;fullCode.DetectUrls=false;fullCode.BackColor=Look.Card;fullCode.ForeColor=Look.Ink;fullCode.WordWrap=false;fullCode.Font=new Font("Consolas",10);fullCode.Text=ProgramText();fullCode.Dock=DockStyle.Fill;fullPane=new ScrollPane(fullCode);editor.Controls.Add(fullPane);
        sampleText.Dock=DockStyle.Fill;sampleText.ReadOnly=true;sampleText.BorderStyle=BorderStyle.None;sampleText.DetectUrls=false;sampleText.BackColor=Look.Card;sampleText.ForeColor=Look.Ink;
        sampleText.Text="样例输入\n\n"+Sample.Input+"\n\n样例输出\n\n"+Sample.Answer;samplePane=new ScrollPane(sampleText);editor.Controls.Add(samplePane);contextCode.BringToFront();codePanel.Controls.Add(editor,0,1);
        var codeCard=Surface.Wrap(codePanel,new Padding(10));codeCard.Margin=new Padding(6,0,0,0);main.Controls.Add(codeCard,1,0);
        viewCode.Click+=(o,e)=>{all=!all;showIO=false;EditorMode();};io.Click+=(o,e)=>{Pause();showIO=!showIO;EditorMode();};
        copy.Click+=(o,e)=>{try{Clipboard.SetText(ProgramText());copy.Text="已复制";}catch(System.Runtime.InteropServices.ExternalException){copy.Text="重试";}};
        var note=Table(2,1);Heights(note,28,-1);state.Dock=description.Dock=DockStyle.Fill;state.ForeColor=Look.Accent;state.Font=new Font(Font,FontStyle.Bold);state.TextAlign=description.TextAlign=ContentAlignment.MiddleLeft;note.Controls.Add(state,0,0);note.Controls.Add(description,0,1);shell.Controls.Add(note,0,3);
        var transport=Table(2,1);Heights(transport,23,-1);transport.Controls.Add(rail,0,0);rail.Count=Sample.Frames.Length;rail.Seek=i=>{if(i!=Index)Seek(i,false);else Pause();};
        var bar=Table(1,2);bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,68));bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,32));transport.Controls.Add(bar,0,1);shell.Controls.Add(transport,0,4);
        var controls=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Padding=new Padding(0,4,0,0),Margin=Padding.Empty};bar.Controls.Add(controls,0,0);
        Style(play,"暂停",true);Style(left,"上一步",false);Style(right,"下一步",false);Style(rate,"1× 速度",false);
        play.Width=88;play.Padding=new Padding(3,0,3,0);play.AutoSize=false;foreach(var b in new[]{play,left,right,rate})controls.Controls.Add(b);
        counter.Margin=new Padding(8,8,0,0);counter.AutoSize=true;counter.ForeColor=Look.Muted;controls.Controls.Add(counter);
        result.Dock=DockStyle.Fill;result.TextAlign=ContentAlignment.MiddleRight;result.AutoEllipsis=true;bar.Controls.Add(result,1,0);
        play.Click+=(o,e)=>Toggle();left.Click+=(o,e)=>Seek(Index-1,true);right.Click+=(o,e)=>Seek(Index+1,true);
        rate.Click+=(o,e)=>{speed=(speed+1)%speeds.Length;rate.Text=speeds[speed].ToString("0.##")+"× 速度";};
        Stage.Task=task;Stage.Sample=Sample;clock.Tick+=(o,e)=>Tick();rail.TabStop=false;
        hints.SetToolTip(play,"空格键播放或暂停");hints.SetToolTip(left,"向左方向键回看一步");hints.SetToolTip(right,"向右方向键查看下一步");
        hints.SetToolTip(rail,"点击或拖动到指定步骤");hints.SetToolTip(io,"查看样例的完整输入和输出");hints.SetToolTip(copy,"复制可以直接运行的完整程序");
        SetIndex(0,false);Playing=true;UpdatePlayback();watch.Start();last=0;clock.Start();
    }
    static TableLayoutPanel Table(int rows,int cols){return new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=cols,RowCount=rows,Margin=Padding.Empty,Padding=Padding.Empty};}
    static void Heights(TableLayoutPanel t,params int[] rr){foreach(int h in rr)t.RowStyles.Add(new RowStyle(h<0?SizeType.Percent:SizeType.Absolute,h<0?100:h));}
    static Label Label(string text,int size,bool bold){return new Label{Text=text,AutoEllipsis=true,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular)};}
    static void Style(Button b,string text,bool active){b.Text=text;b.AutoSize=true;b.MinimumSize=new Size(45,30);Look.Button(b,active);b.Padding=new Padding(6,0,6,0);if(active){b.BackColor=Color.FromArgb(47,92,160);b.ForeColor=Color.White;}}
    void EditorMode(){viewCode.Text=all&&!showIO?"跟随执行":"完整代码";io.Text=showIO?"代码":"输入";
        if(showIO)samplePane.BringToFront();else if(all){fullPane.BringToFront();MarkFull();}else contextCode.BringToFront();}
    string ProgramText(){
        return language=="Python"?Task.Code+"\n\nimport sys\nprint("+Task.Id+"(sys.stdin.read().strip()))":Task.Id=="P1449"?PostfixCode.Source(language):Task.Listings[language].Code;
    }
    void ChangeLanguage(string name){
        language=name;languageButton.Text=name+" ▾";copy.Text="复制";showIO=false;
        string code=ProgramText();contextCode.Bind(language=="Python"?Task.Code:code);fullCode.Text=code;
        FollowLine(Sample.Frames[Index]);EditorMode();
    }
    void FollowLine(TraceFrame frame){
        int line=language=="Python"?frame.Line:Task.Id=="P1449"?PostfixCode.Line(language,frame):Task.Listings[language].Lines[frame.Line.ToString()];
        contextCode.CurrentLine=line;contextCode.Invalidate();if(all&&!showIO)MarkFull();
        state.Text=ActionTitle(frame.Action)+"     ·     第 "+(line+1)+" 行";
    }
    void MarkFull(){
        fullCode.SelectAll();fullCode.SelectionBackColor=Look.Card;int n=contextCode.CurrentLine;int start=fullCode.GetFirstCharIndexFromLine(n);
        if(start>=0&&n<fullCode.Lines.Length){fullCode.Select(start,fullCode.Lines[n].Length);fullCode.SelectionBackColor=Look.Pale;fullCode.Select(start,0);fullCode.ScrollToCaret();}
    }
    public static string ActionTitle(string action){
        switch(action){case "init":return "初始化";case "read":return "读取输入";case "push":return "压入数字";case "popRight":return "弹出右操作数";case "popLeft":return "弹出左操作数";case "calculate":return "执行运算";case "pushResult":return "结果入栈";case "output":return "返回答案";default:return "执行操作";}
    }
    void SetIndex(int i,bool animate){
        int old=Index;Index=Math.Max(0,Math.Min(Sample.Frames.Length-1,i));
        var f=Sample.Frames[Index];Stage.Previous=animate?old:Index;Stage.Index=Index;Stage.Phase=animate?0:1;Stage.Invalidate();
        rail.Current=Index;rail.Invalidate();FollowLine(f);description.Text=f.Text;
        counter.Text=(Index+1)+" / "+Sample.Frames.Length+" 步";result.Text=f.Action=="output"?"答案   "+Sample.Answer.Replace("\n","   /   "):"";
        left.Enabled=Index>0;right.Enabled=Index<Sample.Frames.Length-1;
        time=0;moving=animate;last=watch.ElapsedMilliseconds;
    }
    void Tick(){
        long now=watch.ElapsedMilliseconds;double delta=Math.Min(200,now-last)*speeds[speed];last=now;
        if(!Playing&&!moving){clock.Stop();return;}time+=delta;
        if(moving){Stage.Phase=Math.Min(1,(float)(time/MotionMs));Stage.Invalidate();if(Stage.Phase>=1)moving=false;}
        if(Playing&&time>=(Index==0?820:HoldMs)){
            if(Index==Sample.Frames.Length-1){Playing=false;UpdatePlayback();}else SetIndex(Index+1,true);
        }
    }
    void UpdatePlayback(){play.Text=Playing?"Ⅱ  暂停":Index==Sample.Frames.Length-1?"↻  重播":"▶  播放";play.AccessibleName=play.Text;}
    public void Pause(){Playing=false;moving=false;clock.Stop();UpdatePlayback();}
    public void Toggle(){if(Playing){Pause();return;}if(Index==Sample.Frames.Length-1)SetIndex(0,false);Playing=true;moving=Stage.Phase<1;last=watch.ElapsedMilliseconds;clock.Start();UpdatePlayback();}
    public void Seek(int index,bool animate){Pause();SetIndex(index,animate&&Math.Abs(index-Index)==1);if(moving)clock.Start();UpdatePlayback();}
    public bool HandleKey(Keys key){
        if(key==Keys.Escape){if(CloseRequested!=null)CloseRequested();return true;}
        if(key==Keys.Space){Toggle();return true;}if(key==Keys.Left||key==Keys.Right){Seek(Index+(key==Keys.Left?-1:1),true);return true;}
        if(key==Keys.Home||key==Keys.End){Seek(key==Keys.Home?0:Sample.Frames.Length-1,false);return true;}return false;
    }
    protected override void Dispose(bool disposing){if(disposing){clock.Stop();clock.Dispose();watch.Stop();hints.Dispose();languageMenu.Dispose();languageButton.Dispose();}base.Dispose(disposing);}
}

