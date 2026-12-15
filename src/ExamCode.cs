using System;
using System.Linq;

// Original 408-style C++11 examples. Types + Code form a complete translation
// unit without main. Call assumes existing classroom variables (L, S, Q, ...).
public sealed class ExamSnippet {
    public string Title, Types, Code, Call, Note, Stage;
}

public static class ExamCode {
    public static ExamSnippet For(Session s, string op) {
        if(s==null)throw new ArgumentNullException("s");
        bool sortStart=s.lesson.id=="sort"&&s.pos==0;
        op=op??(sortStart?"bubbleStep":s.Last.name);
        bool actual=sortStart?op=="bubbleStep":op==s.Last.name;
        return Build(new Step(s,op,actual?s.Last:null,false));
    }

    public static ExamSnippet Preview(Session s, Command pending) {
        if(s==null)throw new ArgumentNullException("s");
        if(pending==null)throw new ArgumentNullException("pending");
        return Build(new Step(s,pending.name,pending,true));
    }

    // Never replay or mutate a live canvas to calculate preview text.
    sealed class Step {
        public readonly Session S;
        public readonly string Op;
        public readonly int[] Args;
        public readonly bool Pending;
        public Model M {get{return S.m;}}
        public bool Actual {get{return Args!=null&&!Pending;}}
        public Step(Session s,string op,Command cmd,bool pending){
            S=s;Op=op;Args=cmd==null?null:cmd.args??new int[0];Pending=pending;
        }
        public bool Has(int i){return Args!=null&&i>=0&&i<Args.Length;}
        public string Arg(int i,string symbol,int delta=0){return Has(i)?(Args[i]+delta).ToString():symbol;}
        public string NodeAt(int i,string symbol){
            return !Has(i)?symbol:Args[i]<0?"nullptr":Pointer(Args[i]);
        }
        // L denotes the head pointer; a twelfth node can also be labelled L.
        public static string Pointer(int i){return i==11?"nodeL":Model.Name(i);}
        public ExamSnippet Show(string title,string types,string code,string call,string note){
            string stage=Args==null?"函数示例":Pending?"操作预览":S.pos==0?"初始状态":"本步结果";
            return new ExamSnippet{Title=title,Types=types,Code=code,Call=call,Note=note,Stage=stage};
        }
    }

