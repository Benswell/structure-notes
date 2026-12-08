using System;
using System.Collections.Generic;
using System.Linq;

public sealed class ExampleEntry {
    public readonly string LessonId, Id, Title, Description;
    public readonly int Page, SuggestedValue;
    public ExampleEntry(string lesson,string id,int page,string title,string description,int value=6){
        LessonId=lesson;Id=id;Page=page;Title=title;Description=description;SuggestedValue=value;
    }
    public CourseExample Build(Session source,int value){
        if(source.lesson.id!=LessonId)throw new ArgumentException("示例和画布类型不一致。");
        if(Id=="basic"||Id=="after")return CourseExample.Build(source,value,Id=="after"?1:0);
        return Id.Contains(".")?CourseExample.BuildLinear(source,value,Id):CourseExample.BuildAdvanced(source,value,Id);
    }
    public Session Sample(Lesson lesson){
        var commands=new List<Command>();
        Action<string,int[]> add=(op,args)=>commands.Add(new Command(op,args));
        int selected=0;
        switch(LessonId){
        case "list":
            foreach(int n in new[]{8,3,6,5,9})add("makeNode",new[]{n});
            for(int i=0;i<4;i++)add("connect",new[]{i,i+1});
            add("setHead",new[]{0});selected=1;
            if(Id=="list.cycle")add("connect",new[]{4,1});
            break;
        case "array":case "sort":case "search":case "stack":case "queue":case "bst":case "heap":case "hash":
            int[] values;string op;
            switch(LessonId){
            case "array":op="appendValue";values=new[]{3,6,6,2,6,9,1};break;
            case "sort":op="appendValue";values=new[]{7,3,8,2,6,3,5};break;
            case "search":op="appendValue";values=new[]{1,3,6,6,6,8,11,14};break;
            case "stack":op="push";values=new[]{4,2,7,3,5};break;
            case "queue":op="enqueue";values=new[]{1,2,3,4,5,6};break;
            case "bst":op="insertKey";values=new[]{8,3,12,1,6,10,14,4,7};selected=1;break;
            case "heap":op="heapPush";values=new[]{3,7,5,16,12,14,11};selected=5;break;
            default:op="putKey";values=new[]{3,10,17,6};break;
            }
            foreach(int n in values)add(op,new[]{n});
            if(LessonId=="search")add("beginSearch",new[]{SuggestedValue});
            break;
        case "graph":
            add("addVertex",new int[0]);add("addVertex",new int[0]);
            foreach(var pair in new[]{new[]{0,1},new[]{0,2},new[]{1,3},new[]{1,4},new[]{2,4},new[]{2,5},new[]{4,6}})
                add("setEdge",new[]{pair[0],pair[1],1});
            break;
        }
        var sampleLesson=new Lesson{id=lesson.id,title=lesson.title,group=lesson.group,desc=lesson.desc,guide=lesson.guide,
            headers=lesson.headers,ops=lesson.ops,init=commands.ToArray()};
        return new Session(sampleLesson){selected=selected};
    }
}

public static class ExampleCatalog {
    public static readonly ExampleEntry[] All={
        new ExampleEntry("list","basic",14,"按值查找","沿 next 寻找第一个匹配的节点。"),
        new ExampleEntry("list","after",13,"在指定节点后插入","观察两次指针赋值的顺序，以及原来的后继由谁保存。",13),
        new ExampleEntry("list","list.reverse",13,"原地逆置单链表","用三个指针逐条改变方向，最后更新表头。"),
        new ExampleEntry("list","list.cycle",17,"快慢指针定位环入口","从第一次相遇继续推导，找出链表中环的入口。"),
        new ExampleEntry("array","basic",11,"顺序查找","从头比较，返回首次匹配的下标。"),
        new ExampleEntry("array","array.rotate",10,"三次逆置实现循环左移","把数组分段，观察三次翻转怎样实现整体移位。",2),
        new ExampleEntry("array","array.compact",10,"双指针删除所有指定值","读写位置独立前进，保留其余元素的原始顺序。"),
        new ExampleEntry("stack","basic",21,"顺序栈入栈","判断容量，把新值写到栈顶。"),
        new ExampleEntry("stack","stack.base",21,"借助栈完成二进制转换","反复取余入栈，再按出栈顺序读出二进制位。",13),
        new ExampleEntry("stack","stack.greater",21,"单调栈寻找右侧首个更大值","从右向左扫描，用栈保留可能成为答案的值。"),
        new ExampleEntry("queue","basic",24,"循环队列入队","根据队首和长度定位写入槽位。"),
        new ExampleEntry("queue","queue.josephus",31,"循环报数与出队","每隔指定人数淘汰队首，跟踪剩余队列。",3),
        new ExampleEntry("queue","queue.reverse",31,"借栈逆置队列前 K 项","暂存前 K 项，再轮转队列，把后半段放回正确位置。",3),
        new ExampleEntry("hash","basic",88,"线性探测查找","从散列地址出发，遇到冲突就继续探测。",17),
        new ExampleEntry("hash","hash.insert",88,"冲突探测与插入","追踪连续冲突、环回和首次可用的槽位。",24),
        new ExampleEntry("hash","hash.asl",89,"计算成功查找的平均长度","对每个现存键计数，汇总成功查找的平均探测次数。"),
        new ExampleEntry("bst","basic",76,"二叉排序树查找","根据键值选择左、右子树。",7),
        new ExampleEntry("bst","bst-inorder",46,"非递归中序遍历","用栈保存尚未访问的祖先，依次访问左子树、根、右子树。"),
        new ExampleEntry("bst","bst-insert",76,"二叉排序树插入","跟随比较路径找到空孩子，用父节点接入新键。",5),
        new ExampleEntry("heap","basic",96,"沿双亲下标回到堆顶","从选中元素向上追踪完全二叉树的双亲。"),
        new ExampleEntry("heap","heap-sift-up",97,"插入并上浮","把新元素放在末尾，与双亲逐层比较。",1),
        new ExampleEntry("heap","heap-sift-down",97,"删除堆顶并下沉","末项补到堆顶，再沿较小的孩子恢复最小堆。"),
        new ExampleEntry("graph","basic",63,"广度优先遍历","从选中顶点入队，按层访问同一连通分量。"),
        new ExampleEntry("graph","graph-dfs",64,"深度优先遍历与回溯","沿未访问的邻点深入，在死路处返回上一层。"),
        new ExampleEntry("graph","graph-distance",66,"无权最短路径","从起点按层计算距离，用前驱还原一条最短路径。",6),
        new ExampleEntry("sort","basic",93,"一趟冒泡","交换相邻逆序对，观察最大值走到末尾。"),
        new ExampleEntry("sort","sort-insertion",91,"直接插入排序","逐个取出待插入项，在已有序前缀中找到位置。"),
        new ExampleEntry("sort","sort-quick",94,"快速排序与划分","按枢轴划分区间，再递归处理左右两边。"),
        new ExampleEntry("sort","sort-merge",98,"自底向上归并排序","从长度为 1 的有序段出发，逐轮合并。"),
        new ExampleEntry("search","basic",74,"折半查找","不断折半有序区间，直到命中目标或区间为空。"),
        new ExampleEntry("search","search-lower",74,"折半定位第一个相等值","即使命中也收缩边界，保留更靠左的候选。"),
        new ExampleEntry("search","search-range",74,"重复值的左右边界","两次二分定位整段相等值，并计算出现次数。")
    };
}
