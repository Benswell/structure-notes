using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public partial class Studio {
    readonly Button beforeDemo=new StudioButton(),afterDemo=new StudioButton(),readerAction=new StudioButton();
    readonly PointerDemo diagram=new PointerDemo();
    readonly Label demoTrace=new Label(),demoHint=new Label();
    readonly TableLayoutPanel welcome=Grid(3,1);
    void BuildGuide(){
        Rows(welcome,-1,52,92);
        welcome.Visible=false;
        content.Controls.Add(welcome);
        var layout=Grid(3,1);Rows(layout,58,-1,64);
        var surface=Surface.Wrap(layout,new Padding(4,4,4,4));
        welcome.Controls.Add(surface,0,0);
        var strip=Grid(1,3);
        strip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        strip.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,82));
        strip.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,82));
        strip.Padding=new Padding(22,9,17,8);
        layout.Controls.Add(strip,0,0);
        demoTrace.Dock=DockStyle.Fill;demoTrace.ForeColor=Look.Body;demoTrace.TextAlign=ContentAlignment.MiddleLeft;
        demoTrace.Font=Look.Mono(12,FontStyle.Regular);strip.Controls.Add(demoTrace,0,0);
        int n=0;
        foreach(var b in new[]{beforeDemo,afterDemo}){
            b.Text=n==0?"改线前":"改线后";b.Dock=DockStyle.Fill;
            b.Click+=(o,e)=>ShowDemo(o==afterDemo);
            strip.Controls.Add(b,++n,0);
        }
        diagram.Switch=ShowDemo;
        layout.Controls.Add(mapHost,0,1);mapHost.Controls.Add(diagram);
        Shown+=delegate{mapAvailable=true;EnsureMap();};
        var footer=Grid(1,2);
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,180));
        footer.Padding=new Padding(22,15,18,15);footer.Paint+=DrawGuideRule;
        demoHint.TextAlign=ContentAlignment.MiddleLeft;demoHint.Dock=DockStyle.Fill;demoHint.ForeColor=Look.Body;
        demoHint.Font=Look.Ui(10.5f,FontStyle.Regular);footer.Controls.Add(demoHint,0,0);
        readerAction.Text="开始链表练习   →";Look.Primary(readerAction);
        readerAction.Size=new Size(166,42);
        hero.Controls.Add(readerAction);
        hero.SizeChanged+=delegate{readerAction.Location=new Point(Math.Max(0,hero.Width-readerAction.Width-1),17);};
        readerAction.Font=Look.Ui(11,FontStyle.Bold);
        readerAction.Click+=delegate{
            State=sessions["list"];SwitchMode(false);SetMove(false);board.Focus();
        };
        var plan=new StudioButton{Text="复习这节讲义",Icon=Glyph.Calendar,Dock=DockStyle.Fill};
        Look.Button(plan,false);plan.Click+=delegate{OpenPlanner(12);};
        footer.Controls.Add(plan,1,0);layout.Controls.Add(footer,0,2);
        var more=LabelText("延伸学习",11,true,Look.Body);more.Margin=new Padding(1,9,0,0);
        welcome.Controls.Add(more,0,1);
        var choices=Grid(1,2);
        for(int i=0;i<2;i++)choices.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        var lesson=new FurtherLink(Glyph.Book,"单链表的定义","P12    ·    理解表头与后继节点",Look.Accent);
        var cycle=new FurtherLink(Glyph.Play,"快慢指针找环入口","算法推演    ·    观察指针相遇",Color.FromArgb(174,175,255));
        lesson.Margin=new Padding(0,0,7,0);cycle.Margin=new Padding(7,0,0,0);
        lesson.Click+=delegate{GoPage(12);};
        cycle.Click+=delegate{PlaySample(ExampleCatalog.All.First(x=>x.Id=="list.cycle"));};
        choices.Controls.Add(lesson,0,0);choices.Controls.Add(cycle,1,0);
        welcome.Controls.Add(choices,0,2);
        ShowDemo(false);
        welcome.SizeChanged+=delegate{
            bool compact=welcome.Height<510;
            welcome.RowStyles[1].Height=compact?40:56;
            welcome.RowStyles[2].Height=compact?78:101;
            layout.RowStyles[0].Height=compact?48:58;
            layout.RowStyles[2].Height=compact?55:68;
            footer.Padding=compact?new Padding(12,5,12,5):new Padding(16,10,17,10);
            strip.Padding=compact?new Padding(12,4,10,4):new Padding(22,9,17,8);
        };
    }
    static void DrawGuideRule(object sender,PaintEventArgs e){
        using(var p=new Pen(Look.Rule))e.Graphics.DrawLine(p,18,0,((Control)sender).Width-18,0);
    }
    void ShowDemo(bool after){
        Look.Button(beforeDemo,!after);Look.Button(afterDemo,after);
        diagram.Changed=after;diagram.Invalidate();SyncMap();
        demoTrace.Text=after?"head  →  A  →  C  →  null":"head  →  A  →  B  →  C  →  null";
        demoHint.Text=after?"B 还在，但从 head 已经走不到 B 了。":"从 A 的圆点拖到 C，或点「改线后」。";
        diagram.AccessibleName=demoTrace.Text+"。"+demoHint.Text;
    }
    void GoPage(int page){
        tutorial=true;NavigateToReading(book.First(r=>r.Page==page));
    }
    void PlaySample(ExampleEntry entry){
        var sample=entry.Sample(sessions[entry.LessonId].lesson);
        using(var player=new CoursePlayer(sample,entry.Build(sample,entry.SuggestedValue),courseLanguage<0?language:courseLanguage,courseSpeed)){
            player.ShowDialog(this);
            courseLanguage=player.LanguageIndex;courseSpeed=player.SpeedIndex;
        }
    }
}

