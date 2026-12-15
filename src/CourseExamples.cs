using System;
using System.Collections.Generic;
using System.Linq;

// Each row is a short statement in the current example. Aligned rows let the
// player retain the exact step on a language change.
public sealed class CourseStep {
    public int Row, Node;
    public ShiftFrame Shift;
    public string Note;
    public Command[] Edits;
    public string[] VertexLabels;
    // Inclusive bounds; a pair highlights only its two endpoints.
    public int FocusStart=-1, FocusEnd=-1;
    public bool Pair;
    public bool Focused(int i){
        return i>=0 && (Pair ? i==FocusStart || i==FocusEnd : i>=FocusStart && i<=FocusEnd);
    }
}
public sealed partial class CourseExample {
    public string Title;
    public int Page;
    public readonly List<string[]> Rows=new List<string[]>();
    public readonly List<CourseStep> Steps=new List<CourseStep>();
    void Row(string c,string python,string java=null,string cpp=null){
        Rows.Add(new[]{c,cpp??c,java??c,python});
    }
    void At(int row,int node,string note,params Command[] edits){
        Steps.Add(new CourseStep{Row=row,Node=node,Note=note,Edits=edits});
    }
    void Focus(int lo,int hi,bool pair=false){
        CourseStep step=Steps[Steps.Count-1];
        step.FocusStart=lo;step.FocusEnd=hi;step.Pair=pair;
    }
    static string ValueAt(Model m,int i){return "["+i+"] 的值 "+m.values[i];}
    public static CourseExample Build(Session s,int value,int variant){
        var e=new CourseExample();var m=s.m;string id=s.lesson.id;
        switch(id){
        case "list":
            if(variant==1)e.InsertAfter(s,value);else e.ListFind(s,value);break;
        case "array":e.ArrayFind(m,value);break;
        case "stack":e.PushStack(m,value);break;
        case "queue":e.Enqueue(m,value);break;
        case "hash":e.HashFind(m,value);break;
        case "bst":e.TreeFind(m,value);break;
        case "heap":e.HeapPath(m,s.selected);break;
        case "graph":e.Breadth(s);break;
        case "sort":e.Bubble(m);break;
        case "search":e.Binary(m,value);break;
        default:throw new ArgumentException(id);
        }
        return e;
    }
    void ListFind(Session s,int key){
        Title="按值查找";Page=14;
        Row("Node *p = head;","p = head","Node p = head;");
        Row("while (p != NULL) {","while p is not None:","while (p != null) {","while (p != nullptr) {");
        Row("    if (p->value == key) return p;","    if p.value == key: return p","    if (p.value == key) return p;");
        Row("    p = p->next;","    p = p.next","    p = p.next;");
        Row("}","");Row("return NULL;","return None","return null;","return nullptr;");
        bool cycle;var path=s.Reachable(out cycle);
        At(0,path.Count==0?-1:s.m.Nodes.IndexOf(path[0]),"从 head 开始，查找 "+key+"。");
        foreach(var n in path){
            int i=s.m.Nodes.IndexOf(n);
            At(2,i,"比较节点 "+n.Name+" 的 "+n.value+" 和 "+key+"。");
            if(n.value==key){At(2,i,"相等，返回节点 "+n.Name+"。");return;}
            At(3,n.next==null?-1:s.m.Nodes.IndexOf(n.next),"顺着 "+n.Name+" 的 next 移动。");
        }
        if(cycle)At(1,-1,"演示在重复节点处暂停。这个循环用于无环链表，当前连线会使它一直循环。");
        else At(5,-1,"指针为空，未找到目标。");
    }
    void InsertAfter(Session s,int value){
        Title="在指定节点后插入";Page=13;
        Row("Node *q = makeNode(value);","q = makeNode(value)","Node q = makeNode(value);");
        Row("q->next = p->next;","q.next = p.next","q.next = p.next;");
        Row("p->next = q;","p.next = q","p.next = q;");
        var m=s.m;int parent=s.selected;
        if(parent<0 || parent>=m.Nodes.Count || m.Removed.Contains(parent) || m.Nodes.Count>=32){
            At(0,-1,"需要一个已有节点和一个空余名额。请返回画布选择节点或重置本节。");return;
        }
        int created=m.Nodes.Count,after=m.Nodes.IndexOf(m.Nodes[parent].next);
        At(0,parent,"p 指向 "+Model.Name(parent)+"，输入值为 "+value+"。");
        At(0,created,"创建新节点 "+Model.Name(created)+"。",new Command("makeNode",value));
        At(1,created,"先让新节点接住原来的后继 "+(after<0?"NULL":Model.Name(after))+"。",new Command("connect",created,after));
        At(2,parent,"再修改 p 的 next，新节点接入链表。",new Command("connect",parent,created));
    }
    void ArrayFind(Model m,int key){
        Title="顺序查找";Page=11;
        Row("for (int i = 0; i < count; i++) {","for i in range(count):");
        Row("    if (values[i] == key) return i;","    if values[i] == key: return i");
        Row("}","");Row("return -1;","return -1");
        At(0,-1,"从下标 0 开始查找 "+key+"。");
        for(int i=0;i<m.count;i++){bool hit=m.values[i]==key;
            At(1,i,ValueAt(m,i)+(hit?" 等于目标，返回下标 "+i+"。":" 与目标不同，继续。"));if(hit)return;}
        At(3,-1,"遍历结束，返回 -1。");
    }
    void PushStack(Model m,int value){
        Title="顺序栈入栈";Page=21;
        Row("if (count == 32) return;","if count == 32: return");
        Row("values[count] = value;","values[count] = value");
        Row("count++;","count += 1");
        At(0,m.count-1,m.count==32?"栈已满，结束。":"当前栈长 "+m.count+"，可以入栈。");
        if(m.count==32)return;
        At(1,m.count-1,"在下标 "+m.count+" 写入 "+value+"。");
        At(2,m.count,"栈长加一，新栈顶为 "+value+"。",new Command("push",value));
    }
    void Enqueue(Model m,int value){
        Title="循环队列入队";Page=24;
        Row("if (count == 8) return;","if count == 8: return");
        Row("int rear = (front + count) % 8;","rear = (front + count) % 8");
        Row("values[rear] = value;","values[rear] = value");Row("count++;","count += 1");
        At(0,m.front,m.count==8?"8 个位置都已占用。":"用 count 区分队满和队空。");
        if(m.count==8)return;int tail=(m.front+m.count)%8;
        At(1,tail,"("+m.front+" + "+m.count+") % 8 = "+tail+"。");
        At(2,tail,"把 "+value+" 写到队尾槽位。");
        At(3,tail,"长度变为 "+(m.count+1)+"，队首保持原位。",new Command("enqueue",value));
    }
    void HashFind(Model m,int key){
        Title="线性探测查找";Page=88;
        Row("int i = ((key % 7) + 7) % 7;","i = key % 7");
        Row("for (int n = 0; n < 7; n++) {","for n in range(7):");
        Row("    if (!used[i]) break;","    if not used[i]: break","    if (used[i] == 0) break;");
        Row("    if (values[i] == key) return i;","    if values[i] == key: return i");
        Row("    i = (i + 1) % 7;","    i = (i + 1) % 7");Row("}","");Row("return -1;","return -1");
        int i=((key%7)+7)%7;At(0,i,"键 "+key+" 的初始地址是 "+i+"。");
        for(int n=0;n<7;n++){
            if(m.used[i]==0){At(2,i,"遇到空槽，停止探测。");break;}
            At(3,i,ValueAt(m,i)+(m.values[i]==key?"，命中。":"，发生冲突。"));
            if(m.values[i]==key)return;i=(i+1)%7;At(4,i,"转到下一个地址 "+i+"。");
        }
        At(6,-1,"查找失败，返回 -1。");
    }
    void TreeFind(Model m,int key){
        Title="二叉排序树查找";Page=76;
        Row("int p = root;","p = root");Row("while (p != 0) {","while p != 0:");
        Row("    if (values[p] == key) return p;","    if values[p] == key: return p");
        Row("    if (key < values[p]) p = left[p];","    if key < values[p]: p = left[p]");
        Row("    else p = right[p];","    else: p = right[p]");Row("}","");Row("return 0;","return 0");
        int p=m.root;At(0,p==0?-1:p,"从根开始查找 "+key+"。");
        if(m.editing!=0){At(0,-1,"当前画布已拆开。请先重建搜索树，再运行有序查找。");return;}
        while(p!=0){int v=m.values[p];At(2,p,ValueAt(m,p)+(v==key?"，命中。":"，继续比较。"));
            if(v==key)return;bool left=key<v;p=left?m.left[p]:m.right[p];At(left?3:4,p==0?-1:p,left?"目标更小，转向左孩子。":"目标更大，转向右孩子。");}
        At(6,-1,"对应孩子为空，查找结束。");
    }
    void HeapPath(Model m,int selected){
        Title="沿双亲下标回到堆顶";Page=96;
        Row("int i = start;","i = start");Row("while (i > 0) {","while i > 0:");
        Row("    i = (i - 1) / 2;","    i = (i - 1) // 2");Row("}","");
        if(m.count==0||m.editing!=0){At(0,-1,"请先插入元素或重建堆。");return;}
        int i=selected>=0&&selected<m.count?selected:m.count-1;
        At(0,i,"从 "+ValueAt(m,i)+" 出发，数组下标从 0 开始。");
        while(i>0){int old=i;i=(i-1)/2;At(2,i,"("+old+" − 1) / 2 取整，双亲下标是 "+i+"。");}
        At(1,0,"已到堆顶，值为 "+m.values[0]+"。");
    }
    void Breadth(Session s){
        Title="广度优先遍历";Page=63;
        Row("mark(start); enqueue(start);","mark(start); enqueue(start)");
        Row("while (!empty()) {","while not empty():");
        Row("    int v = dequeue();","    v = dequeue()");
        Row("    visit(v);","    visit(v)");
        Row("    for (int w = 0; w < vertices; w++) {","    for w in range(vertices):");
        Row("        if (adjacent(v,w) && !marked(w)) {","        if adjacent(v,w) and not marked(w):");
        Row("            mark(w); enqueue(w);","            mark(w); enqueue(w)");Row("        }","");Row("    }","");Row("}","");
        int root=s.selected;if(root<0||s.m.Removed.Contains(root)){At(0,-1,"请先创建并选择起点。");return;}
        var q=new Queue<int>();var seen=new HashSet<int>();q.Enqueue(root);seen.Add(root);
        At(0,root,"标记起点 "+Model.Name(root)+" 并入队。队列先进先出。");
        while(q.Count>0){int v=q.Dequeue();At(3,v,"访问 "+Model.Name(v)+"。");
            for(int w=0;w<s.m.vertices;w++)if(s.m.edges[16*v+w]!=0 && seen.Add(w)){
                q.Enqueue(w);At(6,w,"首次发现 "+Model.Name(w)+"，队列为 "+string.Join("、",q.Select(Model.Name))+"。");}}
        At(1,-1,"队列为空，本连通分量遍历完毕。");
    }
    void Bubble(Model m){
        Title="一趟冒泡";Page=93;
        Row("for (int i = 0; i + 1 < count; i++) {","for i in range(count - 1):");
        Row("    if (values[i] > values[i+1]) {","    if values[i] > values[i+1]:");
        Row("        swapAt(i, i+1);","        values[i], values[i+1] = values[i+1], values[i]");
        Row("    }","");Row("}","");
        var a=(int[])m.values.Clone();At(0,-1,"逐对比较，让较大的值向右移动。");
        for(int i=0;i+1<m.count;i++){At(1,i,"比较 "+a[i]+" 和 "+a[i+1]+"。");Focus(i,i+1);
            if(a[i]>a[i+1]){int v=a[i];a[i]=a[i+1];a[i+1]=v;
                At(2,i+1,"交换相邻元素，"+v+" 向右移动一格。",new Command("swapAt",i,i+1));Focus(i,i+1);}}
        At(0,m.count-1,m.count==0?"顺序表为空。":"这一趟结束，最大值已经到达末尾。");
        Focus(m.count-1,m.count-1);
    }
    void Binary(Model m,int key){
        Title="折半查找";Page=74;
        Row("int low = 0, high = count - 1;","low, high = 0, count - 1");Row("while (low <= high) {","while low <= high:");
        Row("    int mid = (low + high) / 2;","    mid = (low + high) // 2");
        Row("    if (values[mid] == key) return mid;","    if values[mid] == key: return mid");
        Row("    if (values[mid] < key) low = mid + 1;","    if values[mid] < key: low = mid + 1");
        Row("    else high = mid - 1;","    else: high = mid - 1");Row("}","");Row("return -1;","return -1");
        int lo=0,hi=m.count-1;At(0,-1,"在升序表中查找 "+key+"。");Focus(lo,hi);
        while(lo<=hi){int mid=(lo+hi)/2;At(2,mid,"区间 ["+lo+", "+hi+"] 的中点是 "+mid+"，值为 "+m.values[mid]+"。");Focus(lo,hi);
            if(m.values[mid]==key){At(3,mid,"相等，返回下标 "+mid+"。");Focus(mid,mid);return;}
            if(m.values[mid]<key){lo=mid+1;At(4,mid,"中点的值较小，下一轮 low = "+lo+"。");}
            else{hi=mid-1;At(5,mid,"中点的值较大，下一轮 high = "+hi+"。");}
            Focus(lo,hi);
        }
        At(7,-1,"区间为空，目标不存在。");
    }
}
