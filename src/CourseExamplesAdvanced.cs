using System;
using System.Collections.Generic;
using System.Linq;

public sealed partial class CourseExample {
    public static CourseExample BuildAdvanced(Session session, int value, string exampleId) {
        var example = new CourseExample();
        switch (exampleId) {
            case "bst-inorder": example.InorderWalk(session.m); break;
            case "bst-insert": example.InsertIntoTree(session.m, value); break;
            case "heap-sift-up": example.SiftUpExample(session.m, value); break;
            case "heap-sift-down": example.SiftDownExample(session.m); break;
            case "graph-dfs": example.DepthFirstExample(session); break;
            case "graph-distance": example.DistanceExample(session, value); break;
            case "sort-insertion": example.InsertionExample(session.m); break;
            case "sort-quick": example.QuickExample(session.m); break;
            case "sort-merge": example.MergeExample(session.m); break;
            case "search-lower": example.BoundExample(session.m, value, false); break;
            case "search-range": example.BoundExample(session.m, value, true); break;
            default: throw new ArgumentException("未知的课程示例", "exampleId");
        }
        return example;
    }

    bool TreeReady(Model m) {
        if (m.editing == 0) return true;
        At(0, -1, "当前结构有手动断开的节点或边。请在画布上重建后，再观察完整算法。");
        return false;
    }

    void InorderWalk(Model m) {
        Title = "非递归中序遍历"; Page = 46;
        Row("int stack[32], top = 0;", "stack = []", "int[] stack = new int[32]; int top = 0;");
        Row("int p = root;", "p = root");
        Row("while (p != 0 || top > 0) {", "while p or stack:");
        Row("    while (p != 0) {", "    while p:");
        Row("        stack[top++] = p;", "        stack.append(p)");
        Row("        p = left[p];", "        p = left[p]");
        Row("    }", "");
        Row("    p = stack[--top];", "    p = stack.pop()");
        Row("    visit(values[p]);", "    visit(values[p])");
        Row("    p = right[p];", "    p = right[p]");
        Row("}", "");
        if (!TreeReady(m)) return;
        int p = m.root;
        var path = new Stack<int>();
        var output = new List<int>();
        At(1, p == 0 ? -1 : p, p == 0 ? "根为空，遍历结果为空。" : "从根出发，栈里保存回程时还要访问的节点。");
        while (p != 0 || path.Count > 0) {
            while (p != 0) {
                path.Push(p);
                At(4, p, "将节点 [" + p + "] 压栈。栈底到栈顶：" + string.Join(" → ", path.Reverse()) + "。");
                int left = m.left[p];
                At(5, left == 0 ? p : left, left == 0 ? "左孩子为空，从栈中取出最近的祖先。" : "继续向左走到 [" + left + "]。");
                p = left;
            }
            p = path.Pop();
            At(7, p, "弹出 [" + p + "]，它的左子树已访问完毕。");
            output.Add(m.values[p]);
            At(8, p, "访问 " + m.values[p] + "。目前的中序序列：" + string.Join("、", output) + "。");
            int right = m.right[p];
            At(9, right == 0 ? p : right, right == 0 ? "右孩子为空，返回栈中继续。" : "进入右子树 [" + right + "]，重新寻找最左节点。");
            p = right;
        }
        At(2, -1, output.Count == 0 ? "栈为空，遍历结束。" : "指针和栈都为空。得到升序序列 " + string.Join("、", output) + "。");
    }