internal sealed class FurtherLink : StudioButton {
    readonly Font heading=Look.Ui(12,FontStyle.Bold),label=Look.Ui(9.5f,FontStyle.Regular);
    readonly string detail;
    readonly Color ink;
    public FurtherLink(Glyph icon,string title,string detail,Color ink){
        Icon=icon;Text=title;this.detail=detail;this.ink=ink;
        Dock=DockStyle.Fill;Cursor=Cursors.Hand;AccessibleName=title;
    }
    protected override void Dispose(bool d){if(d){heading.Dispose();label.Dispose();}base.Dispose(d);}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Look.Page);g.SmoothingMode=SmoothingMode.AntiAlias;
        int x=Width<345?14:22,y=Height/2;
        Symbols.Box(g,new Rectangle(1,1,Width-3,Height-3),hot?Look.ControlFill:Look.Card,24,hot||Focused&&ShowFocusCues?ink:Look.Rule);
        Symbols.Box(g,new Rectangle(x,y-21,42,42),Look.Mix(Look.Card,ink,.14f),22,Color.Transparent);
        Symbols.Draw(g,Icon,x+21,y,ink,24);
        Symbols.Text(g,Text,heading,new Rectangle(x+57,y-24,Width-x-102,24),Look.Ink);
        Symbols.Text(g,detail,label,new Rectangle(x+57,y+3,Width-x-90,24),Look.Muted);
        Symbols.Draw(g,Glyph.Arrow,Width-28,y,hot?ink:Look.Muted,18);
    }
}