    const string Element="typedef int ElemType;\nconst int MaxSize = 32;\n";
    const string Seq=Element+@"typedef struct {
    ElemType data[MaxSize];
    int length;
} SqList;";
    const string ListInsert=@"bool ListInsert(SqList &L, int i, ElemType e) {
    if (i < 1 || i > L.length + 1) return false;
    if (L.length == MaxSize) return false;
    for (int j = L.length; j >= i; --j)
        L.data[j] = L.data[j - 1];
    L.data[i - 1] = e;
    ++L.length;
    return true;
}";
    const string ListDelete=@"bool ListDelete(SqList &L, int i, ElemType &e) {
    if (i < 1 || i > L.length) return false;
    e = L.data[i - 1];
    for (int j = i; j < L.length; ++j)
        L.data[j - 1] = L.data[j];
    --L.length;
    return true;
}";

    static ExamSnippet Build(Step t) {
        switch(t.S.lesson.id){
        case "list":return Linked(t);
        case "array":return ArrayOp(t);
        case "stack":return StackOp(t);
        case "queue":return QueueOp(t);
        case "hash":return HashOp(t);
        case "bst":return TreeOp(t);
        case "heap":return HeapOp(t);
        case "graph":return GraphOp(t);
        case "sort":return SortOp(t);
        case "search":return SearchOp(t);
        default:return Other(t);
        }
    }
    static ExamSnippet Other(Step t){
        return t.Show("画布扩展","","// 此操作只在实验画布中提供。","// "+t.Op,
            "切换到实验语言可查看具体实现。");
    }

    static ExamSnippet ArrayOp(Step t) {
        string extra=t.S.lesson.id=="sort"?"\n画布还会从第一趟重新比较。":
            t.S.lesson.id=="search"?"\n画布还会重置查找区间。":"";
        switch(t.Op){
        case "appendValue":case "appendSort":case "insertAt":{
            bool append=t.Op!="insertAt";
            int n=t.M.count-(t.Actual?1:0);
            int index=append?n:t.Has(0)?t.Args[0]:-1;
            string i=append?"L.length + 1":"i";
            string note="位序从 1 开始，第 i 个元素在 data[i - 1]。\n插入前从表尾往前搬，避免覆盖旧值。";
            if(t.Args!=null){
                i=(index+1).ToString();
                if(index<0||index>n)note="插入位序应在 1 到 "+(n+1)+" 之间。";
                else if(n>=32)note="表已满，插入失败。先删除一个元素。";
                else{
                    int moves=n-index;
                    note="位序 "+i+" 对应下标 "+index+"。\n";
                    if(moves==0)note+="表尾插入，无需移动元素。";
                    else{
                        var data=t.M.values.Skip(index+(t.Actual?1:0)).Take(moves).Reverse();
                        note+=(moves<=5?string.Join("、",data)+" 依次右移。":"从后往前右移 "+moves+" 个元素。");
                    }
                    note+="\n表长 "+n+" → "+(n+1)+"，共移动 "+moves+" 次。";
                }
            }
            return t.Show(append?"顺序表尾插":"顺序表插入",Seq,ListInsert,
                "ListInsert(L, "+i+", "+t.Arg(append?0:1,"e")+");",note+extra);
        }
        case "eraseAt":case "eraseSort":case "eraseSearch":{
            string note="先用 e 保存被删元素，再从前往后左移。\n合法位序为 1 到表长。";
            if(t.Has(0)){
                int n=t.M.count+(t.Actual?1:0),j=t.Args[0];
                note=j<0||j>=n?"删除位置超出有效范围。":
                    "位序 "+(j+1)+" 对应下标 "+j+"。\n先保存被删元素，再依次左移 "+(n-1-j)+" 个元素。\n表长 "+n+" → "+(n-1)+"。";
            }
            return t.Show("顺序表删除",Seq,ListDelete,
                "ElemType e;\nListDelete(L, "+t.Arg(0,"i",1)+", e);",note+extra);
        }
        case "swapAt":return t.Show("按位交换",Seq,@"bool SwapList(SqList &L, int i, int j) {
    if (i < 1 || i > L.length) return false;
    if (j < 1 || j > L.length) return false;
    ElemType tmp = L.data[i - 1];
    L.data[i - 1] = L.data[j - 1];
    L.data[j - 1] = tmp;
    return true;
}","SwapList(L, "+t.Arg(0,"i",1)+", "+t.Arg(1,"j",1)+");",
            "交换两个位序的值，表长不变。\n画布下标 "+t.Arg(0,"i - 1")+"、"+t.Arg(1,"j - 1")+" 对应位序 "+t.Arg(0,"i",1)+"、"+t.Arg(1,"j",1)+"。");
        default:return Other(t);
        }
    }

    const string ListTypes=@"#include <new>
