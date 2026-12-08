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
            if(progress==3)hero.Intro="练习完成。你已经用同一个 next 接口完成了改指向、断开和重新连接。";
            else if(State.m.Removed.Contains(0)||State.m.Removed.Contains(1)||State.m.Removed.Contains(2))
                {hero.Step=0;hero.Intro="自由编辑中。撤销删除或重置本节，可以接着做指针练习。";}
            else if(progress==0)hero.Intro="从 A 拖一条线到 C，看看遍历路径会跳过哪个节点。";
            else if(progress==1)hero.Intro=State.m.Nodes[0].next==State.m.Nodes[2]?"点中 A → C 的曲线，按 Backspace（退格键） 断开它，观察 C 是否还在。":"将 A 连回 C，再点中这条线按 Backspace（退格键）。";
            else hero.Intro="从 A 连到 B，练习重新设置前驱节点的 next。";
        }
        hero.Invalidate();
    }
}

