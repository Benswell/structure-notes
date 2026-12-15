using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public partial class Studio {
    readonly TableLayoutPanel dashboard=Grid(3,1),columns=Grid(1,2),examPane=Grid(1,2);
    readonly Button examButton=new StudioButton{Text="考研写法",Width=92,Margin=new Padding(0,2,5,0),AccessibleName="考研写法 C++"};
    readonly Button exportButton=new StudioButton{Width=116,Margin=new Padding(0,0,0,0)};
    readonly Button algorithmTab=new StudioButton{Text="算法 C++"},typesTab=new StudioButton{Text="类型定义"};
    readonly Button expandCode=new StudioButton{Text="展开代码"};
    readonly RichTextBox examSource=CodeBox(),examNote=CodeBox();
    readonly Label examTitle=LabelText("",11,true,Look.Ink),examStage=LabelText("",9.5f,true,Look.Accent);
    bool examMode=true,menuExam,showTypes,expandedCode;
    Lesson menuLesson;
    ExamSnippet snippet;

    void LayoutDashboard(){
        bool compact=dashboard.Height<430;
        bool tree=State!=null&&(State.lesson.id=="bst"||State.lesson.id=="heap"||State.lesson.id=="graph");
        bool expanded=expandedCode&&examMode;
        int ratio=expanded?0:compact?63:tree?62:dashboard.Height<510?56:52;
        if(examPane.ColumnStyles.Count==2){
            bool solo=expanded&&dashboard.Width<875;
            examPane.ColumnStyles[0].Width=solo?100:57;
            examPane.ColumnStyles[1].Width=solo?0:43;
            var right=examPane.GetControlFromPosition(1,0);
            if(right!=null)right.Visible=!solo;
        }
        dashboard.SuspendLayout();
        dashboard.RowStyles[0].Height=ratio;
        dashboard.RowStyles[1].Height=compact?46:50;
        dashboard.RowStyles[2].Height=100-ratio;
        dashboard.ResumeLayout();
    }
    void BuildExamPanels(){
        examPane.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,57));
        examPane.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,43));
        var left=Grid(2,1);Rows(left,41,-1);
        var row=Grid(1,4);
        foreach(int w in new[]{96,93,-1,92})row.ColumnStyles.Add(new ColumnStyle(w<0?SizeType.Percent:SizeType.Absolute,w<0?100:w));
        left.Controls.Add(row,0,0);row.Controls.Add(algorithmTab,0,0);row.Controls.Add(typesTab,1,0);row.Controls.Add(expandCode,3,0);
        foreach(var b in new[]{algorithmTab,typesTab,expandCode}){
            b.Dock=DockStyle.Fill;b.Margin=new Padding(0,1,5,8);Look.Button(b,false);
        }
        algorithmTab.Click+=delegate{showTypes=false;RenderSource();};
        typesTab.Click+=delegate{showTypes=true;RenderSource();};
        expandCode.Click+=delegate{
            expandedCode=!expandedCode;expandCode.Text=expandedCode?"收起代码":"展开代码";
            LayoutDashboard();
        };
        examSource.Font=mono;examSource.AccessibleName="考研算法参考代码";
        examSource.HandleCreated+=delegate{CodeTint.Apply(examSource);};
        left.Controls.Add(new ScrollPane(examSource),0,1);
        var leftCard=Surface.Wrap(left,new Padding(15,8,11,7));leftCard.Margin=new Padding(0,0,5,0);
        examPane.Controls.Add(leftCard,0,0);
        var right=Grid(2,1);Rows(right,42,-1);
        var heading=Grid(1,2);
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));heading.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,90));
        examTitle.AutoEllipsis=true;examStage.TextAlign=ContentAlignment.MiddleRight;
        heading.Controls.Add(examTitle,0,0);heading.Controls.Add(examStage,1,0);right.Controls.Add(heading,0,0);
        examNote.WordWrap=true;examNote.Font=ui;examNote.AccessibleName="函数调用与本步解析";
        right.Controls.Add(new ScrollPane(examNote),0,1);
        var rightCard=Surface.Wrap(right,new Padding(15,6,13,10));rightCard.Margin=new Padding(5,0,0,0);
        examPane.Controls.Add(rightCard,1,0);
    }
    static string ExamLabel(Lesson lesson,Operation op){
        if(lesson.id=="sort"||lesson.id=="search"){
            if(op.name=="appendValue")return "基础操作 · 尾插";
            if(op.name=="eraseAt")return "基础操作 · 删除";
            if(op.name=="bubbleStep")return "冒泡排序";
            if(op.name=="binaryStep")return "折半查找";
        }
        return op.label;
    }
    void SelectOperation(string name){
        updating=true;
        try{ops.SelectedIndex=Array.FindIndex(State.lesson.ops,o=>o.name==name);}
        finally{updating=false;}
    }
    void ShowCurrentExam(){
        bool insert=State.lesson.id=="array"&&board.HasNode&&State.m.count<32&&!board.Moving;
        var pending=insert?new Command("insertAt",State.selected,input.Value):null;
        string name=insert?pending.name:State.Last.name;
        if(State.lesson.id=="sort"&&State.pos==0)name="bubbleStep";
        SelectOperation(name);
        ShowExam(insert?ExamCode.Preview(State,pending):ExamCode.For(State,name));
    }
    void ShowExam(ExamSnippet item){
        snippet=item;
        if(string.IsNullOrEmpty(item.Types))showTypes=false;
        RenderSource();
        string note=item.Note;
        string stage=item.Stage;
        examTitle.Text=item.Title;
        examStage.Text=stage;examStage.ForeColor=stage=="操作预览"?CodeTint.Number:Look.Accent;
        if(examNote.Text==item.Call+"\n\n"+note)return;
        examNote.Text=item.Call+"\n\n"+note;
        examNote.SelectAll();examNote.SelectionFont=ui;examNote.SelectionColor=Look.Body;
        examNote.Select(0,item.Call.Length);examNote.SelectionFont=mono;examNote.SelectionColor=Look.Accent;
        examNote.Select(0,0);examNote.ScrollToCaret();
    }
    void RenderSource(){
        if(snippet==null)return;
        typesTab.Enabled=!string.IsNullOrEmpty(snippet.Types);
        Look.Button(typesTab,showTypes);Look.Button(algorithmTab,!showTypes);
        string code=showTypes?snippet.Types:snippet.Code;
        if(examSource.Text==code)return;
        examSource.Text=code;examSource.Select(0,0);
        CodeTint.Apply(examSource);examSource.ScrollToCaret();
    }
    void CopyExam(){
        if(snippet==null)return;
        try{
            Clipboard.SetText((snippet.Types+"\n\n"+snippet.Code).Trim().Replace("\n",Environment.NewLine));
            status.Text="已复制「"+snippet.Title+"」参考代码，不含 main。切换到具体语言可导出完整程序。";
        }catch(System.Runtime.InteropServices.ExternalException){
            status.Text="剪贴板正被占用，请稍后重试。";
        }
    }
}