typedef int ElemType;
typedef struct LNode {
    ElemType data;
    LNode *next;
} LNode, *LinkList;";
    const string CycleTest=@"bool HasCycle(LinkList L) {
    LNode *slow = L, *fast = L;
    while (fast && fast->next) {
        slow = slow->next;
        fast = fast->next->next;
        if (slow == fast) return true;
    }
    return false;
}";
    static ExamSnippet Linked(Step t) {
        string p=t.NodeAt(0,"p"),q=t.NodeAt(1,"q");
        switch(t.Op){
        case "makeNode":return t.Show("创建结点",ListTypes,@"LNode *NewNode(ElemType e) {
    return new (std::nothrow) LNode{e, nullptr};
}","LNode *"+(t.Args==null?"p":Step.Pointer(t.M.Nodes.Count-(t.Actual?1:0)))+" = NewNode("+t.Arg(0,"e")+");",
            "分配失败时返回 nullptr。\n新结点的 next 为空，连入链表后才能从表头访问。");
        case "setHead":return t.Show("设置头指针",ListTypes,@"void SetHead(LinkList &L, LNode *p) {
    L = p;
}","SetHead(L, "+p+");",
            "本画布使用不带头结点的单链表。L 对应 head，指向首个数据结点。\n若题目另设头结点，首个数据结点是 L->next。");
        case "connect":{
            string note="只改变前驱的 next，不释放原后继。";
            if(t.Actual){
                note+="\n"+t.S.Summary();
                bool loop;
                var reachable=t.S.Reachable(out loop);
                var skipped=t.M.Nodes.Where((node,i)=>!t.M.Removed.Contains(i)&&!reachable.Contains(node)).ToArray();
                if(skipped.Length>0)note+="\n从表头走不到 "+(skipped.Length<=4?
                    string.Join("、",skipped.Select(n=>n.Name)):skipped.Length+" 个结点")+(skipped.Length==1?"，这个结点仍在画布上。":"，这些结点仍在画布上。");
            }
            return t.Show("修改后继指针",ListTypes,@"bool LinkNext(LNode *p, LNode *q) {
    if (!p) return false;
    p->next = q;
    return true;
}","LinkNext("+p+", "+q+");",note);
        }
        case "insertAfter":{
            string item=t.NodeAt(1,"s");
            string call="InsertNextNode("+p+", "+item+");";
            if(t.Actual&&t.Has(1)&&t.S.pos>=2&&t.S.actions[t.S.pos-2].name=="makeNode"
                    &&t.Args[1]==t.M.Nodes.Count-1){
                call="LNode *"+item+" = new (std::nothrow) LNode{"+t.M.Nodes[t.Args[1]].value+", nullptr};\n"+call;
            }
            return t.Show("指定结点后插",ListTypes,@"bool InsertNextNode(LNode *p, LNode *s) {
    if (!p || !s || p == s) return false;
    s->next = p->next;
    p->next = s;
    return true;
}",call,
            "s 是已分配的独立新结点。先把原后继交给 s，再让 p 指向 s。\n已知 p 时只需两次改链，时间 O(1)。");
        }
        case "skipNext":return t.Show("跳过后继",ListTypes,@"bool SkipNext(LNode *p) {
    if (!p || !p->next) return false;
    LNode *q = p->next;
    p->next = q->next;
    return true;
}","SkipNext("+p+");",
            "画布保留被跳过的结点，其他指针仍可能指向它。\n常规单链表删除题还要保存数据并按分配方式释放结点。");
        case "reverseList":return t.Show("单链表原地逆置",ListTypes+"\n\n"+CycleTest,@"bool ReverseList(LinkList &L) {
    if (HasCycle(L)) return false;
    LNode *pre = nullptr, *p = L;
    while (p) {
        LNode *q = p->next;
        p->next = pre;
        pre = p;
        p = q;
    }
    L = pre;
    return true;
}","ReverseList(L);","无头结点。q 暂存未处理的后缀，pre 指向已逆置的前缀。\n只处理从 L 可达的结点，有环时先断环。");
        case "removeNode":return t.Show("画布扩展 · 移除结点",ListTypes,@"bool RemoveNode(LinkList &L, LNode *a[], int n, int i) {
    if (i < 0 || i >= n || !a[i]) return false;
    LNode *q = a[i];
    for (int j = 0; j < n; ++j)
        if (a[j] && a[j]->next == q)
            a[j]->next = nullptr;
    if (L == q) L = nullptr;
    a[i] = nullptr;
    delete q;
    return true;
}","RemoveNode(L, a, n, "+t.Arg(0,"i")+");",
            "a 按画布编号保存用 new 创建的结点指针。移除 "+p+" 时断开所有指向它的边。\n若要保留后继链，先把前驱接到后继。");
        default:return Other(t);
        }
    }

    const string Stack=Element+@"typedef struct {
    ElemType data[MaxSize];
    int top;  // 空栈时为 -1
} SqStack;";
    static ExamSnippet StackOp(Step t){
        string top="栈顶下标 top = 元素个数 − 1。";
        if(t.Actual)top+="\n当前 top = "+(t.M.count-1)+"。";
        string result=t.Actual&&t.M.Result.HasValue?"本次 e = "+t.M.Result+"。\n":"";
        switch(t.Op){
        case "push":return t.Show("顺序栈入栈",Stack,@"bool Push(SqStack &S, ElemType x) {
    if (S.top == MaxSize - 1) return false;
    S.data[++S.top] = x;
    return true;
}","Push(S, "+t.Arg(0,"x")+");","先判满，再将 top 加 1 后写入。\n"+top);
        case "pop":return t.Show("顺序栈出栈",Stack,@"bool Pop(SqStack &S, ElemType &e) {
    if (S.top == -1) return false;
    e = S.data[S.top--];
    return true;
}","ElemType e;\nPop(S, e);",result+"先取栈顶，再将 top 减 1。\n"+top);
        case "peek":return t.Show("读取栈顶",Stack,@"bool GetTop(const SqStack &S, ElemType &e) {
    if (S.top == -1) return false;
    e = S.data[S.top];
    return true;
}","ElemType e;\nGetTop(S, e);",result+"只读栈顶，不修改 top。\n"+top);
        case "eraseAt":return t.Show("画布扩展 · 栈内删除",Stack,@"bool EraseAt(SqStack &S, int j) {
    if (j < 0 || j > S.top) return false;
    for (; j < S.top; ++j)
        S.data[j] = S.data[j + 1];
    --S.top;
    return true;
}","EraseAt(S, "+t.Arg(0,"j")+");","这里用实际下标 j 删除元素。只允许标准栈操作时，应先弹出它上方的元素。");
        default:return Other(t);
        }
    }

    const string Queue=@"typedef int ElemType;
