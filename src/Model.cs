using System;
using System.Collections.Generic;
public class Node { public int value; public Node next; public string Name; }
public partial class Model {
public List<Node> Nodes = new List<Node>();
public List<string> Trace = new List<string>();
public Node head;
public HashSet<int> Removed=new HashSet<int>();
void RemoveNode(int id){
    Node item=Nodes[id];
    foreach(var n in Nodes)if(n.next==item)connect(n,null);
    if(head==item)setHead(null);
    connect(item,null);Removed.Add(id);Trace.Add("// "+item.Name+" 已移出节点集合");
}
void RemoveVertex(int id){
    for(int j=0;j<vertices;j++){if(edges[id*16+j]!=0)setEdge(id,j,0);}
    active[id]=0;Removed.Add(id);visitedCount=0;Trace.Add("active["+id+"] = 0");
}
public int[] values = new int[33], left = new int[33], right = new int[33], used = new int[7], edges = new int[256], order = new int[16];
public int count, front, root, visitedCount, roundIndex, cursor, low, high, target, found;
public int? Result;
public int Probes;
public bool Duplicate;
public static string Name(int n) {return n < 26 ? ((char)('A'+n)).ToString() : "N"+n;}
string Display(int value) { return value.ToString(); }
string Display(Node n) { return n == null ? "NIL" : n.Name ?? Name(Nodes.Count); }
Node Ref(int n) {return n < 0 ? null : Nodes[n];}
public Node makeNode(int value) {
    Node item = new Node();
    Trace.Add("item" + " = " + Display(item));
    item.value = value;
    Trace.Add(Display(item) + ".value" + " = " + Display(item.value));
    item.next = null;
    Trace.Add(Display(item) + ".next" + " = " + Display(item.next));
    Trace.Add("return " + Display(item));
    return item;
}
public void connect(Node source, Node target) {
    source.next = target;
    Trace.Add(Display(source) + ".next" + " = " + Display(source.next));
}
public void setHead(Node item) {
    head = item;
    Trace.Add("head" + " = " + Display(head));
}
public void insertAfter(Node at, Node item) {
    item.next = at.next;
    Trace.Add(Display(item) + ".next" + " = " + Display(item.next));
    at.next = item;
    Trace.Add(Display(at) + ".next" + " = " + Display(at.next));
}
public void skipNext(Node at) {
    if (at.next != null) {
        at.next = at.next.next;
        Trace.Add(Display(at) + ".next" + " = " + Display(at.next));
    }
}
public void reverseList() {
    Node previous = null;
    Trace.Add("previous" + " = " + Display(previous));
    Node current = head;
    Trace.Add("current" + " = " + Display(current));
    while (current != null) {
        Node following = current.next;
        Trace.Add("following" + " = " + Display(following));
        current.next = previous;
        Trace.Add(Display(current) + ".next" + " = " + Display(current.next));
        previous = current;
        Trace.Add("previous" + " = " + Display(previous));
        current = following;
        Trace.Add("current" + " = " + Display(current));
    }
    head = previous;
    Trace.Add("head" + " = " + Display(head));
}
public void appendValue(int value) {
    values[count] = value;
    Trace.Add("values[" + (count) + "]" + " = " + Display(values[count]));
    count = count + 1;
    Trace.Add("count" + " = " + Display(count));
}
public void swapAt(int i, int j) {
    int saved = values[i];
    Trace.Add("saved" + " = " + Display(saved));
    values[i] = values[j];
    Trace.Add("values[" + (i) + "]" + " = " + Display(values[i]));
    values[j] = saved;
    Trace.Add("values[" + (j) + "]" + " = " + Display(values[j]));
}
public void insertAt(int index, int value) {
    Trace.Add("// 在第 "+(index+1)+" 位插入，"+(index==count?"表尾插入无需移动":(count-index)+" 个元素从后向前右移"));
    int i = count;
    Trace.Add("i" + " = " + Display(i));
    while (i > index) {
        values[i] = values[i - 1];
        Trace.Add("values[" + (i) + "]" + " = " + Display(values[i]));
        i = i - 1;
        Trace.Add("i" + " = " + Display(i));
    }
    values[index] = value;
    Trace.Add("values[" + (index) + "]" + " = " + Display(values[index]));
    count = count + 1;
    Trace.Add("count" + " = " + Display(count));
}
public void eraseAt(int index) {
    Trace.Add("// 删除第 "+(index+1)+" 位，"+(index==count-1?"表尾删除无需移动":(count-index-1)+" 个元素从前向后左移"));
    int i = index;
    Trace.Add("i" + " = " + Display(i));
    while (i + 1 < count) {
        values[i] = values[i + 1];
        Trace.Add("values[" + (i) + "]" + " = " + Display(values[i]));
        i = i + 1;
        Trace.Add("i" + " = " + Display(i));
    }
    count = count - 1;
    Trace.Add("count" + " = " + Display(count));
}
public void push(int value) {
    values[count] = value;
    Trace.Add("values[" + (count) + "]" + " = " + Display(values[count]));
    count = count + 1;
    Trace.Add("count" + " = " + Display(count));
}
public int pop() {
    count = count - 1;
    Trace.Add("count" + " = " + Display(count));
    Trace.Add("return " + Display(values[count]));
    return values[count];
}
public int peek() {
    Trace.Add("return " + Display(values[count - 1]));
    return values[count - 1];
}
public void enqueue(int value) {
    int tail = (front + count) % 8;
    Trace.Add("tail" + " = " + Display(tail));
    values[tail] = value;
    Trace.Add("values[" + (tail) + "]" + " = " + Display(values[tail]));
    count = count + 1;
    Trace.Add("count" + " = " + Display(count));
}
public int dequeue() {
    int first = values[front];
    Trace.Add("first" + " = " + Display(first));
    front = (front + 1) % 8;
    Trace.Add("front" + " = " + Display(front));
    count = count - 1;
    Trace.Add("count" + " = " + Display(count));
    Trace.Add("return " + Display(first));
    return first;
}
public int frontValue() {
    Trace.Add("return " + Display(values[front]));
    return values[front];
}
public int findKey(int key) {
    Probes=0;Duplicate=false;
    int slot = ((key % 7) + 7) % 7;
    Trace.Add("slot" + " = " + Display(slot));
    int steps = 0;
    Trace.Add("steps" + " = " + Display(steps));
    while (steps < 7) {
        Probes=steps+1;
        if (used[slot] == 0) {
            Trace.Add("return " + Display(-1));
            return -1;
        }
        if (values[slot] == key) {
            Trace.Add("return " + Display(slot));
            return slot;
        }
        slot = (slot + 1) % 7;
        Trace.Add("slot" + " = " + Display(slot));
        steps = steps + 1;
        Trace.Add("steps" + " = " + Display(steps));
    }
    Trace.Add("return " + Display(-1));
    return -1;
}
public int putKey(int key) {
    Probes=0;Duplicate=false;
    int slot = ((key % 7) + 7) % 7;
    Trace.Add("slot" + " = " + Display(slot));
    int steps = 0;
    Trace.Add("steps" + " = " + Display(steps));
    while (steps < 7) {
        Probes=steps+1;
        if (used[slot] == 0) {
            used[slot] = 1;
            Trace.Add("used[" + (slot) + "]" + " = " + Display(used[slot]));
            values[slot] = key;
            Trace.Add("values[" + (slot) + "]" + " = " + Display(values[slot]));
            count = count + 1;
            Trace.Add("count" + " = " + Display(count));
            Trace.Add("return " + Display(slot));
            return slot;
        }
        if (values[slot] == key) {
            Duplicate=true;
            Trace.Add("// 键已存在，直接返回原槽位");
            Trace.Add("return " + Display(slot));
            return slot;
        }
        slot = (slot + 1) % 7;
        Trace.Add("slot" + " = " + Display(slot));
        steps = steps + 1;
        Trace.Add("steps" + " = " + Display(steps));
    }
    Trace.Add("return " + Display(-1));
    return -1;
}
public int insertKey(int key) {
    if (count >= 32) return 0;
    int parent = 0;
    Trace.Add("parent" + " = " + Display(parent));
    int index = root;
    Trace.Add("index" + " = " + Display(index));
    while (index != 0) {
        parent = index;
        Trace.Add("parent" + " = " + Display(parent));
        if (key < values[index]) {
            index = left[index];
            Trace.Add("index" + " = " + Display(index));
        }
        else {
            index = right[index];
            Trace.Add("index" + " = " + Display(index));
        }
    }
    count = count + 1;
    Trace.Add("count" + " = " + Display(count));
    values[count] = key;
    Trace.Add("values[" + (count) + "]" + " = " + Display(values[count]));
    if (parent == 0) {
        root = count;
        Trace.Add("root" + " = " + Display(root));
    }
    else {
        if (key < values[parent]) {
            left[parent] = count;
            Trace.Add("left[" + (parent) + "]" + " = " + Display(left[parent]));
        }
        else {
            right[parent] = count;
            Trace.Add("right[" + (parent) + "]" + " = " + Display(right[parent]));
        }
    }
    Trace.Add("return " + Display(count));
    return count;
}
public bool CanAddChild(int parent, int side, int key) {
    if (count >= 32 || parent < 1 || parent > count || (side != 0 && side != 1)) return false;
    int index = root;
    while (index != 0 && index != parent)
        index = key < values[index] ? left[index] : right[index];
    if (index == 0) return false;
    return side == 0 ? key < values[parent] && left[parent] == 0
                     : key >= values[parent] && right[parent] == 0;
}
public int addChild(int parent, int side, int key) {
    if (!CanAddChild(parent, side, key)) return 0;
    count++;
    values[count] = key;
    if (side == 0) left[parent] = count;
    else right[parent] = count;
    Trace.Add("count = " + count);
    Trace.Add("values[" + count + "] = " + key);
    Trace.Add((side == 0 ? "left[" : "right[") + parent + "] = " + count);
    Trace.Add("return " + count);
    return count;
}
public int searchTree(int key) {
    int index = root;
    Trace.Add("index" + " = " + Display(index));
    while (index != 0) {
        if (key == values[index]) {
            Trace.Add("return " + Display(index));
            return index;
        }
        if (key < values[index]) {
            index = left[index];
            Trace.Add("index" + " = " + Display(index));
        }
        else {
            index = right[index];
            Trace.Add("index" + " = " + Display(index));
        }
    }
    Trace.Add("return " + Display(0));
    return 0;
}
public void heapPush(int value) {
    int i = count;
    Trace.Add("i" + " = " + Display(i));
    count = count + 1;
    Trace.Add("count" + " = " + Display(count));
    while (i > 0) {
        int parent = (i - 1) / 2;
        Trace.Add("parent" + " = " + Display(parent));
        if (values[parent] <= value) {
            break;
        }
        values[i] = values[parent];
        Trace.Add("values[" + (i) + "]" + " = " + Display(values[i]));
        i = parent;
        Trace.Add("i" + " = " + Display(i));
    }
    values[i] = value;
    Trace.Add("values[" + (i) + "]" + " = " + Display(values[i]));
}
public int heapPop() {
    int minimum = values[0];
    Trace.Add("minimum" + " = " + Display(minimum));
    count = count - 1;
    Trace.Add("count" + " = " + Display(count));
    int last = values[count];
    Trace.Add("last" + " = " + Display(last));
    int i = 0;
    Trace.Add("i" + " = " + Display(i));
    while (2 * i + 1 < count) {
        int child = 2 * i + 1;
        Trace.Add("child" + " = " + Display(child));
        if (child + 1 < count) {
            if (values[child + 1] < values[child]) {
                child = child + 1;
                Trace.Add("child" + " = " + Display(child));
            }
        }
        if (last <= values[child]) {
            break;
        }
        values[i] = values[child];
        Trace.Add("values[" + (i) + "]" + " = " + Display(values[i]));
        i = child;
        Trace.Add("i" + " = " + Display(i));
    }
    values[i] = last;
    Trace.Add("values[" + (i) + "]" + " = " + Display(values[i]));
    Trace.Add("return " + Display(minimum));
    return minimum;
}
public void setEdge(int fromId, int toId, int exists) {
    edges[fromId * 16 + toId] = exists;
    Trace.Add("edges[" + (fromId * 16 + toId) + "]" + " = " + Display(edges[fromId * 16 + toId]));
    edges[toId * 16 + fromId] = exists;
    Trace.Add("edges[" + (toId * 16 + fromId) + "]" + " = " + Display(edges[toId * 16 + fromId]));
    visitedCount = 0;
    Trace.Add("visitedCount" + " = " + Display(visitedCount));
}
public void breadthFirst(int start) {
    int[] seen = new int[16];
    int[] queue = new int[16];
    int read = 0;
    Trace.Add("read" + " = " + Display(read));
    int write = 1;
    Trace.Add("write" + " = " + Display(write));
    queue[0] = start;
    Trace.Add("queue[" + (0) + "]" + " = " + Display(queue[0]));
    seen[start] = 1;
    Trace.Add("seen[" + (start) + "]" + " = " + Display(seen[start]));
    visitedCount = 0;
    Trace.Add("visitedCount" + " = " + Display(visitedCount));
    while (read < write) {
        int current = queue[read];
        Trace.Add("current" + " = " + Display(current));
        read = read + 1;
        Trace.Add("read" + " = " + Display(read));
        order[visitedCount] = current;
        Trace.Add("order[" + (visitedCount) + "]" + " = " + Display(order[visitedCount]));
        visitedCount = visitedCount + 1;
        Trace.Add("visitedCount" + " = " + Display(visitedCount));
        int other = 0;
        Trace.Add("other" + " = " + Display(other));
        while (other < vertices) {
            if (edges[current * 16 + other] == 1) {
                if (seen[other] == 0) {
                    seen[other] = 1;
                    Trace.Add("seen[" + (other) + "]" + " = " + Display(seen[other]));
                    queue[write] = other;
                    Trace.Add("queue[" + (write) + "]" + " = " + Display(queue[write]));
                    write = write + 1;
                    Trace.Add("write" + " = " + Display(write));
                }
            }
            other = other + 1;
            Trace.Add("other" + " = " + Display(other));
        }
    }
}
public void bubbleStep() {
    Trace.Add("// 比较 "+values[cursor]+" 和 "+values[cursor+1]+(values[cursor]>values[cursor+1]?"，交换":"，保持原顺序"));
    if (values[cursor] > values[cursor + 1]) {
        int saved = values[cursor];
        Trace.Add("saved" + " = " + Display(saved));
        values[cursor] = values[cursor + 1];
        Trace.Add("values[" + (cursor) + "]" + " = " + Display(values[cursor]));
        values[cursor + 1] = saved;
        Trace.Add("values[" + (cursor + 1) + "]" + " = " + Display(values[cursor + 1]));
    }
    cursor = cursor + 1;
    Trace.Add("cursor" + " = " + Display(cursor));
    if (cursor == count - roundIndex - 1) {
        cursor = 0;
        Trace.Add("cursor" + " = " + Display(cursor));
        roundIndex = roundIndex + 1;
        Trace.Add("roundIndex" + " = " + Display(roundIndex));
    }
}
public void beginSearch(int key) {
    target = key;
    Trace.Add("target" + " = " + Display(target));
    low = 0;
    Trace.Add("low" + " = " + Display(low));
    high = count - 1;
    Trace.Add("high" + " = " + Display(high));
    found = -1;
    Trace.Add("found" + " = " + Display(found));
}
public void binaryStep() {
    int mid = (low + high) / 2;
    Trace.Add("mid" + " = " + Display(mid));
    Trace.Add("// values["+mid+"] = "+values[mid]+"，"+(values[mid]==target?"命中目标":values[mid]<target?"小于目标，保留右半区间":"大于目标，保留左半区间"));
    if (values[mid] == target) {
        found = mid;
        Trace.Add("found" + " = " + Display(found));
    }
    else {
        if (values[mid] < target) {
            low = mid + 1;
            Trace.Add("low" + " = " + Display(low));
        }
        else {
            high = mid - 1;
            Trace.Add("high" + " = " + Display(high));
        }
    }
}
public void Run(string name, params int[] args) {
Trace.Clear(); Result=null; Probes=0; Duplicate=false;
switch(name) {
case "removeNode": RemoveNode(args[0]);break;
case "removeVertex": RemoveVertex(args[0]);break;
case "makeNode": Node created = makeNode(args[0]); created.Name = Name(Nodes.Count); Nodes.Add(created); break;
case "connect": connect(Ref(args[0]), Ref(args[1])); break;
case "setHead": setHead(Ref(args[0])); break;
case "insertAfter": insertAfter(Ref(args[0]), Ref(args[1])); break;
case "skipNext": skipNext(Ref(args[0])); break;
case "reverseList": reverseList(); break;
case "appendValue": appendValue(args[0]); break;
case "swapAt": swapAt(args[0], args[1]); break;
case "insertAt": insertAt(args[0], args[1]); break;
case "eraseAt": eraseAt(args[0]); break;
case "push": push(args[0]); break;
case "pop": Result = pop(); break;
case "peek": Result = peek(); break;
case "enqueue": enqueue(args[0]); break;
case "dequeue": Result = dequeue(); break;
case "frontValue": Result = frontValue(); break;
case "findKey": Result = findKey(args[0]); break;
case "putKey": Result = putKey(args[0]); break;
case "insertKey": Result = insertKey(args[0]); break;
case "addChild": Result = addChild(args[0],args[1],args[2]); break;
case "searchTree": Result = searchTree(args[0]); break;
case "heapPush": heapPush(args[0]); break;
case "heapPop": Result = heapPop(); break;
case "setEdge": setEdge(args[0], args[1], args[2]); break;
case "breadthFirst": breadthFirst(args[0]); break;
case "bubbleStep": bubbleStep(); break;
case "beginSearch": beginSearch(args[0]); break;
case "binaryStep": binaryStep(); break;
case "eraseQueueAt": eraseQueueAt(args[0]); break;
case "resetPass": resetPass(); break;
case "insertSorted": insertSorted(args[0]); break;
case "eraseSlot": eraseSlot(args[0]); break;
case "cutHeap": cutHeap(args[0], args[1]); break;
case "eraseHeap": eraseHeap(args[0]); break;
case "rebuildHeap": rebuildHeap(); break;
case "cutBst": cutBst(args[0], args[1]); break;
case "eraseBst": eraseBst(args[0]); break;
case "rebuildBst": rebuildBst(); break;
case "addVertex": addVertex(); break;
case "appendSort": appendValue(args[0]); resetPass(); break;
case "eraseSort": eraseAt(args[0]); resetPass(); break;
case "eraseSearch": eraseAt(args[0]); beginSearch(target); break;
default: throw new ArgumentException(name);
}
}
}