    void InsertIntoTree(Model m, int value) {
        Title = "二叉排序树插入"; Page = 76;
        Row("if (count == 32) return 0;", "if count == 32: return 0");
        Row("int parent = 0, p = root;", "parent, p = 0, root");
        Row("while (p != 0) {", "while p:");
        Row("    parent = p;", "    parent = p");
        Row("    if (key < values[p]) p = left[p];", "    if key < values[p]: p = left[p]");
        Row("    else p = right[p];", "    else: p = right[p]"); Row("}", "");
        Row("int n = ++count; values[n] = key;", "count += 1; n = count; values[n] = key");
        Row("if (parent == 0) root = n;", "if parent == 0: root = n");
        Row("else if (key < values[parent]) left[parent] = n;", "elif key < values[parent]: left[parent] = n");
        Row("else right[parent] = n;", "else: right[parent] = n");
        Row("return n;", "return n");
        if (!TreeReady(m)) return;
        if (m.count == 32) { At(0, -1, "树中已经有 32 个节点，结束插入。"); return; }
        int p = m.root, parent = 0;
        At(1, p == 0 ? -1 : p, "插入键 " + value + "，从根开始定位父节点。");
        while (p != 0) {
            parent = p;
            At(3, p, "记住父节点 [" + p + "]，它的键为 " + m.values[p] + "。");
            bool smaller = value < m.values[p];
            p = smaller ? m.left[p] : m.right[p];
            At(smaller ? 4 : 5, p == 0 ? parent : p,
               (smaller ? "键较小，走左侧。" : "键大于或等于当前值，走右侧。") + (p == 0 ? "这里有空位。" : "继续比较下一层。"));
        }
        int created = m.count + 1;
        At(7, parent == 0 ? -1 : parent, "为新节点分配编号 [" + created + "]，写入 " + value + "。");
        bool left = parent > 0 && value < m.values[parent];
        At(parent == 0 ? 8 : left ? 9 : 10, created, parent == 0 ? "新节点成为根。" :
            "把新节点接到 [" + parent + "] 的" + (left ? "左" : "右") + "侧。", new Command("insertKey", value));
        At(11, created, "返回新节点编号 " + created + "。");
    }

    void SiftUpExample(Model m, int value) {
        Title = "插入并上浮"; Page = 97;
        Row("if (count == 32) return;", "if count == 32: return");
        Row("int i = count; values[count++] = key;", "i = count; values[count] = key; count += 1");
        Row("while (i > 0) {", "while i > 0:");
        Row("    int parent = (i - 1) / 2;", "    parent = (i - 1) // 2");
        Row("    if (values[parent] <= values[i]) break;", "    if values[parent] <= values[i]: break");
        Row("    swapAt(i, parent);", "    values[i], values[parent] = values[parent], values[i]");
        Row("    i = parent;", "    i = parent"); Row("}", "");
        if (!TreeReady(m)) return;
        if (m.count == 32) { At(0, -1, "堆已满，不能追加。"); return; }
        int i = m.count;
        At(0, -1, "把 " + value + " 插到完全二叉树的下一个空位。");
        At(1, i, "将新值放入下标 " + i + "。", new Command("appendValue", value));
        while (i > 0) {
            int parent = (i - 1) / 2;
            At(3, parent, "下标 " + i + " 的双亲是 [" + parent + "]，键为 " + m.values[parent] + "。");
            if (m.values[parent] <= value) {
                At(4, i, "双亲的值不大于 " + value + "，小根堆条件已经成立。");
                return;
            }
            At(5, parent, value + " 比双亲小，交换这两个节点的值。", new Command("swapAt", i, parent));
            i = parent;
            At(6, i, "新值现在位于 [" + i + "]。");
        }
        At(2, 0, "新值抵达根，调整结束。");
    }