const int MaxSize = 8;
typedef struct {
    ElemType data[MaxSize];
    int front, rear, size;  // 均初始化为 0
} SqQueue;";
    static ExamSnippet QueueOp(Step t){
        string state="\n计数法可用满 8 格。若留一个空槽，判满用 (rear + 1) % MaxSize == front。";
        if(t.Actual)state="\n当前 front = "+t.M.front+"，rear = "+((t.M.front+t.M.count)%8)+"，size = "+t.M.count+"。"+state;
        string result=t.Actual&&t.M.Result.HasValue?"本次 e = "+t.M.Result+"。":"";
        switch(t.Op){
        case "enqueue":return t.Show("循环队列入队",Queue,@"bool EnQueue(SqQueue &Q, ElemType x) {
    if (Q.size == MaxSize) return false;
    Q.data[Q.rear] = x;
    Q.rear = (Q.rear + 1) % MaxSize;
    ++Q.size;
    return true;
}","EnQueue(Q, "+t.Arg(0,"x")+");","rear 指向下次写入的槽位，写入后循环前进。"+state);
        case "dequeue":return t.Show("循环队列出队",Queue,@"bool DeQueue(SqQueue &Q, ElemType &e) {
    if (Q.size == 0) return false;
    e = Q.data[Q.front];
    Q.front = (Q.front + 1) % MaxSize;
    --Q.size;
    return true;
}","ElemType e;\nDeQueue(Q, e);",result+"读出队首，front 循环前进。"+state);
        case "frontValue":return t.Show("读取队首",Queue,@"bool GetHead(const SqQueue &Q, ElemType &e) {
    if (Q.size == 0) return false;
    e = Q.data[Q.front];
    return true;
}","ElemType e;\nGetHead(Q, e);",result+"读队首时前后指针均不动。"+state);
        case "eraseQueueAt":return t.Show("画布扩展 · 队内删除",Queue,@"bool EraseSlot(SqQueue &Q, int j) {
    if (j < 0 || j >= MaxSize) return false;
    int k = (j - Q.front + MaxSize) % MaxSize;
    if (k >= Q.size) return false;
    for (; k + 1 < Q.size; ++k) {
        int p = (Q.front + k) % MaxSize;
        Q.data[p] = Q.data[(p + 1) % MaxSize];
    }
    Q.rear = (Q.rear + MaxSize - 1) % MaxSize;
    --Q.size;
    return true;
}","EraseSlot(Q, "+t.Arg(0,"j")+");","按物理槽号删除并依次补位。标准出队只能删除队首。");
        default:return Other(t);
        }
    }

    const string Hash=@"const int MaxSize = 7;
