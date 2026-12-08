using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public sealed partial class CourseExample {
    public static CourseExample BuildLinear(Session s, int value, string exampleId) {
        var example = new CourseExample();
        switch (exampleId) {
        case "list.reverse": example.ReverseChain(s); break;
        case "list.cycle": example.CycleEntry(s.m); break;
        case "array.rotate": example.RotateArray(s.m, value); break;
        case "array.compact": example.CompactArray(s.m, value); break;
        case "stack.base": example.BinaryDigits(s.m, value); break;
        case "stack.greater": example.NextGreater(s.m); break;
        case "queue.josephus": example.Josephus(s.m, value); break;
        case "queue.reverse": example.ReverseQueuePrefix(s.m, value); break;
        case "hash.insert": example.LinearInsert(s.m, value); break;
        case "hash.asl": example.ProbeAverage(s.m); break;
        default: throw new ArgumentException("未知课程示例", "exampleId");
        }
        return example;
    }

    void ReverseChain(Session session) {
        Title = "原地逆置单链表";
        Page = 13;
        Row("Node *prev = NULL, *cur = head;", "prev, cur = None, head", "Node prev = null, cur = head;", "Node *prev = nullptr, *cur = head;");
        Row("while (cur != NULL) {", "while cur is not None:", "while (cur != null) {", "while (cur != nullptr) {");
        Row("    Node *next = cur->next;", "    following = cur.next", "    Node next = cur.next;");
        Row("    cur->next = prev;", "    cur.next = prev", "    cur.next = prev;");
        Row("    prev = cur;", "    prev = cur");
        Row("    cur = next;", "    cur = following");
        Row("}", "");
        Row("head = prev;", "head = prev");
        bool cyclic;
        var nodes = session.Reachable(out cyclic);
        if (cyclic) {
            At(0, -1, "此算法要求以空指针结尾。当前链表有环，可先用「快慢指针定位环入口」找出回边并断开。");
            return;
        }
        var m = session.m;
        int previous = -1;
        At(0, m.Nodes.IndexOf(m.head), "prev 从空指针开始。cur 指向旧表头。");
        foreach (var node in nodes) {
            int current = m.Nodes.IndexOf(node), next = m.Nodes.IndexOf(node.next);
            At(2, current, "保存 "+node.Name+" 原来的后继 "+PointerName(node.next)+"，稍后用它找到下一段。");
            At(3, current, node.Name+" 的 next 转向 "+(previous<0?"NULL":Model.Name(previous))+"。", new Command("connect", current, previous));
            At(4, current, "逆置好的前缀现在从 "+node.Name+" 开始。");
            At(5, next, "cur 移到 "+PointerName(node.next)+"。");
            previous = current;
        }
        At(7, previous, previous<0?"空表逆置后仍为空。":"head 改指向 "+Model.Name(previous)+"，逆置完成。", new Command("setHead", previous));
    }

    static string PointerName(Node n) { return n == null ? "NULL" : n.Name; }

    void CycleEntry(Model m) {
        Title = "快慢指针定位环入口";
        Page = 17;
        Row("Node *slow = head, *fast = head;", "slow = fast = head", "Node slow = head, fast = head;");
        Row("while (fast && fast->next) {", "while fast is not None and fast.next is not None:", "while (fast != null && fast.next != null) {");
        Row("    slow = slow->next;", "    slow = slow.next", "    slow = slow.next;");
        Row("    fast = fast->next->next;", "    fast = fast.next.next", "    fast = fast.next.next;");
        Row("    if (slow == fast) {", "    if slow is fast:", "    if (slow == fast) {");
        Row("        slow = head;", "        slow = head");
        Row("        while (slow != fast) {", "        while slow is not fast:");
        Row("            slow = slow->next;", "            slow = slow.next", "            slow = slow.next;");
        Row("            fast = fast->next;", "            fast = fast.next", "            fast = fast.next;");
        Row("        }", "");
        Row("        return slow;", "        return slow");
        Row("    }", "");
        Row("}", "");
        Row("return NULL;", "return None", "return null;", "return nullptr;");
        Node slow = m.head, fast = m.head;
        At(0, m.Nodes.IndexOf(slow), "slow 和 fast 同时从表头出发，比较的是节点身份。");
        while (fast != null && fast.next != null) {
            slow = slow.next;
            At(2, m.Nodes.IndexOf(slow), "慢指针走一步，到 "+PointerName(slow)+"。");
            fast = fast.next.next;
            At(3, m.Nodes.IndexOf(fast), "快指针走两步，到 "+PointerName(fast)+"。");
            if (slow != fast) continue;
            At(4, m.Nodes.IndexOf(fast), "两指针在 "+PointerName(fast)+" 相遇，存在环。");
            slow = m.head;
            At(5, m.Nodes.IndexOf(slow), "慢指针回到表头，快指针留在相遇处。接下来两者都一次走一步。");
            while (slow != fast) {
                slow = slow.next;
                At(7, m.Nodes.IndexOf(slow), "慢指针到 "+PointerName(slow)+"。");
                fast = fast.next;
                At(8, m.Nodes.IndexOf(fast), "快指针到 "+PointerName(fast)+"。");
            }
            At(10, m.Nodes.IndexOf(slow), "同速相遇处 "+PointerName(slow)+" 是从 head 进入环的第一个节点。");
            return;
        }
        At(13, -1, "快指针遇到空指针，从 head 可达的链中没有环。");
    }

    void RotateArray(Model m, int offset) {
        Title = "三次逆置实现循环左移";
        Page = 10;
        Row("void reverseRange(int lo, int hi) {", "def reverseRange(lo, hi):", "static void reverseRange(int lo, int hi) {");
        Row("    while (lo < hi) {", "    while lo < hi:");
        Row("        swapAt(lo, hi);", "        values[lo], values[hi] = values[hi], values[lo]");
        Row("        lo++; hi--;", "        lo, hi = lo + 1, hi - 1");
        Row("    }", "");
        Row("}", "");
        Row("void rotateLeft(int offset) {", "def rotateLeft(offset):", "static void rotateLeft(int offset) {");
        Row("    if (count == 0) return;", "    if count == 0: return");
        Row("    int k = ((offset % count) + count) % count;", "    k = offset % count");
        Row("    reverseRange(0, k - 1);", "    reverseRange(0, k - 1)");
        Row("    reverseRange(k, count - 1);", "    reverseRange(k, count - 1)");
        Row("    reverseRange(0, count - 1);", "    reverseRange(0, count - 1)");
        Row("}", "");
        if (m.count == 0) { At(7,-1,"空表直接结束。"); return; }
        int k=((offset%m.count)+m.count)%m.count;
        At(8,-1,"长度为 "+m.count+"，位移 "+offset+" 等价于向左移动 "+k+" 项。");
        int[] values=(int[])m.values.Clone();
        RotateRange(values,0,k-1,9,"第一段");
        RotateRange(values,k,m.count-1,10,"第二段");
        RotateRange(values,0,m.count-1,11,"整段");
        At(11,0,"两段交换了位置，段内次序恢复，首元素为 "+values[0]+"。");
    }

    void RotateRange(int[] a, int lo, int hi, int callRow, string part) {
        At(callRow,lo<=hi?lo:-1,"逆置"+part+" ["+lo+", "+hi+"]。");
        while (lo<hi) {
            At(2,lo,"交换下标 "+lo+" 与 "+hi+"，对应值为 "+a[lo]+" 和 "+a[hi]+"。",new Command("swapAt",lo,hi));
            int v=a[lo];a[lo]=a[hi];a[hi]=v;
            lo++;hi--;
            At(3,lo<=hi?lo:-1,"两端向中间收缩，剩余区间 ["+lo+", "+hi+"]。");
        }
    }

    void CompactArray(Model m,int target) {
        Title="双指针删除所有指定值";
        Page=10;
        Row("int write = 0;", "write = 0");
        Row("for (int read = 0; read < count; read++) {", "for read in range(count):");
        Row("    if (values[read] == target) continue;", "    if values[read] == target: continue");
        Row("    if (read != write) swapAt(read, write);", "    if read != write: values[read], values[write] = values[write], values[read]");
        Row("    write++;", "    write += 1");
        Row("}", "");
        Row("while (count > write) eraseAt(count - 1);", "while count > write: eraseAt(count - 1)");
        At(0,-1,"删除所有 "+target+"。下标 write 指向下一个保留位置。");
        int write=0;
        for (int read=0;read<m.count;read++) {
            int v=m.values[read];
            if (v==target) {At(2,read,"下标 "+read+" 命中目标，跳过它。");continue;}
            At(2,read,"下标 "+read+" 的 "+v+" 需要保留。");
            if (read!=write) At(3,write,"把 "+v+" 移到下标 "+write+"。",new Command("swapAt",read,write));
            write++;
            At(4,write-1,"前 "+write+" 项已经按原相对次序排好。");
        }
        for(int i=m.count-1;i>=write;i--)
            At(6,i-1,"缩短表尾，长度变为 "+i+"。",new Command("eraseAt",i));
        At(6,write-1,"保留 "+write+" 项，删除 "+(m.count-write)+" 项。");
    }

    static Command[] EmptyWorkStack(int count) {
        return Enumerable.Range(0,count).Select(i=>new Command("pop")).ToArray();
    }

    void BinaryDigits(Model m,int value) {
        Title="借助栈完成二进制转换";
        Page=21;
        Row("while (count > 0) pop();", "while count > 0: pop()");
        Row("long long n = value; if (n < 0) n = -n;", "n = abs(value)", "long n = Math.abs((long)value);");
        Row("if (n == 0) push(0);", "if n == 0: push(0)");
        Row("while (n > 0) {", "while n > 0:");
        Row("    push(n % 2);", "    push(n % 2)", "    push((int)(n % 2));");
        Row("    n /= 2;", "    n //= 2");
        Row("}", "");
        Row("if (value < 0) putchar('-');", "if value < 0: print('-', end='')", "if (value < 0) System.out.print('-');", "if (value < 0) std::cout << '-';");
        Row("while (count > 0) printf(\"%d\", pop());", "while count > 0: print(pop(), end='')", "while (count > 0) System.out.print(pop());", "while (count > 0) std::cout << pop();");
        At(0,-1,"本次使用空工作栈保存余数，先清空演示栈。",EmptyWorkStack(m.count));
        long n=Math.Abs((long)value);
        At(1,-1,"取 "+value+" 的绝对值 "+n+" 做除二取余。");
        var bits=new Stack<int>();
        if(n==0){bits.Push(0);At(2,0,"零用一个 0 表示。",new Command("push",0));}
        while(n>0){
            int bit=(int)(n%2);bits.Push(bit);
            At(4,bits.Count-1,n+" ÷ 2 的余数是 "+bit+"，压入栈顶。",new Command("push",bit));
            n/=2;At(5,bits.Count-1,"商变为 "+n+"。");
        }
        string result=value<0?"-":"";
        if(value<0)At(7,bits.Count-1,"先输出负号。");
        while(bits.Count>0){
            result+=bits.Pop();
            At(8,bits.Count-1,"弹出一位。已输出 "+result+"。",new Command("pop"));
        }
    }

    void NextGreater(Model m) {
        Title="单调栈寻找右侧首个更大值";
        Page=21;
        Row("int n = count, a[32], answer[32];", "a = values[:count]; n = count; answer = [-1] * n", "int n = count; int[] a = new int[n], answer = new int[n];");
        Row("for (int i = 0; i < n; i++) a[i] = values[i];", "# a 已复制原栈从底到顶的值");
        Row("while (count > 0) pop();", "while count > 0: pop()");
        Row("for (int i = n - 1; i >= 0; i--) {", "for i in range(n - 1, -1, -1):");
        Row("    while (count > 0 && peek() <= a[i]) pop();", "    while count > 0 and peek() <= a[i]: pop()");
        Row("    answer[i] = count > 0 ? peek() : -1;", "    answer[i] = peek() if count > 0 else -1");
        Row("    push(a[i]);", "    push(a[i])");
        Row("}", "");
        var input=m.values.Take(m.count).ToArray();var candidates=new Stack<int>();
        At(0,-1,"栈底到栈顶作为输入 ["+string.Join(", ",input)+"]。");
        At(2,-1,"清空演示栈，用它维护右侧仍可能成为答案的候选值。",EmptyWorkStack(m.count));
        var answer=new int[input.Length];
        for(int i=input.Length-1;i>=0;i--){
            int v=input[i];
            At(3,candidates.Count-1,"从右向左，处理 a["+i+"] = "+v+"。");
            while(candidates.Count>0 && candidates.Peek()<=v){
                int discarded=candidates.Pop();
                At(4,candidates.Count-1,"弹出 "+discarded+"。更靠左的位置会先遇到 "+v+"，而 "+discarded+" 小于或等于它。",new Command("pop"));
            }
            answer[i]=candidates.Count==0?-1:candidates.Peek();
            At(5,candidates.Count-1,candidates.Count==0?"右侧没有更大值，答案记作 -1。":"栈顶 "+answer[i]+" 是右侧第一个更大值。");
            candidates.Push(v);
            At(6,candidates.Count-1,"压入 "+v+"，供下一个位置比较。",new Command("push",v));
        }
        At(3,candidates.Count-1,"按原下标排列的答案为 ["+string.Join(", ",answer)+"]。");
    }

    static Queue<int> LogicalQueue(Model m) {
        return new Queue<int>(Enumerable.Range(0,m.count).Select(i=>m.values[(m.front+i)%8]));
    }

    void Josephus(Model m,int stride) {
        Title="循环报数与出队";
        Page=31;
        Row("if (step < 1 || count == 0) return;", "if step < 1 or count == 0: return");
        Row("while (count > 1) {", "while count > 1:");
        Row("    int turns = (step - 1) % count;", "    turns = (step - 1) % count");
        Row("    for (int i = 0; i < turns; i++) {", "    for _ in range(turns):");
        Row("        int x = dequeue();", "        x = dequeue()");
        Row("        enqueue(x);", "        enqueue(x)");
        Row("    }", "");
        Row("    int removed = dequeue();", "    removed = dequeue()");
        Row("}", "");
        Row("int survivor = frontValue();", "survivor = frontValue()");
        if(stride<1 || m.count==0){
            At(0,-1,m.count==0?"队列为空，请先加入参与者。":"报数步长须为正数，请在数值框输入 1 或更大的数。");
            return;
        }
        var q=LogicalQueue(m);
        int front=m.front;
        At(1,front,"队首报 1，报到 "+stride+" 的人出队，下一人重新报 1。");
        while(q.Count>1){
            int turns=(stride-1)%q.Count;
            At(2,front,"本轮 "+q.Count+" 人。略去整圈，还需移动 "+turns+" 人到队尾。");
            for(int i=0;i<turns;i++){
                int who=q.Dequeue();
                At(4,front,"队首 "+who+" 暂时出队。",new Command("dequeue"));
                front=(front+1)%8;
                int tail=(front+q.Count)%8;
                q.Enqueue(who);
                At(5,tail,who+" 从槽位 "+tail+" 回到队尾。",new Command("enqueue",who));
            }
            int removed=q.Dequeue();
            At(7,front,"报到 "+stride+"，"+removed+" 出局。",new Command("dequeue"));
            front=(front+1)%8;
        }
        At(9,front,"最后留下的参与者为 "+q.Peek()+"。");
    }

    void ReverseQueuePrefix(Model m,int k) {
        Title="借栈逆置队列前 K 项";
        Page=31;
        Row("if (k < 0 || k > count) return;", "if k < 0 or k > count: return");
        Row("int rest = count - k;", "rest = count - k");
        Row("int temp[8], top = 0;", "temp = []", "int[] temp = new int[8]; int top = 0;");
        Row("for (int i = 0; i < k; i++)", "for _ in range(k):");
        Row("    temp[top++] = dequeue();", "    temp.append(dequeue())");
        Row("while (top > 0)", "while temp:");
        Row("    enqueue(temp[--top]);", "    enqueue(temp.pop())");
        Row("for (int i = 0; i < rest; i++) {", "for _ in range(rest):");
        Row("    int x = dequeue();", "    x = dequeue()");
        Row("    enqueue(x);", "    enqueue(x)");
        Row("}", "");
        if(k<0||k>m.count){At(0,-1,"K = "+k+" 超出范围。当前队长为 "+m.count+"，请输入 0 到 "+m.count+"。");return;}
        var q=LogicalQueue(m);
        var stack=new Stack<int>();int front=m.front,rest=m.count-k;
        At(1,q.Count==0?-1:front,"前 "+k+" 项借栈逆序，后 "+rest+" 项保持相对次序。");
        for(int i=0;i<k;i++){
            int x=q.Dequeue();stack.Push(x);
            At(4,front,x+" 出队并压入临时栈。栈底到栈顶 ["+string.Join(", ",stack.Reverse())+"]。",new Command("dequeue"));
            front=(front+1)%8;
        }
        while(stack.Count>0){
            int tail=(front+q.Count)%8,x=stack.Pop();q.Enqueue(x);
            At(6,tail,"从临时栈弹出 "+x+"，入队到槽位 "+tail+"。",new Command("enqueue",x));
        }
        for(int i=0;i<rest;i++){
            int x=q.Dequeue();
            At(8,front,"把原后缀的 "+x+" 从队首取出。",new Command("dequeue"));front=(front+1)%8;
            int tail=(front+q.Count)%8;q.Enqueue(x);
            At(9,tail,x+" 移回队尾，原后缀还剩 "+(rest-i-1)+" 项待移动。",new Command("enqueue",x));
        }
        At(7,q.Count==0?-1:front,"从队首开始的结果为 ["+string.Join(", ",q)+"]。");
    }

    void LinearInsert(Model m,int key) {
        Title="冲突探测与插入";
        Page=88;
        Row("int slot = ((key % 7) + 7) % 7;", "slot = key % 7");
        Row("for (int n = 0; n < 7; n++) {", "for n in range(7):");
        Row("    if (used[slot] == 0) {", "    if used[slot] == 0:");
        Row("        values[slot] = key; used[slot] = 1;", "        values[slot] = key; used[slot] = 1");
        Row("        count++; return slot;", "        count += 1; return slot");
        Row("    }", "");
        Row("    if (values[slot] == key) return slot;", "    if values[slot] == key: return slot");
        Row("    slot = (slot + 1) % 7;", "    slot = (slot + 1) % 7");
        Row("}", "");
        Row("return -1;", "return -1");
        int slot=((key%7)+7)%7;
        At(0,slot,"键 "+key+" 的初始地址为 "+slot+"。");
        for(int n=0;n<7;n++){
            if(m.used[slot]==0){
                At(2,slot,"第 "+(n+1)+" 次探测遇到空槽。");
                At(3,slot,"写入 "+key+"，将槽位 "+slot+" 标为已占用。",new Command("putKey",key));
                At(4,slot,"键数变为 "+(m.count+1)+"，返回下标 "+slot+"。");
                return;
            }
            if(m.values[slot]==key){At(6,slot,"键 "+key+" 已经位于槽位 "+slot+"，直接返回。");return;}
            int occupied=m.values[slot];slot=(slot+1)%7;
            At(7,slot,"遇到已占用的键 "+occupied+"，下一次检查槽位 "+slot+"。");
        }
        At(9,-1,"7 个槽位均已探测，返回 -1。");
    }

    void ProbeAverage(Model m) {
        Title="计算成功查找的平均长度";
        Page=89;
        Row("if (count == 0) return;", "if count == 0: return");
        Row("int total = 0;", "total = 0");
        Row("for (int dest = 0; dest < 7; dest++) {", "for dest in range(7):");
        Row("    if (used[dest] == 0) continue;", "    if used[dest] == 0: continue");
        Row("    int slot = ((values[dest] % 7) + 7) % 7;", "    slot = values[dest] % 7");
        Row("    while (slot != dest) {", "    while slot != dest:");
        Row("        total++;", "        total += 1");
        Row("        slot = (slot + 1) % 7;", "        slot = (slot + 1) % 7");
        Row("    }", "");
        Row("    total++;", "    total += 1");
        Row("}", "");
        Row("double asl = (double)total / count;", "asl = total / count");
        if(m.count==0){At(0,-1,"空表中没有成功查找的样本。插入键后可统计平均长度。");return;}
        At(1,-1,"假设当前各键被查找的概率相同，逐键累加成功查找的比较次数。");
        int total=0;
        for(int dest=0;dest<7;dest++){
            if(m.used[dest]==0)continue;
            int key=m.values[dest],slot=((key%7)+7)%7,probes=1;
            At(4,slot,"查找键 "+key+"，从散列地址 "+slot+" 开始。");
            while(slot!=dest){
                total++;
                At(6,slot,"槽位 "+slot+" 存放 "+m.values[slot]+"，比较次数累计为 "+total+"。");
                slot=(slot+1)%7;probes++;
                At(7,slot,"继续探测槽位 "+slot+"。");
            }
            total++;
            At(9,dest,"命中 "+key+"，这个键需要 "+probes+" 次比较。");
        }
        At(11,-1,"ASL = "+total+" / "+m.count+" = "+((double)total/m.count).ToString("0.###",CultureInfo.InvariantCulture)+" 次。");
    }
}