    void SiftDownExample(Model m) {
        Title = "删除堆顶并下沉"; Page = 97;
        Row("if (count == 0) return;", "if count == 0: return");
        Row("swapAt(0, count - 1);", "values[0], values[count-1] = values[count-1], values[0]");
        Row("--count;", "count -= 1");
        Row("int p = 0;", "p = 0");
        Row("while (2*p + 1 < count) {", "while 2*p + 1 < count:");
        Row("    int c = 2*p + 1;", "    c = 2*p + 1");
        Row("    if (c+1 < count && values[c+1] < values[c]) c++;", "    if c+1 < count and values[c+1] < values[c]: c += 1");
        Row("    if (values[p] <= values[c]) break;", "    if values[p] <= values[c]: break");
        Row("    swapAt(p, c);", "    values[p], values[c] = values[c], values[p]");
        Row("    p = c;", "    p = c"); Row("}", "");
        if (!TreeReady(m)) return;
        if (m.count == 0) { At(0, -1, "空堆没有堆顶。"); return; }
        int n = m.count - 1, old = m.values[0], tail = m.values[n];
        At(0, 0, "取出堆顶最小值 " + old + "。");
        At(1, 0, "把末尾的 " + tail + " 调到根。", new Command("swapAt", 0, n));
        At(2, n == 0 ? -1 : 0, "移除最后一个位置，有效长度变为 " + n + "。", new Command("eraseAt", n));
        int p = 0;
        while (2 * p + 1 < n) {
            int child = 2 * p + 1;
            At(5, child, "左孩子下标为 " + child + "。");
            if (child + 1 < n && m.values[child+1] < m.values[child]) child++;
            At(6, child, "本层较小的孩子是 " + m.values[child] + "。");
            if (tail <= m.values[child]) {
                At(7, p, tail + " 不大于较小的孩子，停止下沉。"); return;
            }
            At(8, child, "交换 " + tail + " 与 " + m.values[child] + "。", new Command("swapAt", p, child));
            p = child;
            At(9, p, "继续检查下标 " + p + " 的孩子。");
        }
        At(4, n == 0 ? -1 : p, n == 0 ? "堆已清空。" : "已到叶子位置，堆调整完成。");
    }

    static bool IsVertex(Model m, int v) {
        return v >= 0 && v < m.vertices && m.active[v] != 0;
    }

    void DepthFirstExample(Session s) {
        Title = "深度优先遍历与回溯"; Page = 64;
        Row("void dfs(int v) {", "def dfs(v):", "static void dfs(int v) {");
        Row("    seen[v] = 1; visit(v);", "    seen[v] = True; visit(v)");
        Row("    for (int w = 0; w < vertices; w++) {", "    for w in range(vertices):");
        Row("        if (edges[16*v+w] && !seen[w]) {", "        if edges[16*v+w] and not seen[w]:", "        if (edges[16*v+w] != 0 && seen[w] == 0) {");
        Row("            dfs(w);", "            dfs(w)");
        Row("        }", ""); Row("    }", ""); Row("    return;", "    return"); Row("}", "");
        Row("// Call dfs(start) with seen[] initially zero.", "# 调用 dfs(start) 前，seen 全部为假。");
        int start = s.selected;
        if (!IsVertex(s.m, start)) { At(9, -1, "请先在画布里选择起点。"); return; }
        var seen = new bool[s.m.vertices];
        var order = new List<string>();
        At(9, start, "从顶点 " + Model.Name(start) + " 出发，按顶点编号从小到大检查邻接矩阵。");
        DepthVisit(s.m, start, seen, order);
        At(7, start, "递归全部返回。访问次序为 " + string.Join(" → ", order) + "。");
    }

    void DepthVisit(Model m, int v, bool[] seen, List<string> order) {
        seen[v] = true; order.Add(Model.Name(v));
        At(1, v, "首次访问 " + Model.Name(v) + "。现有次序：" + string.Join(" → ", order) + "。");
        for (int w = 0; w < m.vertices; w++) {
            if (m.edges[16*v+w] == 0) continue;
            if (seen[w]) { At(3, w, Model.Name(v) + " 与 " + Model.Name(w) + " 相邻，后者已有标记，跳过。"); continue; }
            At(4, w, "暂存 " + Model.Name(v) + " 的检查位置，深入 " + Model.Name(w) + "。");
            DepthVisit(m, w, seen, order);
            At(2, v, "回到 " + Model.Name(v) + "，继续检查编号大于 " + w + " 的邻点。");
        }
        At(7, v, Model.Name(v) + " 的邻点检查完毕，本层调用返回。");
    }

