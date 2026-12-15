using System;
using System.Linq;
using System.Windows.Forms;

// Snapshot the storage after each assignment. A copied value can temporarily
// appear twice, and the physical last slot can exist outside the logical list.
public sealed class ShiftFrame {
    public int[] Slots;
    public int Length, Read=-1, Write=-1, Empty=-1;
}

public sealed partial class CourseExample {
    public bool IsShiftReview {get{return Steps.Count>0&&Steps[0].Shift!=null;}}

    public static CourseExample ReviewArray(Session source){
        if(source.lesson.id!="array"||source.pos<1)throw new ArgumentException("没有可回看的顺序表操作。");
        var last=source.Last;
        bool insert=last.name=="insertAt"||last.name=="appendValue";
        if(!insert&&last.name!="eraseAt")throw new ArgumentException("本步没有插入或删除。");
        var before=new Session(source.lesson);
        before.actions.AddRange(source.actions.Take(source.pos-1));
        before.pos=before.actions.Count;before.Replay();
        var sample=ExamCode.For(source,null);
        var result=new CourseExample{Page=10,Title=sample.Title+"   ·   "+sample.Call.Replace("ElemType e;\n","")};
        foreach(var line in sample.Code.Split('\n'))result.Rows.Add(new[]{line});
        int n=before.m.count;
        int index=last.name=="appendValue"?n:last.args[0];
        int[] a=before.m.values.Take(n+(insert?1:0)).ToArray();
        result.Snapshot("if (i < 1",a,n,-1,-1,"位序 i = "+(index+1)+"，对应 data["+index+"]。当前表长为 "+n+"。",insert?n:-1);
        if(insert){
            int value=last.args.Last();
            result.Snapshot("if (L.length == MaxSize",a,n,-1,-1,
                n==index?"表尾有空位，可以直接写入。":"从表尾向前拷贝，避免覆盖还没读过的元素。",n);
            for(int j=n;j>index;--j){
                a[j]=a[j-1];
                result.Snapshot("L.data[j] =",a,n,j-1,j,
                    "j = "+j+"，将 data["+(j-1)+"] 的 "+a[j]+" 复制到 data["+j+"]。原位置的值暂时保留。");
            }
            a[index]=value;
            result.Snapshot("L.data[i - 1] =",a,n,-1,index,"循环结束。把新值 "+value+" 写入 data["+index+"]。");
            result.Snapshot("++L.length",a,n+1,-1,-1,
                "表长从 "+n+" 增至 "+(n+1)+"，共右移 "+(n-index)+" 次。");
        }else{
            int removed=a[index];
            result.Snapshot("e = L.data",a,n,index,-1,"先用 e 保存将要删除的值 "+removed+"，再从前向后移动。");
            for(int j=index+1;j<n;++j){
                a[j-1]=a[j];
                result.Snapshot("L.data[j - 1] =",a,n,j,j-1,
                    "j = "+j+"，将 data["+j+"] 的 "+a[j]+" 复制到 data["+(j-1)+"]。");
            }
            result.Snapshot("--L.length",a,n-1,-1,-1,
                "表长从 "+n+" 减至 "+(n-1)+"，共左移 "+(n-index-1)+" 次。灰色槽位已在表长之外。");
        }
        return result;
    }
    void Snapshot(string statement,int[] a,int length,int read,int write,string note,int empty=-1){
        int row=Rows.FindIndex(r=>r[0].TrimStart().StartsWith(statement,StringComparison.Ordinal));
        if(row<0)throw new InvalidOperationException("缺少对应代码行 "+statement);
        At(row,-1,note);
        Steps.Last().Shift=new ShiftFrame{Slots=(int[])a.Clone(),Length=length,Read=read,Write=write,Empty=empty};
    }
}

public partial class Studio {
    void ReviewShifts(){
        using(var player=new CoursePlayer(State,CourseExample.ReviewArray(State),0,courseSpeed)){
            player.ShowDialog(full??(Form)this);
            courseSpeed=player.SpeedIndex;
        }
    }
}
