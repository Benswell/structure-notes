using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

public sealed class ExampleLibrary : DeskWindow {
    readonly Dictionary<string,Session> sessions;
    readonly int canvasValue;
    readonly FilterPicker subject=new FilterPicker{MenuIcon=Glyph.Lab};
    readonly TextBox query=new TextBox();
    readonly ListBox results=new ListBox();
    readonly RadioButton sample=new SourceChoice(),canvas=new SourceChoice();
    readonly Label chapter=new Label(),title=new Label(),summary=new Label(),data=new Label(),parameter=new Label();
    readonly ValueStepper value=new ValueStepper();
    readonly Button run=new StudioButton();
    readonly Label resultCount=new Label();
    readonly DataPreview preview=new DataPreview();
    readonly ToolTip help=new ToolTip();
    readonly Font listTitle=Look.Ui(11,FontStyle.Bold),listMeta=Look.Ui(9,FontStyle.Regular);
    public int SelectedLanguage {get;private set;}
    public int SelectedSpeed {get;private set;}

    public ExampleLibrary(Dictionary<string,Session> sessions,Lesson[] lessons,Session current,int canvasValue,int language,int speed)
        :this(sessions,lessons,current,canvasValue,language,speed,null){}

    public ExampleLibrary(Dictionary<string,Session> sessions,Lesson[] lessons,Session current,int canvasValue,int language,int speed,string preferredId){
        this.sessions=sessions;this.canvasValue=canvasValue;
        SelectedLanguage=Math.Max(0,Math.Min(3,language));SelectedSpeed=Math.Max(0,Math.Min(3,speed));
        Text="结构手记 · 课程实例库";StartPosition=FormStartPosition.CenterParent;
        Size=new Size(1000,675);MinimumSize=new Size(750,570);Font=Look.Ui(10,FontStyle.Regular);
        BackColor=Look.Page;ForeColor=Look.Ink;KeyPreview=true;
        var shell=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(20),RowCount=3,ColumnCount=1};
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute,54));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,45));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));Controls.Add(shell);
        var heading=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
        heading.Controls.Add(new Label{Text="课程实例库",Font=Look.Ui(19,FontStyle.Bold),ForeColor=Look.Ink,Dock=DockStyle.Fill});
        resultCount.Dock=DockStyle.Right;resultCount.Width=360;resultCount.TextAlign=ContentAlignment.MiddleRight;
        resultCount.Padding=new Padding(0,0,0,14);resultCount.ForeColor=Look.Muted;
        heading.Controls.Add(resultCount);shell.Controls.Add(heading,0,0);
        var filters=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,180));
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));shell.Controls.Add(filters,0,1);
        subject.AccessibleName="筛选实验";subject.DropDownStyle=ComboBoxStyle.DropDownList;subject.Dock=DockStyle.Top;
        subject.Items.Add("全部实验");subject.Items.AddRange(lessons);
        filters.Controls.Add(subject,0,0);
        query.AccessibleName="搜索算法、实验或分 P";query.BorderStyle=BorderStyle.None;query.BackColor=Look.ControlFill;query.ForeColor=Look.Ink;
        var searchBox=new SearchField{Dock=DockStyle.Top,Height=30,Padding=new Padding(32,5,10,4),Margin=new Padding(10,2,3,0)};
        var hint=new Label{Text="搜索算法、实验或分 P，例如「环入口」",Dock=DockStyle.Fill,BackColor=Look.ControlFill,ForeColor=Look.Muted,Cursor=Cursors.IBeam};
        hint.MouseDown+=(o,e)=>query.Focus();
        query.Dock=DockStyle.Fill;searchBox.Controls.Add(hint);searchBox.Controls.Add(query);
        searchBox.Controls.Add(new Label{Text="Ctrl + F",Dock=DockStyle.Right,TextAlign=ContentAlignment.MiddleRight,Width=75,BackColor=Look.ControlFill,ForeColor=Look.Muted});
        query.GotFocus+=(o,e)=>{hint.Visible=false;searchBox.Invalidate();};
        query.LostFocus+=(o,e)=>{hint.Visible=query.Text.Length==0;searchBox.Invalidate();};
        filters.Controls.Add(searchBox,1,0);
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,41));body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,59));shell.Controls.Add(body,0,2);
        results.AccessibleName="课程实例";results.Dock=DockStyle.Fill;results.BorderStyle=BorderStyle.None;results.BackColor=Look.Card;
        results.DrawMode=DrawMode.OwnerDrawFixed;results.ItemHeight=57;results.DrawItem+=DrawEntry;
        var list=Surface.Wrap(new ScrollPane(results),new Padding(8));list.Margin=new Padding(0,0,12,0);
        body.Controls.Add(list,0,0);
        var detail=new TableLayoutPanel{ColumnCount=1,RowCount=9,Dock=DockStyle.Fill,Margin=Padding.Empty};
        int[] regular={26,43,48,38,-1,33,38,6,46},compact={24,39,42,34,-1,30,35,4,42};
        foreach(int h in regular)detail.RowStyles.Add(new RowStyle(h<0?SizeType.Percent:SizeType.Absolute,h<0?100:h));
        detail.SizeChanged+=(o,e)=>{
            var heights=detail.Height<380?compact:regular;
            if(detail.RowStyles[0].Height==heights[0])return;
            detail.SuspendLayout();
            for(int i=0;i<heights.Length;i++)if(heights[i]>0)detail.RowStyles[i].Height=heights[i];
            detail.ResumeLayout();
        };
        body.Controls.Add(Surface.Wrap(detail,new Padding(20,18,20,16)),1,0);
        chapter.ForeColor=Look.Accent;chapter.Dock=DockStyle.Fill;detail.Controls.Add(chapter,0,0);
        title.Font=Look.Ui(16,FontStyle.Bold);title.AutoEllipsis=true;title.Dock=DockStyle.Fill;detail.Controls.Add(title,0,1);
        summary.ForeColor=Look.Body;summary.Dock=DockStyle.Fill;detail.Controls.Add(summary,0,2);
        var sources=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Margin=Padding.Empty};
        sources.Controls.Add(new Label{Text="演示数据",AutoSize=true,Margin=new Padding(3,6,14,0),ForeColor=Look.Muted});
        sample.Text="内置样例";canvas.Text="我的画布";sample.Checked=true;
        foreach(var b in new[]{sample,canvas}){b.Size=new Size(94,29);b.Cursor=Cursors.Hand;b.Margin=new Padding(0,1,5,0);sources.Controls.Add(b);}
        help.SetToolTip(canvas,"使用对应实验中的现有数据，推演不会修改画布。");
        detail.Controls.Add(sources,0,3);detail.Controls.Add(preview,0,4);
        data.Dock=DockStyle.Fill;data.TextAlign=ContentAlignment.MiddleCenter;data.ForeColor=Look.Muted;data.AutoEllipsis=true;detail.Controls.Add(data,0,5);
        var args=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Margin=Padding.Empty};
        parameter.AutoSize=true;parameter.Margin=new Padding(3,6,9,0);args.Controls.Add(parameter);args.Controls.Add(value);
        detail.Controls.Add(args,0,6);
        Look.Primary(run);run.Text="开始推演  →";run.Dock=DockStyle.Fill;
        detail.Controls.Add(run,0,8);
        subject.SelectedIndexChanged+=(o,e)=>Fill(null);
        query.TextChanged+=(o,e)=>{hint.Visible=!query.Focused&&query.Text.Length==0;Fill(null);};
        results.SelectedIndexChanged+=(o,e)=>Describe();
        sample.CheckedChanged+=(o,e)=>Describe();
        results.DoubleClick+=(o,e)=>{if(results.IndexFromPoint(results.PointToClient(Cursor.Position))>=0)Start();};
        run.Click+=(o,e)=>Start();
        subject.SelectedIndex=0;
        var lessonId=current.lesson.id;
        if(preferredId==null&&lessonId=="list")preferredId="list.cycle";
        var preferred=ExampleCatalog.All.FirstOrDefault(x=>x.Id==preferredId&&(x.Id!="basic"||x.LessonId==lessonId));
        Fill(preferred??ExampleCatalog.All.First(x=>x.LessonId==lessonId && x.Id!="basic"));
    }
    void DrawEntry(object sender,DrawItemEventArgs e){
        if(e.Index<0||e.Index>=results.Items.Count)return;
        var item=(ExampleEntry)results.Items[e.Index];var r=e.Bounds;
        bool selected=(e.State&DrawItemState.Selected)!=0;
        using(var b=new SolidBrush(Look.Card))e.Graphics.FillRectangle(b,r);
        if(selected){
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            using(var bg=new SolidBrush(Look.Pale))using(var rounded=Look.Round(new RectangleF(r.X,r.Y+1,r.Width-1,r.Height-2),13))e.Graphics.FillPath(bg,rounded);
            using(var b=new SolidBrush(Look.Accent))e.Graphics.FillRectangle(b,r.X,r.Y+10,3,r.Height-20);
        }
        var flags=TextFormatFlags.Left|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix;
        TextRenderer.DrawText(e.Graphics,item.Title,listTitle,new Rectangle(r.X+12,r.Y+5,r.Width-17,25),selected?Look.Accent:Look.Ink,flags);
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
        results.EndUpdate();
        resultCount.Text=results.Items.Count+" 个实例      ·      双击开始推演";
        Describe();
    }
    Session Source(ExampleEntry item){var s=sessions[item.LessonId];return sample.Checked?item.Sample(s.lesson):s;}
    void Describe(){
        var item=results.SelectedItem as ExampleEntry;
        bool available=item!=null;run.Enabled=available;sample.Enabled=canvas.Enabled=available;
        chapter.Text=available?sessions[item.LessonId].lesson.title+"　/　王道 P"+item.Page:"";
        title.Text=available?item.Title:"没有匹配的实例";summary.Text=available?item.Description:"试试另一个关键词或选择全部实验。";
        var source=available?Source(item):null;
        preview.Visible=available;data.Text=available?preview.Bind(source,item):"";
        help.SetToolTip(preview,available?preview.AccessibleDescription:"");
        value.Visible=parameter.Visible=false;
        if(!available)return;
        string label=ParameterLabel(item);
        if(label!=null){
            int initial=sample.Checked?item.SuggestedValue:canvasValue;
            if(item.Id=="graph-distance"&&(initial<0||initial>=source.m.vertices||source.m.Removed.Contains(initial)))
                initial=Enumerable.Range(0,source.m.vertices).Where(v=>!source.m.Removed.Contains(v)).DefaultIfEmpty(0).Last();
            value.Value=initial;parameter.ForeColor=Look.Body;parameter.Text=label;value.Visible=parameter.Visible=true;
        }else{
            parameter.ForeColor=Look.Accent;parameter.Text=Prompt(item);parameter.Visible=true;
        }
    }
    static string Prompt(ExampleEntry item){
        switch(item.Id){
        case "list.cycle":return "两指针第一次相遇时，一定在环入口吗？";
        case "list.reverse":return "改写 next 之前，需要保存哪个指针？";
        case "stack.greater":return "相等的元素也要弹出吗？";
        case "hash.asl":return "哪些键要探测多次才能找到？";
        case "bst-inorder":return "中序遍历时，哪个节点最先出栈？";
        case "heap-sift-down":return "两个孩子都更小时，应该和谁交换？";
        case "graph-dfs":return "什么时候需要退回上一个顶点？";
        case "sort-insertion":return "每轮结束后，哪一段已经有序？";
        case "sort-quick":return "第一轮划分后，枢轴会落在哪个位置？";
        case "sort-merge":return "下一轮归并时，每段的长度怎样变化？";
        }
        if(item.LessonId=="graph")return "哪些顶点会最先被加入队列？";
        if(item.LessonId=="heap")return "从当前节点回到根节点要走几步？";
        return "一趟冒泡后，哪个元素的位置能确定？";
    }
    static string ParameterLabel(ExampleEntry item){
        switch(item.Id){
        case "array.rotate":return "左移位数";case "queue.reverse":return "前 K 项";case "queue.josephus":return "报数步长";
        case "graph-distance":return "终点编号";
        case "list.reverse":case "list.cycle":case "stack.greater":case "hash.asl":case "bst-inorder":
        case "heap-sift-down":case "graph-dfs":case "sort-insertion":case "sort-quick":case "sort-merge":return null;
        case "basic":if(item.LessonId=="heap"||item.LessonId=="graph"||item.LessonId=="sort")return null;break;
        }
        if(item.Id=="after"||item.Id=="bst-insert"||item.Id=="heap-sift-up"||item.Id=="hash.insert")return "插入值";
        if(item.Id=="stack.base")return "十进制数";
        if(item.Id=="array.compact")return "删除值";
        if(item.LessonId=="queue"||item.LessonId=="stack")return "输入数值";
        return "查找值";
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
        if(disposing){listTitle.Dispose();listMeta.Dispose();help.Dispose();}
        base.Dispose(disposing);
    }

    sealed class SearchField : Panel {
        public SearchField(){DoubleBuffered=true;ResizeRedraw=true;}
        protected override void OnPaintBackground(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Look.Page);g.SmoothingMode=SmoothingMode.AntiAlias;
            Symbols.Box(g,new Rectangle(0,0,Width-1,Height-1),Look.ControlFill,12,ContainsFocus?Look.Accent:Look.RuleStrong);
            Symbols.Draw(g,Glyph.Search,17,Height/2f,Look.Muted,16);
        }
    }
    sealed class SourceChoice : RadioButton {
        bool hover;
        public SourceChoice(){AutoSize=false;DoubleBuffered=true;Appearance=Appearance.Button;FlatStyle=FlatStyle.Flat;}
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Look.Card);g.SmoothingMode=SmoothingMode.AntiAlias;
            Symbols.Box(g,new Rectangle(0,0,Width-1,Height-1),Checked?Look.Pale:hover?Look.Raised:Look.ControlFill,
                12,Focused&&ShowFocusCues?Look.Accent:Color.Transparent);
            TextRenderer.DrawText(g,Text,Font,ClientRectangle,!Enabled?Look.Disabled:Checked?Look.Accent:Look.Body,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
        }
    }

    // Show the actual input, including node identity and the target of a return edge.
    // Repeated values alone are insufficient to identify the entrance of a cycle.
    sealed class DataPreview : Control {
        readonly Font number=Look.Mono(13,FontStyle.Bold),key=Look.Ui(9,FontStyle.Regular);
        string[] values=new string[0],labels=new string[0];
        int entry=-1,selected=-1;
        bool chain;
        public DataPreview(){
            Dock=DockStyle.Fill;DoubleBuffered=true;ResizeRedraw=true;BackColor=Look.Card;
            AccessibleName="演示数据预览";
        }
        public string Bind(Session s,ExampleEntry item){
            var m=s.m;string id=item.LessonId,caption="";
            chain=id=="list";entry=selected=-1;
            if(chain){
                bool cycle;var nodes=s.Reachable(out cycle);
                values=nodes.Select(n=>n.value.ToString()).ToArray();
                labels=nodes.Select(n=>n.Name).ToArray();
                if(cycle)entry=nodes.IndexOf(nodes.Last().next);
                if(item.Id=="after")selected=nodes.FindIndex(n=>m.Nodes.IndexOf(n)==s.selected);
                caption=nodes.Count==0?"head 为空":cycle?
                    labels.Last()+" 的 next 指回 "+labels[entry]+"，形成环路":
                    "从 "+labels[0]+" 出发可访问 "+nodes.Count+" 个节点，最后指向空";
                if(item.Id=="after"&&s.selected>=0&&s.selected<m.Nodes.Count&&!m.Removed.Contains(s.selected))
                    caption="在节点 "+Model.Name(s.selected)+" 后插入新节点"+(selected<0?"（当前从 head 不可达）":"");
            }else{
                int length=id=="graph"?m.vertices:id=="hash"?7:m.count;
                var indices=Enumerable.Range(id=="bst"?1:0,length)
                    .Select(i=>id=="queue"?(i+m.front)%8:i)
                    .Where(i=>id=="graph"?!m.Removed.Contains(i):m.missing[i]==0).ToArray();
                labels=indices.Select(i=>i.ToString()).ToArray();
                values=indices.Select(i=>id=="graph"?Model.Name(i):id=="hash"&&m.used[i]==0?"·":m.values[i].ToString()).ToArray();
                switch(id){
                case "graph":
                    selected=Array.IndexOf(indices,s.selected);
                    caption=indices.Length+" 个顶点，"+(m.edges.Count(v=>v!=0)/2)+" 条边"+(selected<0?"":"，起点 "+values[selected]);break;
                case "bst":caption="按节点编号排列"+(m.root==0?"":"，根节点的值为 "+m.values[m.root]);break;
                case "heap":
                    if(item.Id=="basic")selected=Array.IndexOf(indices,s.selected);
                    caption="按堆数组下标排列"+(selected<0?"":"，从下标 "+s.selected+" 出发");break;
                case "hash":caption="按槽位编号排列，圆点表示空槽";break;
                case "stack":selected=indices.Length-1;caption=item.Id=="stack.base"?"演示开始时先清空工作栈":"从左到右依次为栈底到栈顶";break;
                case "queue":selected=0;caption="从队首到队尾排列，下方为实际槽位";break;
                default:caption=indices.Length+" 个元素，下标从 0 开始";break;
                }
            }
            AccessibleDescription=string.Join("   ",values.Select((v,i)=>labels[i]+" = "+v))+"   "+caption;
            Invalidate();return values.Length==0&&!chain?"当前结构为空":caption;
        }
        protected override void OnPaint(PaintEventArgs e){
            if(Width<24||Height<12)return;
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            Symbols.Box(g,new RectangleF(0,0,Width-1,Height-1),Look.Side,16,Color.Transparent);
            int n=values.Length,gap=chain?24:5;
            int w=Math.Min(chain?56:50,(Width-24+gap)/Math.Max(1,n)-gap);
            int h=Math.Min(40,Math.Max(26,Height-28-(entry>=0?28:0)));
            int top=(Height-h-20+(entry>=0?25:0))/2;
            int left=(Width-n*w-(n-1)*gap)/2;
            int needed=n==0?0:values.Max(v=>TextRenderer.MeasureText(v,number,Size.Empty,TextFormatFlags.NoPadding).Width)+6;
            if(n==0||w<Math.Max(23,needed)||top<(entry>=0?21:0)){
                string fallback=n==0?"空":string.Join(chain?" → ":"   ",values.Select((v,i)=>chain?labels[i]+"("+v+")":v));
                TextRenderer.DrawText(g,fallback,Font,new Rectangle(9,4,Width-18,Height-8),Look.Body,
                    TextFormatFlags.WordBreak|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
                return;
            }
            if(entry>=0){
                int from=left+(n-1)*(w+gap)+w/2,to=left+entry*(w+gap)+w/2;
                int rise=Math.Min(48,top+top/5);
                using(var p=new Pen(Look.Warn,2)){
                    p.EndCap=LineCap.ArrowAnchor;
                    if(from==to)g.DrawBezier(p,from+10,top,from+28,top-rise,to-28,top-rise,to-10,top);
                    else g.DrawBezier(p,from,top,from,top-rise,to,top-rise,to,top);
                }
            }
            const TextFormatFlags center=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine;
            for(int i=0;i<n;i++){
                int x=left+i*(w+gap);
                bool start=chain&&i==0;
                Color border=i==entry?Look.Warn:start||i==selected?Look.Accent:Look.RuleStrong;
                if(chain&&i+1<n)using(var p=new Pen(Look.Accent,2)){p.EndCap=LineCap.ArrowAnchor;g.DrawLine(p,x+w,top+h/2,x+w+gap-2,top+h/2);}
                using(var rect=Look.Round(new RectangleF(x,top,w,h),12))
                using(var fill=new SolidBrush(i==selected||start?Look.Pale:Look.ControlFill))
                using(var p=new Pen(border,1.4f)){g.FillPath(fill,rect);g.DrawPath(p,rect);}
                TextRenderer.DrawText(g,values[i],number,new Rectangle(x,top,w,h),Look.Ink,center);
                TextRenderer.DrawText(g,labels[i],key,new Rectangle(x,top+h+2,w,20),i==entry?Look.Warn:start||i==selected?Look.Accent:Look.Muted,center);
            }
        }
        protected override void Dispose(bool disposing){
            if(disposing){number.Dispose();key.Dispose();}
            base.Dispose(disposing);
        }
    }
}