    void DistanceExample(Session s, int target) {
        Title = "无权最短路径"; Page = 66;
        Row("int dist[16], prev[16], queue[16];", "dist, prev, queue = [-1]*16, [-1]*16, [0]*16", "int[] dist = new int[16], prev = new int[16], queue = new int[16];");
        Row("for (int v = 0; v < 16; v++) dist[v] = prev[v] = -1;", "# -1 表示尚未到达");
        Row("int read = 0, end = 1;", "read, end = 0, 1");
        Row("queue[0] = start; dist[start] = 0;", "queue[0] = start; dist[start] = 0");
        Row("while (read < end) {", "while read < end:");
        Row("    int v = queue[read++];", "    v = queue[read]; read += 1");
        Row("    for (int w = 0; w < vertices; w++) {", "    for w in range(vertices):");
        Row("        if (edges[16*v+w] == 0 || dist[w] != -1) continue;", "        if not edges[16*v+w] or dist[w] != -1: continue");
        Row("        dist[w] = dist[v] + 1;", "        dist[w] = dist[v] + 1");
        Row("        prev[w] = v;", "        prev[w] = v");
        Row("        queue[end++] = w;", "        queue[end] = w; end += 1");
        Row("    }", ""); Row("}", "");
        Row("if (dist[target] < 0) return;", "if dist[target] < 0: return");
        Row("for (int w = target; w != -1; w = prev[w])", "w = target");
        Row("    visit(w);  // endpoint to source", "while w != -1: visit(w); w = prev[w]");
        int[] dist = Enumerable.Repeat(-1, s.m.vertices).ToArray();
        int[] prev = Enumerable.Repeat(-1, s.m.vertices).ToArray();
        Action<int,int,string> step = (line,node,explanation) => {
            At(line,node,explanation);
            var labels = new string[s.m.vertices];
            for(int v=0; v<labels.Length; v++){
                if(!IsVertex(s.m,v))continue;
                labels[v]=dist[v]<0?"d=∞":"d="+dist[v];
                if(prev[v]>=0)labels[v]+=" ← "+Model.Name(prev[v]);
            }
            Steps[Steps.Count-1].VertexLabels=labels;
        };
        int start = s.selected;
        if (!IsVertex(s.m, start)) { step(0, -1, "请先选择一个起点。"); return; }
        if (!IsVertex(s.m, target)) { step(0, start, "终点编号 "+target+" 不在当前图中，请输入一个存在的顶点编号。"); return; }
        var q = new Queue<int>(); q.Enqueue(start); dist[start] = 0;
        step(3, start, "从 " + Model.Name(start) + " 寻找通往 " + Model.Name(target) + " 的最短路。源点距离为 0，其余顶点为 -1。");
        while (q.Count != 0) {
            int v = q.Dequeue(); step(5, v, Model.Name(v) + " 出队，距离为 " + dist[v] + "。");
            for (int w = 0; w < s.m.vertices; w++) {
                if (s.m.edges[16*v+w] == 0 || dist[w] != -1) continue;
                dist[w] = dist[v] + 1;
                step(8, w, "首次抵达 " + Model.Name(w) + "，最少需要 " + dist[w] + " 条边。");
                prev[w] = v; step(9, w, "记录它的前驱 " + Model.Name(v) + "，稍后可以还原路径。");
                q.Enqueue(w);
                step(10, w, "队列从首到尾：" + string.Join("、", q.Select(Model.Name)) + "。");
            }
        }
        int unreachable = Enumerable.Range(0, s.m.vertices).Count(v => IsVertex(s.m,v) && dist[v] == -1);
        if(dist[target]<0){step(13,target,"队列已空，终点 "+Model.Name(target)+" 的距离仍为 -1，从所选起点不可达。");return;}
        step(14, target, "从终点 " + Model.Name(target) + " 沿前驱回溯。");
        var path = new List<string>();
        for (int w = target; w != -1; w = prev[w]) {
            path.Add(Model.Name(w)); step(15, w, "回溯：" + string.Join(" ← ", path) + "。");
        }
        path.Reverse();
        step(15, start, "正向路径 " + string.Join(" → ", path) + "，长度 " + dist[target] + "。另有 " + unreachable + " 个顶点不可达。");
    }

