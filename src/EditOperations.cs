public partial class Model {
public int vertices=5, editing;
public int[] active={1,1,1,1,1,0,0,0,0,0,0,0,0,0,0,0}, missing=new int[33], cut=new int[33];
public void eraseQueueAt(int slot) {
    int offset;
    offset = (slot - front + 8) % 8;
    if (offset >= count) {
        return;
    }
    while (offset + 1 < count) {
        values[(front + offset) % 8] = values[(front + offset + 1) % 8];
        offset += 1;
    }
    count -= 1;
    Trace.Add("// 移除所选元素");
}

public void resetPass() {
    roundIndex = 0;
    cursor = 0;
    Trace.Add("// 从第一对重新比较");
}

public void insertSorted(int key) {
    int i;
    i = count;
    while (i > 0 && values[i - 1] > key) {
        values[i] = values[i - 1];
        i -= 1;
    }
    values[i] = key;
    count += 1;
    beginSearch(target);
    Trace.Add("// 有序插入");
}

public void eraseSlot(int slot) {
    int i, key;
    if (used[slot] == 0) {
        return;
    }
    used[slot] = 0;
    count -= 1;
    i = (slot + 1) % 7;
    while (used[i] != 0) {
        key = values[i];
        used[i] = 0;
        count -= 1;
        putKey(key);
        i = (i + 1) % 7;
    }
    Trace.Add("// 删除并修复探查序列");
}

public void cutHeap(int parent, int child) {
    editing = 1;
    cut[child] = 1;
    Trace.Add("// 断开父子连线");
}

public void eraseHeap(int node) {
    missing[node] = 1;
    editing = 1;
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
    i = 0;
    while (i < n) {
        heapPush(saved[i]);
        i += 1;
    }
    Trace.Add("// 用剩余节点重建");
}

public void cutBst(int parent, int child) {
    editing = 1;
    if (left[parent] == child) {
        left[parent] = 0;
    } else {
        right[parent] = 0;
    }
    Trace.Add("// 断开父子连线");
}

public void eraseBst(int node) {
    int i;
    missing[node] = 1;
    editing = 1;
    i = 1;
    while (i <= count) {
        if (left[i] == node) {
            left[i] = 0;
        }
        if (right[i] == node) {
            right[i] = 0;
        }
        i += 1;
    }
    left[node] = 0;
    right[node] = 0;
    if (root == node) {
        root = 0;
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
    i = 0;
    while (i < n) {
        insertKey(saved[i]);
        i += 1;
    }
    Trace.Add("// 用剩余节点重建");
}

public void addVertex() {
    int i;
    i = 0;
    while (i < vertices && active[i] != 0) {
        i += 1;
    }
    if (i == 16) {
        return;
    }
    if (i == vertices) {
        vertices += 1;
    }
    active[i] = 1;
    Removed.Remove(i);
    visitedCount = 0;
    Trace.Add("// 新建顶点");
}
}