using System.Linq;
public partial class Studio {
    // Derive the exercise position from the visible history so undo also rewinds it.
    void UpdatePractice(){
        hero.Step=0;
        if(!tutorial&&State.lesson.id=="list"){
            int progress=0;
            foreach(var action in State.actions.Take(State.pos)){
                if(progress==0 && action.name=="connect" && action.args[0]==0 && action.args[1]==2)progress=1;
                else if(progress==1 && action.name=="connect" && action.args[0]==0 && action.args[1]==-1)progress=2;
                else if(progress==2 && action.name=="connect" && action.args[0]==0 && action.args[1]==1)progress=3;
            }
            hero.Step=progress+1;
            if(progress==3)hero.Intro="练习完成。改变 next 只会改变路径，被跳过的节点依然留在画布上。";
            else if(State.m.Removed.Contains(0)||State.m.Removed.Contains(1)||State.m.Removed.Contains(2))
                {hero.Step=0;hero.Intro="自由编辑中。撤销删除或重置本节，可以接着做指针练习。";}
            else if(progress==0)hero.Intro="从 A 的 next 圆点拖到 C。沿着箭头走一遍，看看跳过了谁。";
            else if(progress==1)hero.Intro=State.m.Nodes[0].next==State.m.Nodes[2]?"点中 A → C 的弧线，按 Backspace 断开。C 还在吗？":"将 A 连回 C，再点中这条线按 Backspace（退格键）。";
            else hero.Intro="再从 A 的 next 拖到 B，看看从表头出发能走到哪里。";
        }
        if(!tutorial&&State.lesson.id=="array"){
            if(State.pos>0){
                var last=State.Last;
                if(last.name=="insertAt"||last.name=="appendValue")
                    hero.Intro="新值用橙色标出。点「分步回看」，观察从表尾往前写入的顺序。";
                else if(last.name=="eraseAt")
                    hero.Intro="删除时要从前往后移动。点「分步回看」，看看最后一个槽位发生了什么。";
                else hero.Intro="交换只改变两个位置的值。试试在表头插入一个数，比较两种操作的移动次数。";
            }
        }
        hero.Invalidate();
    }
}