    static void SwapValues(int[] values, int i, int j) {
        int temp = values[i]; values[i] = values[j]; values[j] = temp;
    }
    void InsertionExample(Model m) {
        Title = "直接插入排序"; Page = 91;
        Row("for (int i = 1; i < count; i++) {", "for i in range(1, count):");
        Row("    int j = i;", "    j = i");
        Row("    while (j > 0 && values[j] < values[j-1]) {", "    while j > 0 and values[j] < values[j-1]:");
        Row("        swapAt(j, j-1);", "        values[j], values[j-1] = values[j-1], values[j]");
        Row("        j--;", "        j -= 1"); Row("    }", ""); Row("}", "");
        int[] a = (int[])m.values.Clone();
        At(0, m.count == 0 ? -1 : 0, m.count==0 ? "顺序表为空。" : "首元素自成一个有序段。后面的元素依次插入该段。");
        Focus(0, Math.Min(0,m.count-1));
        for (int i = 1; i < m.count; i++) {
            int j = i, key = a[i];
            At(1, i, "取出本轮待插入值 " + key + "，左侧已有 " + i + " 个有序元素。");
            Focus(0, i-1);
            while (j > 0 && a[j] < a[j-1]) {
                At(2, j-1, key + " 比左邻 " + a[j-1] + " 小，要向前移动。");
                Focus(j-1, j);
                SwapValues(a, j, j-1);
                At(3, j-1, "交换相邻元素，将 " + key + " 左移一位。", new Command("swapAt", j, j-1));
                Focus(j-1, j);
                j--;
            }
            At(2, j, "本轮落在下标 " + j + "，区间 [0, " + i + "] 已有序。相等时停止，保留原次序。");
            Focus(0, i);
        }
        At(0, -1, "排序完成，共 " + m.count + " 个元素。");
        Focus(0, m.count-1);
    }

    void QuickExample(Model m) {
        Title = "快速排序与划分"; Page = 94;
        Row("void quick(int lo, int hi) {", "def quick(lo, hi):", "static void quick(int lo, int hi) {");
        Row("    if (lo >= hi) return;", "    if lo >= hi: return");
        Row("    int pivot = values[hi], cut = lo;", "    pivot, cut = values[hi], lo");
        Row("    for (int j = lo; j < hi; j++) {", "    for j in range(lo, hi):");
        Row("        if (values[j] <= pivot) {", "        if values[j] <= pivot:");
        Row("            swapAt(cut, j);", "            values[cut], values[j] = values[j], values[cut]");
        Row("            cut++;", "            cut += 1"); Row("        }", ""); Row("    }", "");
        Row("    swapAt(cut, hi);", "    values[cut], values[hi] = values[hi], values[cut]");
        Row("    quick(lo, cut - 1);", "    quick(lo, cut - 1)");
        Row("    quick(cut + 1, hi);", "    quick(cut + 1, hi)"); Row("}", "");
        Row("// Start with quick(0, count - 1).", "# 从 quick(0, count - 1) 开始");
        At(13, -1, "用区间末尾元素作枢轴，先完成一次划分，再递归处理两侧。");
        QuickPartition((int[])m.values.Clone(), 0, m.count-1);
        At(13, -1, "所有子区间处理完毕。");
        Focus(0, m.count-1);
    }
    void QuickPartition(int[] a, int lo, int hi) {
        if (lo >= hi) {
            At(1, lo == hi ? lo : -1, lo == hi ? "区间只剩下标 " + lo + "，直接返回。" : "当前子区间为空，直接返回。");
            Focus(lo, hi);return;
        }
        int pivot = a[hi], cut = lo;
        At(2, hi, "处理 [" + lo + ", " + hi + "]，选取枢轴 " + pivot + "。");
        Focus(lo, hi);
        for (int j = lo; j < hi; j++) {
            At(4, j, "比较 " + a[j] + " 和枢轴 " + pivot + "，左区间的下一个位置是 " + cut + "。");
            Focus(j, hi, true);
            if (a[j] > pivot) continue;
            if (cut != j) {
                SwapValues(a, cut, j);
                At(5, cut, "交换下标 " + cut + " 与 " + j + "，把较小或相等的值归入左区间。", new Command("swapAt", cut, j));
                Focus(cut, j, true);
            }
            cut++; At(6, cut-1, "左区间扩展到下标 " + (cut-1) + "。");
            Focus(lo, cut-1);
        }
        SwapValues(a, cut, hi);
        At(9, cut, "枢轴 " + pivot + " 落到最终位置 [" + cut + "]。", new Command("swapAt", cut, hi));
        Focus(cut, cut);
        At(10, cut, "递归处理左侧区间。"); Focus(lo, cut-1); QuickPartition(a, lo, cut-1);
        At(11, cut, "左侧完成，递归处理右侧区间。"); Focus(cut+1, hi); QuickPartition(a, cut+1, hi);
    }