typedef struct {
    int key[MaxSize], count;
    bool used[MaxSize];
} HashTable;  // 空表用 HashTable H{};
int Hash(int k) {
    return (k % MaxSize + MaxSize) % MaxSize;
}";
    const string InsertHash=@"int InsertHash(HashTable &H, int k) {
    int p = Hash(k);
    for (int i = 0; i < MaxSize; ++i) {
        if (!H.used[p]) {
            H.used[p] = true;
            H.key[p] = k;
            ++H.count;
            return p;
        }
        if (H.key[p] == k) return p;
        p = (p + 1) % MaxSize;
    }
    return -1;
}";
    static ExamSnippet HashOp(Step t){
        string key=t.Arg(0,"k");
        string note=t.Has(0)?"初始地址为 "+((t.Args[0]%7+7)%7)+"。":"负余数调整到 0 到 6。";
        if(t.Actual&&t.M.Result.HasValue)note+="本次返回 "+t.M.Result+"。";
        switch(t.Op){
        case "putKey":return t.Show("线性探测插入",Hash,InsertHash,"InsertHash(H, "+key+");",note+"\n冲突后向后探测，重复键返回原槽，满表且无此键时返回 −1。");
        case "findKey":return t.Show("线性探测查找",Hash,@"int SearchHash(const HashTable &H, int k) {
    int p = Hash(k);
    for (int i = 0; i < MaxSize; ++i) {
        if (!H.used[p]) break;
        if (H.key[p] == k) return p;
        p = (p + 1) % MaxSize;
    }
    return -1;
}","SearchHash(H, "+key+");",note+"\n遇到空槽即可停止，最多探测 7 次。");
        case "eraseSlot":return t.Show("删除并修复探测序列",Hash+"\n"+InsertHash,@"bool EraseHash(HashTable &H, int p) {
    if (p < 0 || p >= MaxSize || !H.used[p])
        return false;
    H.used[p] = false;
    --H.count;
    for (int i = 1; i < MaxSize; ++i) {
        int j = (p + i) % MaxSize;
        if (!H.used[j]) break;
        H.used[j] = false;
        --H.count;
        InsertHash(H, H.key[j]);
    }
    return true;
}","EraseHash(H, "+t.Arg(0,"p")+");","直接清空可能截断后续查找。这里将后面连续占用的槽逐个取出重插。另一种方法是设删除标记。");
        default:return Other(t);
        }
    }

    const string BST=@"#include <new>