internal sealed class PointerDemo : Control {
    public bool Changed;
    public Action<bool> Switch;
    bool dragging;
    PointF cursor;
    float ScaleFactor {get{return Math.Max(.05f,Math.Min(1.38f,Math.Min((Width-36)/745f,(Height-8)/222f)));}}
    PointF Map(Point p){return new PointF((p.X-Width/2f)/ScaleFactor,(p.Y-Height/2f)/ScaleFactor);}
    int NodeAt(PointF p){
        for(int i=0;i<3;i++)if(Math.Abs(p.X-(i-1)*255)<101&&Math.Abs(p.Y-29)<44)return i;
        return -1;
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left)return;
        cursor=Map(e.Location);
        if(NodeAt(cursor)==0){dragging=true;Capture=true;Invalidate();}
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);cursor=Map(e.Location);
        Cursor=dragging?Cursors.Cross:NodeAt(cursor)==0?Cursors.Hand:Cursors.Default;
        if(dragging)Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);
        if(!dragging)return;
        int hit=NodeAt(Map(e.Location));
        dragging=false;Capture=false;Invalidate();
        if(hit>0&&Switch!=null)Switch(hit==2);
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);if(!Capture){dragging=false;Invalidate();}
    }
    public PointerDemo(){Dock=DockStyle.Fill;DoubleBuffered=ResizeRedraw=true;Margin=Padding.Empty;BackColor=Look.Card;}
    static void Arrow(Graphics g,Color c,float x,float y,bool vertical){
        using(var b=new SolidBrush(c))g.FillPolygon(b,vertical?
            new[]{new PointF(x-5,y-11),new PointF(x+5,y-11),new PointF(x,y)}:
            new[]{new PointF(x-11,y-5),new PointF(x-11,y+5),new PointF(x,y)});
    }
    static void Caption(Graphics g,string text,float size,float x,float y,Color color,bool bold=false){
        using(var font=new Font(Look.MonoFamily,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(color))
        using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
            g.DrawString(text,font,b,x,y,format);
    }
    protected override void OnPaint(PaintEventArgs e){
        if(Width<100||Height<60)return;
        var g=e.Graphics;g.Clear(Look.Card);
        using(var dot=new SolidBrush(Look.RuleStrong))
            for(int y=11;y<Height;y+=20)for(int x=10;x<Width;x+=20)g.FillRectangle(dot,x,y,1,1);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        float scale=ScaleFactor;
        g.TranslateTransform(Width/2f,Height/2f);
        g.ScaleTransform(scale,scale);
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        Color path=Changed?Look.Accent:Look.Warn;
        using(var p=new Pen(path,2.2f)){
            if(!Changed)p.DashPattern=new[]{3f,3f};
            g.DrawBezier(p,-166,29,-117,-118,255,-105,255,-15);
        }
        Arrow(g,path,255,-8,true);
        Symbols.Box(g,new RectangleF(-16,-101,126,29),Look.Mix(Look.Card,path,.13f),14,Color.Transparent);
        Caption(g,"A.next = C",16,47,-86,path,true);
        for(int k=0;k<2;k++){
            float x=(k-1)*255;
            if(Changed&&k==0)continue;
            Color c=Changed?Look.Faint:Look.Accent;
            using(var p=new Pen(c,2.5f))g.DrawLine(p,x+89,29,x+161,29);
            Arrow(g,c,x+167,29,false);
        }
        if(dragging){
            using(var p=new Pen(Look.Warn,3))g.DrawBezier(p,-166,29,-155,-60,cursor.X,-55,cursor.X,cursor.Y);
        }
        for(int i=0;i<3;i++){
            float x=(i-1)*255;
            bool muted=i==1&&Changed;
            Color c=dragging&&NodeAt(cursor)==i?Look.Warn:muted?Look.Faint:Look.Accent;
            Color bg=muted?Look.ControlFill:i==0||Changed?Look.Pale:Look.ControlFill;
            if(dragging&&NodeAt(cursor)==i)bg=Look.Mix(bg,Look.Warn,.23f);
            var rect=new RectangleF(x-88,-7,176,72);
            using(var shape=Look.Round(rect,22))
            using(var brush=new SolidBrush(bg))
            using(var pen=new Pen(muted?Look.RuleStrong:i==0||Changed?Look.Accent:Color.FromArgb(85,111,136),1.5f)){
                if(muted)pen.DashStyle=DashStyle.Dash;
                g.FillPath(brush,shape);g.DrawPath(pen,shape);
            }
            using(var bar=new Pen(Look.Mix(bg,c,.35f),1.2f))g.DrawLine(bar,x+16,6,x+16,52);
            Caption(g,new[]{"12","27","34"}[i],34,x-36,29,muted?Look.Muted:Look.Ink,true);
            Caption(g,"next",17,x+50,29,c);
            using(var spot=new SolidBrush(c))g.FillEllipse(spot,x+82,23,12,12);
            Caption(g,new[]{"head  ·  A","B","C"}[i],18,x,89,i==0?Look.Accent:muted?Look.Faint:Look.Body,true);
        }
    }
}