    void MergeExample(Model m) {
        Title = "自底向上归并排序"; Page = 98;
        Row("int temp[32], width = 1;", "temp = [0] * count; width = 1", "int[] temp = new int[32]; int width = 1;");
        Row("while (width < count) {", "while width < count:");
        Row("    for (int lo = 0; lo < count; lo += 2*width) {", "    for lo in range(0, count, 2*width):");
        Row("        int mid = lo + width, hi = lo + 2*width;", "        mid, hi = lo + width, lo + 2*width");
        Row("        if (mid > count) mid = count;", "        mid = min(lo + width, count)");
        Row("        if (hi > count) hi = count;", "        hi = min(lo + 2*width, count)");
        Row("        int i = lo, j = mid;", "        i, j = lo, mid");
        Row("        for (int k = lo; k < hi; k++) {", "        for k in range(lo, hi):");
        Row("            if (j == hi || (i < mid && values[i] <= values[j]))", "            if j == hi or (i < mid and values[i] <= values[j]):");
        Row("                temp[k] = values[i++];", "                temp[k] = values[i]; i += 1");
        Row("            else temp[k] = values[j++];", "            else: temp[k] = values[j]; j += 1");
        Row("        }", "");
        Row("        for (int k = lo; k < hi; k++) values[k] = temp[k];", "        values[lo:hi] = temp[lo:hi]");
        Row("    }", ""); Row("    width *= 2;", "    width *= 2"); Row("}", "");
        int[] a = (int[])m.values.Clone();
        At(0, -1, "准备辅助数组。从长度为 1 的有序段开始，两两归并。");
        for (int width = 1; width < m.count; width *= 2) {
            At(1, 0, "本轮每段长度为 " + width + "。");
            for (int lo = 0; lo < m.count; lo += 2*width) {
                int mid = Math.Min(lo+width, m.count), hi = Math.Min(lo+2*width, m.count);
                int left = lo, right = mid;
                var buf = new List<int>();
                At(6, lo, "合并两个有序段 [" + lo + ", " + mid + ") 和 [" + mid + ", " + hi + ")。");
                Focus(lo, hi-1);
                for (int k = lo; k < hi; k++) {
                    bool takeLeft = right == hi || (left < mid && a[left] <= a[right]);
                    int source = takeLeft ? left++ : right++;
                    buf.Add(a[source]);
                    At(takeLeft ? 9 : 10, source, "取" + (takeLeft ? "左" : "右") + "段的 " + a[source] + "，缓冲区为 " + string.Join("、", buf) + "。");
                    Focus(lo, hi-1);
                }
                // The canvas stores the same items throughout a merge; materialize
                // the write-back as a single visual permutation of the interval.
                var edits = new List<Command>();
                for (int k = lo; k < hi; k++) {
                    if (a[k] == buf[k-lo]) continue;
                    int source = Array.IndexOf(a, buf[k-lo], k+1, hi-k-1);
                    SwapValues(a, k, source);
                    edits.Add(new Command("swapAt", k, source));
                }
                At(12, lo, "将缓冲区整体写回 [" + lo + ", " + hi + ")。", edits.ToArray());
                Focus(lo, hi-1);
            }
        }
        At(1, -1, "段长已覆盖全表，归并排序结束。");
        Focus(0, m.count-1);
    }

