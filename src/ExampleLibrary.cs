using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public sealed class ExampleLibrary : Form {
    readonly Dictionary<string,Session> sessions;
    readonly int canvasValue;
    readonly FilterPicker subject=new FilterPicker();
    readonly TextBox query=new TextBox();
    readonly ListBox results=new ListBox();
    readonly RadioButton sample=new RadioButton(),canvas=new RadioButton();
    readonly Label chapter=new Label(),title=new Label(),summary=new Label(),data=new Label(),parameter=new Label();
    readonly ValueStepper value=new ValueStepper();
    readonly Button run=new Button();
    readonly Font listTitle=Look.Ui(11,FontStyle.Bold),listMeta=Look.Ui(9,FontStyle.Regular);
    public int SelectedLanguage {get;private set;}
    public int SelectedSpeed {get;private set;}

    public ExampleLibrary(Dictionary<string,Session> sessions,Lesson[] lessons,Session current,int canvasValue,int language,int speed){
        this.sessions=sessions;this.canvasValue=canvasValue;
        SelectedLanguage=Math.Max(0,Math.Min(3,language));SelectedSpeed=Math.Max(0,Math.Min(3,speed));
        Text="结构手记 · 课程实例库";StartPosition=FormStartPosition.CenterParent;
        Size=new Size(960,650);MinimumSize=new Size(750,555);Font=Look.Ui(10,FontStyle.Regular);
        BackColor=Look.Page;ForeColor=Look.Ink;KeyPreview=true;
        var shell=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(20),RowCount=3,ColumnCount=1};
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute,49));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,43));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));Controls.Add(shell);
        var heading=new Label{Text="课程实例库",Font=Look.Ui(19,FontStyle.Bold),ForeColor=Look.Ink,Dock=DockStyle.Fill};
        shell.Controls.Add(heading,0,0);
        var filters=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=1,Margin=Padding.Empty};
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,175));filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,52));
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));shell.Controls.Add(filters,0,1);
        subject.AccessibleName="筛选实验";subject.DropDownStyle=ComboBoxStyle.DropDownList;subject.Dock=DockStyle.Top;
        subject.Items.Add("全部实验");subject.Items.AddRange(lessons);
        filters.Controls.Add(subject,0,0);
        filters.Controls.Add(new Label{Text="搜索",Dock=DockStyle.Fill,TextAlign=ContentAlignment.TopRight,Padding=new Padding(0,4,5,0),ForeColor=Look.Muted},1,0);
        query.AccessibleName="搜索算法、实验或分 P";query.BorderStyle=BorderStyle.None;query.BackColor=Look.ControlFill;query.ForeColor=Look.Ink;
        var searchBox=new Panel{Dock=DockStyle.Top,Height=28,BackColor=Look.ControlFill,Padding=new Padding(9,4,7,3)};
        query.Dock=DockStyle.Fill;searchBox.Controls.Add(query);filters.Controls.Add(searchBox,2,0);
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,47));body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,53));shell.Controls.Add(body,0,2);
        results.AccessibleName="课程实例";results.Dock=DockStyle.Fill;results.BorderStyle=BorderStyle.None;results.BackColor=Look.Card;
        results.DrawMode=DrawMode.OwnerDrawFixed;results.ItemHeight=57;results.DrawItem+=DrawEntry;
        var list=Surface.Wrap(new ScrollPane(results),new Padding(8));list.Margin=new Padding(0,0,7,0);
        body.Controls.Add(list,0,0);
        var detail=new TableLayoutPanel{ColumnCount=1,RowCount=9,Dock=DockStyle.Fill,Margin=Padding.Empty};
        foreach(int h in new[]{27,66,72,30,34,-1,38,10,40})detail.RowStyles.Add(new RowStyle(h<0?SizeType.Percent:SizeType.Absolute,h<0?100:h));
        body.Controls.Add(Surface.Wrap(detail,new Padding(18,16,18,16)),1,0);
        chapter.ForeColor=Look.Accent;chapter.Dock=DockStyle.Fill;detail.Controls.Add(chapter,0,0);
        title.Font=Look.Ui(17,FontStyle.Bold);title.Dock=DockStyle.Fill;detail.Controls.Add(title,0,1);
        summary.ForeColor=Look.Body;summary.Dock=DockStyle.Fill;detail.Controls.Add(summary,0,2);
        detail.Controls.Add(new Label{Text="演示数据",Dock=DockStyle.Fill,ForeColor=Look.Muted},0,3);
        var sources=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};
        sample.Text="内置样例";canvas.Text="我的画布";sample.Checked=true;
        foreach(var b in new[]{sample,canvas}){b.AutoSize=true;b.ForeColor=Look.Ink;sources.Controls.Add(b);}
        detail.Controls.Add(sources,0,4);data.Dock=DockStyle.Fill;data.ForeColor=Look.Muted;data.AutoEllipsis=true;detail.Controls.Add(data,0,5);
        var args=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Margin=Padding.Empty};
        parameter.AutoSize=true;parameter.Margin=new Padding(0,5,9,0);args.Controls.Add(parameter);args.Controls.Add(value);
        detail.Controls.Add(args,0,6);
        Look.Button(run,true);run.Text="开始推演";run.BackColor=Look.Pale;run.ForeColor=Look.Ink;run.Dock=DockStyle.Fill;
        detail.Controls.Add(run,0,8);
        subject.SelectedIndexChanged+=(o,e)=>Fill(null);
        query.TextChanged+=(o,e)=>Fill(null);
        results.SelectedIndexChanged+=(o,e)=>Describe();
        sample.CheckedChanged+=(o,e)=>Describe();
        results.DoubleClick+=(o,e)=>{if(results.IndexFromPoint(results.PointToClient(Cursor.Position))>=0)Start();};
        run.Click+=(o,e)=>Start();
        subject.SelectedIndex=0;
        Fill(ExampleCatalog.All.First(x=>x.LessonId==current.lesson.id && x.Id!="basic"));
    }
    void DrawEntry(object sender,DrawItemEventArgs e){
        if(e.Index<0||e.Index>=results.Items.Count)return;
        var item=(ExampleEntry)results.Items[e.Index];var r=e.Bounds;
        bool selected=(e.State&DrawItemState.Selected)!=0;
        using(var b=new SolidBrush(selected?Look.Pale:Look.Card))e.Graphics.FillRectangle(b,r);
        if(selected)using(var b=new SolidBrush(Look.Accent))e.Graphics.FillRectangle(b,r.X,r.Y+7,3,r.Height-14);
        var flags=TextFormatFlags.Left|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix;
        TextRenderer.DrawText(e.Graphics,item.Title,listTitle,new Rectangle(r.X+12,r.Y+5,r.Width-17,25),Look.Ink,flags);
        TextRenderer.DrawText(e.Graphics,sessions[item.LessonId].lesson.title+"　/　P"+item.Page,listMeta,
            new Rectangle(r.X+12,r.Y+31,r.Width-17,22),selected?Look.Body:Look.Muted,flags);
    }
    void Fill(ExampleEntry preferred){
        string term=query.Text.Trim();var lesson=subject.SelectedItem as Lesson;
        var last=preferred??results.SelectedItem as ExampleEntry;
        results.BeginUpdate();results.Items.Clear();
        foreach(var entry in ExampleCatalog.All){
            if(lesson!=null&&lesson.id!=entry.LessonId)continue;
            string keywords=entry.Title+" "+entry.Description+" "+sessions[entry.LessonId].lesson.title+" P"+entry.Page+" "+entry.Id;
            if(term.Length==0||keywords.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0)results.Items.Add(entry);
        }
        if(results.Items.Count>0)results.SelectedIndex=last!=null&&results.Items.Contains(last)?results.Items.IndexOf(last):0;
        results.EndUpdate();Describe();
    }
    Session Source(ExampleEntry item){var s=sessions[item.LessonId];return sample.Checked?item.Sample(s.lesson):s;}
    static string Values(Session s){
        var m=s.m;IEnumerable<string> values;
        switch(s.lesson.id){
        case "list":
            bool cycle;var path=s.Reachable(out cycle);
            return path.Count==0?"head 为空":string.Join(" → ",path.Select(n=>n.value.ToString()))+(cycle?"　↻":"");
        case "graph":
            return (m.vertices-m.Removed.Count)+" 个顶点，"+(m.edges.Count(n=>n!=0)/2)+" 条边"+(s.selected>=0?"，起点 "+Model.Name(s.selected):"");
        case "queue":values=Enumerable.Range(0,m.count).Select(i=>m.values[(i+m.front)%8].ToString());break;
        case "hash":values=Enumerable.Range(0,7).Select(i=>m.used[i]==0?"·":m.values[i].ToString());break;
        case "bst":values=Enumerable.Range(1,m.count).Where(i=>m.missing[i]==0).Select(i=>m.values[i].ToString());break;
        default:values=Enumerable.Range(0,m.count).Where(i=>m.missing[i]==0).Select(i=>m.values[i].ToString());break;
        }
        return string.Join("　",values.DefaultIfEmpty("空"));
    }
    void Describe(){
        var item=results.SelectedItem as ExampleEntry;
        bool available=item!=null;run.Enabled=available;sample.Enabled=canvas.Enabled=available;
        chapter.Text=available?sessions[item.LessonId].lesson.title+"　/　王道 P"+item.Page:"";
        title.Text=available?item.Title:"没有匹配的实例";summary.Text=available?item.Description:"试试另一个关键词或选择全部实验。";
        data.Text=available?Values(Source(item)):"";value.Visible=parameter.Visible=false;
        if(!available)return;
        string label=ParameterLabel(item);
        if(label!=null){value.Value=sample.Checked?item.SuggestedValue:canvasValue;parameter.Text=label;value.Visible=parameter.Visible=true;}
    }
    static string ParameterLabel(ExampleEntry item){
        switch(item.Id){
        case "array.rotate":return "左移位数";case "queue.reverse":return "前 K 项";case "queue.josephus":return "报数步长";
        case "graph-distance":return "终点编号";
        case "list.reverse":case "list.cycle":case "stack.greater":case "hash.asl":case "bst-inorder":
        case "heap-sift-down":case "graph-dfs":case "sort-insertion":case "sort-quick":case "sort-merge":return null;
        case "basic":if(item.LessonId=="heap"||item.LessonId=="graph"||item.LessonId=="sort")return null;break;
        }
        return "输入数值";
    }
    void Start(){
        var entry=results.SelectedItem as ExampleEntry;if(entry==null)return;
        var source=Source(entry);
        using(var player=new CoursePlayer(source,entry.Build(source,value.Value),SelectedLanguage,SelectedSpeed)){
            player.ShowDialog(this);SelectedLanguage=player.LanguageIndex;SelectedSpeed=player.SpeedIndex;
        }
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(subject.DroppedDown)return base.ProcessCmdKey(ref msg,key);
        if(key==Keys.Escape){Close();return true;}
        if(key==(Keys.Control|Keys.F)){query.Focus();query.SelectAll();return true;}
        if(key==Keys.Enter && (query.Focused||results.Focused)){Start();return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
    protected override void Dispose(bool disposing){
        if(disposing){listTitle.Dispose();listMeta.Dispose();}
        base.Dispose(disposing);
    }
}
