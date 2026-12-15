public partial class Model {
public int vertices=5, editing;
public int[] active={1,1,1,1,1,0,0,0,0,0,0,0,0,0,0,0}, missing=new int[33], cut=new int[33];
public void eraseQueueAt(int slot) {
    int offset;
    offset = (slot - front + 8) % 8;
    Trace.Add("offset = "+offset);
    if (offset >= count) {
        Trace.Add("// 这个槽位不在队列内");
        return;
    }
    Trace.Add("// 移除槽位 ["+slot+"] 的 "+values[slot]+"，后续元素依次前移");
    while (offset + 1 < count) {
        values[(front + offset) % 8] = values[(front + offset + 1) % 8];
        Trace.Add("values["+((front+offset)%8)+"] = "+values[(front+offset)%8]);
        offset += 1;
    }
    count -= 1;
    Trace.Add("count = "+count);
}

public void resetPass() {
    roundIndex = 0;
    cursor = 0;
    Trace.Add("// 从第一对重新比较");
    Trace.Add("roundIndex = 0");
    Trace.Add("cursor = 0");
}

public void insertSorted(int key) {
    int i;
    i = count;
    Trace.Add("// 从末尾向前，将严格大于 "+key+" 的元素右移");
    while (i > 0 && values[i - 1] > key) {
        values[i] = values[i - 1];
        Trace.Add("values["+i+"] = "+values[i]);
        i -= 1;
    }
    values[i] = key;
    Trace.Add("values["+i+"] = "+values[i]);
    count += 1;
    Trace.Add("count = "+count);
    Trace.Add("// 重新设置查找区间");
    beginSearch(target);
}

public void eraseSlot(int slot) {
    int i, key;
    if (used[slot] == 0) {
        Trace.Add("// 当前槽位为空");
        return;
    }
    used[slot] = 0;
    count -= 1;
    Trace.Add("used["+slot+"] = 0");
    Trace.Add("count = "+count);
    Trace.Add("// 逐个取出并重插后续键，避免查找在空槽提前停止");
    i = (slot + 1) % 7;
    while (used[i] != 0) {
        key = values[i];
        used[i] = 0;
        count -= 1;
        int before=Trace.Count;
        int destination=putKey(key);
        // Keep the nested call on one line, without a misleading early return.
        Trace.RemoveRange(before,Trace.Count-before);
        Trace.Add("// 键 "+key+"　["+i+"] → ["+destination+"]，探测 "+Probes+" 次");
        i = (i + 1) % 7;
    }
    Probes=0;Duplicate=false;
}

public void cutHeap(int parent, int child) {
    editing = 1;
    cut[child] = 1;
    Trace.Add("// 断开 ["+parent+"] 到 ["+child+"] 的连线");
    Trace.Add("editing = 1");
    Trace.Add("cut["+child+"] = 1");
}

public void eraseHeap(int node) {
    missing[node] = 1;
    editing = 1;
    Trace.Add("missing["+node+"] = 1");
    Trace.Add("editing = 1");
    Trace.Add("// 删除节点并断开相邻连线");
}

public void rebuildHeap() {
    int i, n;
    int[] saved = new int[33];
    i = 0;
    n = 0;
    while (i < count) {
        if (missing[i] == 0) {
            saved[n] = values[i];
            n += 1;
        }
        missing[i] = 0;
        cut[i] = 0;
        i += 1;
    }
    count = 0;
    editing = 0;
    Trace.Add("// 保留 "+n+" 个节点，按原下标顺序重新入堆");
    Trace.Add("count = 0");
    Trace.Add("editing = 0");
    i = 0;
    while (i < n) {
        Trace.Add("heapPush("+saved[i]+")");
        int before=Trace.Count;
        heapPush(saved[i]);
        Trace.RemoveRange(before,Trace.Count-before);
        i += 1;
    }
    Trace.Add("// 重建完成，堆中元素数为 "+count);
}

public void cutBst(int parent, int child) {
    editing = 1;
    Trace.Add("editing = 1");
    if (left[parent] == child) {
        left[parent] = 0;
        Trace.Add("left["+parent+"] = 0");
    } else {
        right[parent] = 0;
        Trace.Add("right["+parent+"] = 0");
    }
    Trace.Add("// 断开父子连线");
}

public void eraseBst(int node) {
    int i;
    missing[node] = 1;
    editing = 1;
    Trace.Add("missing["+node+"] = 1");
    Trace.Add("editing = 1");
    i = 1;
    while (i <= count) {
        if (left[i] == node) {
            left[i] = 0;
            Trace.Add("left["+i+"] = 0");
        }
        if (right[i] == node) {
            right[i] = 0;
            Trace.Add("right["+i+"] = 0");
        }
        i += 1;
    }
    left[node] = 0;
    right[node] = 0;
    Trace.Add("left["+node+"] = 0");
    Trace.Add("right["+node+"] = 0");
    if (root == node) {
        root = 0;
        Trace.Add("root = 0");
    }
    Trace.Add("// 删除节点并断开相邻连线");
}

public void rebuildBst() {
    int i, n;
    int[] saved = new int[33];
    i = 1;
    n = 0;
    while (i <= count) {
        if (missing[i] == 0) {
            saved[n] = values[i];
            n += 1;
        }
        missing[i] = 0;
        left[i] = 0;
        right[i] = 0;
        i += 1;
    }
    count = 0;
    editing = 0;
    root = 0;
    Trace.Add("// 保留 "+n+" 个节点，按原编号顺序重新插入");
    Trace.Add("count = 0");
    Trace.Add("editing = 0");
    Trace.Add("root = 0");
    i = 0;
    while (i < n) {
        Trace.Add("insertKey("+saved[i]+")");
        int before=Trace.Count;
        insertKey(saved[i]);
        Trace.RemoveRange(before,Trace.Count-before);
        i += 1;
    }
    Trace.Add("// 重建完成，树中节点数为 "+count);
}

public void addVertex() {
    int i;
    i = 0;
    while (i < vertices && active[i] != 0) {
        i += 1;
    }
    if (i == 16) {
        Trace.Add("// 顶点数已达上限");
        return;
    }
    if (i == vertices) {
        vertices += 1;
        Trace.Add("vertices = "+vertices);
    }
    active[i] = 1;
    Removed.Remove(i);
    visitedCount = 0;
    Trace.Add("// 新建顶点 "+Name(i));
    Trace.Add("active["+i+"] = 1");
    Trace.Add("visitedCount = 0");
}
}