    void BoundExample(Model m, int key, bool range) {
        Title = range ? "重复值的左右边界" : "折半定位第一个相等值"; Page = 74;
        Row("int lo = 0, hi = count;", "lo, hi = 0, count");
        Row("while (lo < hi) {", "while lo < hi:");
        Row("    int mid = lo + (hi - lo) / 2;", "    mid = lo + (hi - lo) // 2");
        Row("    if (values[mid] < key) lo = mid + 1;", "    if values[mid] < key: lo = mid + 1");
        Row("    else hi = mid;", "    else: hi = mid"); Row("}", "");
        Row("int first = lo;", "first = lo");
        if (range) {
            Row("hi = count;", "hi = count");
            Row("while (lo < hi) {", "while lo < hi:");
            Row("    int mid = lo + (hi - lo) / 2;", "    mid = lo + (hi - lo) // 2");
            Row("    if (values[mid] <= key) lo = mid + 1;", "    if values[mid] <= key: lo = mid + 1");
            Row("    else hi = mid;", "    else: hi = mid"); Row("}", "");
            Row("int occurrences = lo - first;", "occurrences = lo - first");
        } else {
            Row("if (first < count && values[first] == key) return first;", "if first < count and values[first] == key: return first");
            Row("return -1;", "return -1");
        }
        At(0, -1, "目标 " + key + "。先找第一个大于等于它的位置，使用左闭右开区间 [0, " + m.count + ")。");
        Focus(0, m.count-1);
        int first = TraceBound(m, key, 0, false);
        At(6, first < m.count ? first : -1, "左边界为 " + first + "。");
        if (first < m.count) Focus(first, first);
        if (range) {
            At(7, first < m.count ? first : -1, "保持左端点，从这里找第一个严格大于 " + key + " 的位置。");
            Focus(first, m.count-1);
            int end = TraceBound(m, key, first, true);
            At(13, first < end ? first : -1, "相等值占据区间 [" + first + ", " + end + ")，出现 " + (end-first) + " 次。");
            Focus(first, end-1);
        } else if (first < m.count && m.values[first] == key) {
            At(7, first, "验证 values[" + first + "] = " + key + "，这是第一次出现的下标。");
            Focus(first, first);
        } else {
            At(8, -1, "边界落在表尾，或该位置的值更大。返回 -1。");
        }
    }

    int TraceBound(Model m, int key, int lo, bool upper) {
        int hi=m.count;
        while (lo < hi) {
            int mid = lo + (hi-lo)/2;
            At(upper ? 9 : 2, mid, "候选区间 [" + lo + ", " + hi + ")，中点值 " + m.values[mid] + "。");
            Focus(lo, hi-1);
            if (m.values[mid] < key || (upper && m.values[mid] == key)) {
                lo = mid + 1;
                At(upper ? 10 : 3, mid, "这个位置及其左侧均可排除，lo 移到 " + lo + "。");
            } else {
                hi = mid;
                At(upper ? 11 : 4, mid, "中点仍可能是边界，令 hi = " + hi + "。");
            }
            Focus(lo, hi-1);
        }
        return lo;
    }
}