typedef struct BSTNode {
    int key;
    BSTNode *lchild, *rchild;
} BSTNode, *BSTree;";
    const string InsertBST=@"bool BST_Insert(BSTree &T, int k) {
    if (!T) {
        T = new (std::nothrow) BSTNode{k, nullptr, nullptr};
        return T != nullptr;
    }
    if (k < T->key) return BST_Insert(T->lchild, k);
    return BST_Insert(T->rchild, k);
}";
    static ExamSnippet TreeOp(Step t){
        string key=t.Arg(0,"k"),node=t.Arg(0,"i");
        const string note="画布允许重复值，相等往右。若题目要求关键字互异，应在相等时拒绝插入。";
        switch(t.Op){
        case "insertKey":return t.Show("二叉排序树插入",BST,InsertBST,"BST_Insert(T, "+key+");",note+"\nT 通过引用接收新根。画布另设 32 个结点上限。");
        case "searchTree":return t.Show("二叉排序树查找",BST,@"BSTree BST_Search(BSTree T, int k) {
    while (T && T->key != k) {
        if (k < T->key) T = T->lchild;
        else T = T->rchild;
    }
    return T;
}","BSTree p = BST_Search(T, "+key+");",
            "命中返回结点指针，失败返回 nullptr。比较次数取决于树高。"+
            (t.Actual&&t.M.Result.HasValue?(t.M.Result==0?"\n本次未找到。":"\n命中画布编号 "+t.M.Result+"。"):""));
        case "addChild":return t.Show("画布扩展 · 指定孩子",BST+"\n"+InsertBST,@"bool AddChild(BSTree T, BSTree p, int side, int k) {
    while (T && T != p)
        T = k < T->key ? T->lchild : T->rchild;
    if (!T || side != (k < T->key ? 0 : 1))
        return false;
    BSTree &q = side ? T->rchild : T->lchild;
    return !q && BST_Insert(q, k);
}","AddChild(T, a["+node+"], "+t.Arg(1,"side")+", "+t.Arg(2,"k")+");",
            "a 按结点编号保存指针。先验证祖先限制，再检查指定空位，左为 0，右为 1。\n"+note);
        case "cutBst":return t.Show("画布扩展 · 断开树边",BST,@"bool Cut(BSTree p, BSTree q) {
    if (!p || !q) return false;
    if (p->lchild == q) p->lchild = nullptr;
    else if (p->rchild == q) p->rchild = nullptr;
    else return false;
    return true;
}","Cut(a["+node+"], a["+t.Arg(1,"j")+"]);","a 按编号保留每个结点指针。断边后进入自由编辑，重建后再查找。");
        case "eraseBst":return t.Show("画布扩展 · 移除树结点",BST,@"bool EraseNode(BSTree &T, BSTree a[], int n, int i) {
    if (i < 1 || i > n || !a[i]) return false;
    BSTree q = a[i];
    for (int j = 1; j <= n; ++j) if (a[j]) {
        if (a[j]->lchild == q) a[j]->lchild = nullptr;
        if (a[j]->rchild == q) a[j]->rchild = nullptr;
    }
    if (T == q) T = nullptr;
    a[i] = nullptr;
    delete q;
    return true;
}","EraseNode(T, a, n, "+node+");","a[1..n] 保存结点指针。自由编辑移除结点后保留子树，需重建。常规二叉排序树删除题要求保持有序结构。");
        case "rebuildBst":return t.Show("画布扩展 · 重建排序树",BST,@"void Rebuild(BSTree &T, BSTree a[], int &n) {
    T = nullptr;
    int k = 0;
    for (int i = 1; i <= n; ++i) if (a[i]) {
        BSTree p = a[++k] = a[i];
        p->lchild = p->rchild = nullptr;
        BSTree *q = &T;
        while (*q)
            q = p->key < (*q)->key ? &(*q)->lchild : &(*q)->rchild;
        *q = p;
    }
    n = k;
}","Rebuild(T, a, n);","按画布编号依次插回仍存在的结点，忽略原来的边。\n"+note);
        default:return Other(t);
        }
    }


    const string Heap=Element+@"typedef struct {
    ElemType data[MaxSize + 1];
    int length;
} MinHeap;";
    const string HeapInsert=@"bool HeapInsert(MinHeap &H, ElemType x) {
    if (H.length == MaxSize) return false;
    int i = ++H.length;
    while (i > 1 && x < H.data[i / 2]) {
        H.data[i] = H.data[i / 2];
        i /= 2;
    }
    H.data[i] = x;
    return true;
}";
    const string HeapEdit=Heap+@"
struct Edit {
    bool cut[MaxSize + 1], removed[MaxSize + 1];
};";
    static ExamSnippet HeapOp(Step t){
        const string note="这里堆顶在 data[1]，画布下标 j 对应 j + 1。\n双亲为 i / 2，左右孩子为 2i、2i + 1。";
        switch(t.Op){
        case "heapPush":return t.Show("小根堆插入",Heap,HeapInsert,"HeapInsert(H, "+t.Arg(0,"x")+");",note+"\n插到末尾，小于双亲时上浮。");
        case "heapPop":return t.Show("小根堆删除堆顶",Heap,@"bool DeleteMin(MinHeap &H, ElemType &e) {
    if (H.length == 0) return false;
    e = H.data[1];
    ElemType x = H.data[H.length--];
    int i = 1;
    while (2 * i <= H.length) {
        int j = 2 * i;
        if (j < H.length && H.data[j + 1] < H.data[j])
            ++j;
        if (x <= H.data[j]) break;
        H.data[i] = H.data[j];
        i = j;
    }
    if (H.length) H.data[i] = x;
    return true;
}","ElemType e;\nDeleteMin(H, e);",(t.Actual?"本次最小值为 "+t.M.Result+"。\n":"")+"末项补根，每次与较小的孩子比较。\n"+note);
        case "cutHeap":return t.Show("画布扩展 · 断开堆边",HeapEdit,@"bool Cut(const MinHeap &H, Edit &E, int i, int j) {
    if (i < 1 || j / 2 != i || j > H.length)
        return false;
    E.cut[j] = true;
    return true;
}","Cut(H, E, "+t.Arg(0,"i",1)+", "+t.Arg(1,"j",1)+");","断开后只记录标记，重建后再执行堆操作。\n"+note);
        case "eraseHeap":return t.Show("画布扩展 · 移除堆结点",HeapEdit,@"bool MarkRemoved(const MinHeap &H, Edit &E, int i) {
    if (i < 1 || i > H.length) return false;
    E.removed[i] = true;
    return true;
}","MarkRemoved(H, E, "+t.Arg(0,"i",1)+");","只标记待移除的结点。执行重建后恢复小根堆。\n"+note);
        case "rebuildHeap":return t.Show("画布扩展 · 重建堆",HeapEdit+"\n"+HeapInsert,@"void Rebuild(MinHeap &H, Edit &E) {
    MinHeap temp{};
    for (int i = 1; i <= H.length; ++i)
        if (!E.removed[i])
            HeapInsert(temp, H.data[i]);
    H = temp;
    E = Edit{};
}","Rebuild(H, E);","画布将保留元素按原顺序逐个插入小根堆。若考查线性时间建堆，请从最后一个分支结点开始向下调整。");
        default:return Other(t);
        }
    }

    const string Graph=@"const int MaxVertexNum = 16;
typedef struct {
    int edge[MaxVertexNum][MaxVertexNum];
    bool active[MaxVertexNum];  // 该编号是否存在
    int n;  // 扫描范围为 0 到 n-1
} MGraph;";
    static ExamSnippet GraphOp(Step t){
        string i=t.Arg(0,"i"),j=t.Arg(1,"j");
        switch(t.Op){
        case "setEdge":return t.Show("无向图 · 修改边",Graph,@"bool SetEdge(MGraph &G, int i, int j, bool exists) {
    if (i < 0 || j < 0 || i >= G.n || j >= G.n)
        return false;
    if (!G.active[i] || !G.active[j]) return false;
    G.edge[i][j] = G.edge[j][i] = exists;
    return true;
}","SetEdge(G, "+i+", "+j+", "+(t.Has(2)?(t.Args[2]==1?"true":"false"):"exists")+");",
            "顶点编号从 A = 0 开始。无向图邻接矩阵对称，增删一条边需同步修改两个位置。");
        case "breadthFirst":return t.Show("广度优先遍历",Graph,@"int BFS(const MGraph &G, int v, int order[]) {
    if (v < 0 || v >= G.n || !G.active[v]) return 0;
    bool visited[MaxVertexNum] = {};
    int front = 0, rear = 0;
    visited[v] = true;
    order[rear++] = v;
    while (front < rear) {
        int u = order[front++];
        for (int w = 0; w < G.n; ++w)
            if (G.edge[u][w] && !visited[w] && G.active[w]) {
                visited[w] = true;
                order[rear++] = w;
            }
    }
    return rear;
}","int order[MaxVertexNum];\nBFS(G, "+t.Arg(0,"v")+", order);",
            "入队时标记，防止重复。order 兼作队列和遍历序列。只访问起点所在连通分量。"+(t.Actual?"\n"+t.S.Summary():""));
        case "addVertex":return t.Show("邻接矩阵 · 增加顶点",Graph,@"int InsertVex(MGraph &G) {
    int i = 0;
    while (i < G.n && G.active[i]) ++i;
    if (i == MaxVertexNum) return -1;
    if (i == G.n) ++G.n;
    for (int j = 0; j < G.n; ++j)
        G.edge[i][j] = G.edge[j][i] = 0;
    G.active[i] = true;
    return i;
}","InsertVex(G);","优先复用已删除的编号，再向后扩展。行列清零表示没有邻边。");
        case "removeVertex":return t.Show("邻接矩阵 · 删除顶点",Graph,@"bool DeleteVex(MGraph &G, int i) {
    if (i < 0 || i >= G.n || !G.active[i]) return false;
    for (int j = 0; j < G.n; ++j)
        G.edge[i][j] = G.edge[j][i] = 0;
    G.active[i] = false;
    return true;
}","DeleteVex(G, "+i+");","保留其他顶点的编号。移除顶点时同步清空该行和该列。");
        default:return Other(t);
        }
    }

    static ExamSnippet SortOp(Step t){
        if(t.Op=="resetPass")return t.Show("画布扩展 · 重置趟数","",
            "void ResetPass(int &pass, int &j) {\n    pass = j = 0;\n}","ResetPass(pass, j);","编辑数据后重新从第一趟的第一对开始比较。");
        bool initial=t.Actual&&t.S.pos==0;
        if(t.Op!="bubbleStep"&&!initial)return ArrayOp(t);
        string note="完整算法从左向右比较，每趟将最大值送到右端。画布每次只比较一对。";
        if(t.Actual&&t.M.count>1){
            if(initial)note+="\n初始序列已准备好，尚未排序。";
            else{
                int round=t.M.roundIndex-(t.M.cursor==0?1:0);
                int j=t.M.cursor==0?t.M.count-round-2:t.M.cursor-1;
                note+="\n本步是第 "+(round+1)+" 趟，下标 "+j+" 与 "+(j+1)+"。";
            }
        }
        return t.Show("冒泡排序",Element,@"void BubbleSort(ElemType A[], int n) {
    for (int pass = 0; pass < n - 1; ++pass)
        for (int j = 0; j < n - 1 - pass; ++j)
            if (A[j] > A[j + 1]) {
                ElemType tmp = A[j];
                A[j] = A[j + 1];
                A[j + 1] = tmp;
            }
}","BubbleSort(A, "+(t.Args==null?"n":t.M.count.ToString())+");  // 完整算法",note);
    }

    static ExamSnippet SearchOp(Step t){
        if(t.Op=="insertSorted")return t.Show("有序表插入",Seq+"\n"+ListInsert,@"bool InsertSorted(SqList &L, ElemType e) {
    int i = L.length + 1;
    while (i > 1 && L.data[i - 2] > e)
        --i;
    return ListInsert(L, i, e);
}","InsertSorted(L, "+t.Arg(0,"e")+");","从表尾寻找插入位序，重复值插在已有相等元素之后。画布随后重置查找范围。");
        if(t.Op!="beginSearch"&&t.Op!="binaryStep")return ArrayOp(t);
        string note="表按升序排列，elem[1] 为首元。返回位序，失败返回 −1。\n画布每次只比较一个中点，数组下标从 0 开始。";
        var m=t.M;
        if(t.Actual)note+="\n"+(m.found>=0?"命中下标 "+m.found+"，位序 "+(m.found+1)+"。":
            m.low>m.high?"区间已空，查找失败。":"当前位序区间 ["+(m.low+1)+", "+(m.high+1)+"]。");
        string key=t.Op=="beginSearch"?t.Arg(0,"key"):t.Args==null?"key":m.target.ToString();
        return t.Show("折半查找",Element+@"typedef struct {
    ElemType elem[MaxSize + 1];  // elem[0] 不用
    int length;
} SSTable;",@"int Binary_Search(const SSTable &ST, ElemType key) {
    int low = 1, high = ST.length;
    while (low <= high) {
        int mid = low + (high - low) / 2;
        if (ST.elem[mid] == key) return mid;
        if (ST.elem[mid] < key) low = mid + 1;
        else high = mid - 1;
    }
    return -1;
}","Binary_Search(ST, "+key+");  // 完整算法",note);
    }
}
