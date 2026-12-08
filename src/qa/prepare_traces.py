"""Regenerate playback frames and runnable examples from the official cases in exercises.json."""
import ast
import inspect
import json
import re
import sys
from collections import Counter, deque
from heapq import heapify, heappop, heappush
from pathlib import Path

def P1160(text):
    data = iter(map(int, text.split()))
    n = next(data)
    left, right = [0]*(n+1), [0]*(n+1)
    alive = {1}
    head = 1
    show_list(head, right, "1 号学生已经入列，队首和队尾都是 1。", action="init")
    for student in range(2, n+1):
        neighbor, side = next(data), next(data)
        a, b = (left[neighbor], neighbor) if side == 0 else (neighbor, right[neighbor])
        left[student], right[student] = a, b
        if a: right[a] = student
        else: head = student
        if b: left[b] = student
        show_list(head, right, f"把 {student} 接到 {neighbor} 的{'左' if side == 0 else '右'}侧。", active=student,
                  line="left[student], right[student] =")
        alive.add(student)
    for _ in range(next(data)):
        student = next(data)
        if student in alive:
            a, b = left[student], right[student]
            if a: right[a] = b
            else: head = b
            if b: left[b] = a
            show_list(head, right, f"删除 {student}，连接它的原前驱与后继。",
                      line="right[a] = b" if a else "head = b")
            alive.remove(student)
        else:
            show_list(head, right, f"{student} 已离队，重复删除不改变顺序。", line="if student in alive:")
    result = []
    while head:
        result.append(head)
        head = right[head]
    return " ".join(map(str, result))

def P1540(text):
    m, n, *words = map(int, text.split())
    queue, stored = deque(), set()
    show(queue, f"缓存上限为 {m} 个单词，从空队列开始。", action="init")
    misses = 0
    for word in words:
        hit = word in stored
        if not hit:
            misses += 1
            if len(queue) == m: stored.remove(queue.popleft())
            queue.append(word)
            stored.add(word)
        show(queue, f"访问 {word}：{'命中，次序不变' if hit else '未命中，进入队尾'}；已查词典 {misses} 次",
             line="hit = word in stored" if hit else "queue.append(word)")
    return str(misses)

def P1449(text):
    stack = []
    emit("init")
    digits = ""
    for ch in text.strip():
        if ch.isdigit():
            digits += ch
        elif ch == ".":
            value = int(digits)
            emit("read")
            stack.append(value)
            emit("push")
            digits = ""
        elif ch == "@":
            break
        else:
            right = stack.pop()
            emit("popRight")
            left = stack.pop()
            emit("popLeft")
            if ch == "+":
                result = left + right
            elif ch == "-":
                result = left - right
            elif ch == "*":
                result = left * right
            else:
                result = abs(left) // abs(right)
                if (left < 0) != (right < 0):
                    result = -result
            emit("calculate")
            stack.append(result)
            emit("pushResult")
    emit("output")
    return str(stack[-1])

def P1981(text):
    total = 0
    show([total], "累计和从 0 开始。先计算每一段连乘，再合入总和。", action="init")
    for term in text.strip().split("+"):
        product = 1
        for x in map(int, term.split("*")):
            product = product*x % 10000
            show([total, product], f"先处理乘法项，已完成的和为 {total}，当前乘积为 {product}")
        total = (total+product) % 10000
        show([total], f"该乘法项结束，合入总和 {total}")
    return str(total)

def P1427(text):
    stack = []
    show(stack, "先从左到右读整数，遇到 0 停止入栈。", action="init")
    for x in map(int, text.split()):
        if x == 0: break
        stack.append(x)
        show(stack, f"读入 {x}，零为终止标志")
    ans = []
    while stack:
        ans.append(stack.pop())
        show(stack, "取栈顶，当前输出："+" ".join(map(str,ans)))
    return " ".join(map(str,ans))

def P1115(text):
    n,*arr = map(int,text.split())
    best = end = arr[0]
    show([end,best], f"第一项 {arr[0]} 同时初始化局部最优和全局最优。", action="init")
    for x in arr[1:]:
        end = max(x, end+x)
        best = max(best,end)
        show([end,best],f"读入 {x}；左格为必须在此结尾的和，右格为全局最优")
    return str(best)

def P1102(text):
    n,c,*arr = map(int,text.split())
    freq = Counter(arr)
    ans = 0
    show([], f"已建立频数表，共 {len(freq)} 个不同值。累计数对为 0，接下来依次固定 A。", action="init")
    for a in arr:
        ans += freq[a-c]
        show([a,a-c,freq[a-c],ans], f"固定 A={a}，查 B={a-c}；出现次数就是新增数对数")
    return str(ans)

def P3370(text):
    lines = text.splitlines()
    seen = set()
    show(seen, "集合初始为空，逐个读入字符串并去重。", action="init")
    for word in lines[1:]:
        seen.add(word)
        show(sorted(seen),f"插入 {word} 后，不同字符串数为 {len(seen)}")
    return str(len(seen))

def P1177(text):
    n,*a = map(int,text.split())
    show(a, "读入原数组。先把每个元素看作一个长度为 1 的有序段。", action="init")
    width = 1
    while width < n:
        for start in range(0,n,2*width):
            mid, end = min(n,start+width),min(n,start+2*width)
            left,right = a[start:mid],a[mid:end]
            i=j=0
            out=[]
            while i<len(left) and j<len(right):
                if left[i]<=right[j]: out.append(left[i]);i+=1
                else: out.append(right[j]);j+=1
            a[start:end] = out+left[i:]+right[j:]
            show(a,f"合并区间 [{start}, {mid}) 与 [{mid}, {end})，相等时取左段")
        width *= 2
    return " ".join(map(str,a))

def P2249(text):
    n,m,*numbers = map(int,text.split())
    arr, queries = numbers[:n], numbers[n:]
    show(arr, f"读入有序表，本组查询依次为 {'、'.join(map(str, queries))}。", action="init")
    result=[]
    for x in queries:
        lo,hi=0,n
        while lo<hi:
            mid=(lo+hi)//2
            if arr[mid]<x: lo=mid+1
            else: hi=mid
            show(arr,f"找 {x}，检查下标 {mid} 的值 {arr[mid]}，剩余半开区间 [{lo},{hi})",focus=mid,action="search")
        result.append(lo+1 if lo<n and arr[lo]==x else -1)
        show(result,f"报告 {x} 的查询结果 {result[-1]}。位置从 1 起算，找不到时记为 −1。",action="report")
    return " ".join(map(str,result))

def P1305(text):
    data=text.split()
    children={row[0]:row[1:] for row in data[1:]}
    root=data[1][0]
    show_tree(children, None, f"已根据记录连接左右孩子，接下来从根 {root} 先序遍历。", action="init")
    order=[]
    def visit(v):
        if v=="*":return
        order.append(v)
        show_tree(children,v,"先访问根，当前输出 "+"".join(order))
        for child in children[v]:visit(child)
    visit(root)
    return "".join(order)

def P1030(text):
    inorder,post=text.split()
    result=[]
    children={}
    show([], f"中序为 {inorder}，后序为 {post}。还没有建树，先看后序末项。", action="init")
    def build(mid,end,parent=None):
        if not mid:return
        root=end[-1]
        split=mid.index(root)
        result.append(root)
        children[root]=[]
        if parent:children[parent].append(root)
        show_tree(children,root,f"后序 {end} 的末项是根 {root}；中序中左段为 {mid[:split] or '空'}，右段为 {mid[split+1:] or '空'}")
        build(mid[:split],end[:split],root)
        build(mid[split+1:],end[split:-1],root)
    build(inorder,post)
    return "".join(result)

def P3378(text):
    heap,answer=[],[]
    show(heap, "堆初始为空。读取或删除最小值时访问根节点。", action="init")
    for row in text.splitlines()[1:]:
        op,*values=map(int,row.split())
        if op==1:heappush(heap,values[0])
        elif op==2:answer.append(str(heap[0]))
        else:heappop(heap)
        show(heap,["","插入并上浮","读取最小值，输出 "+" ".join(answer),"移除根并恢复堆序"][op],heap_edges(heap))
    return "\n".join(answer)

def P1090(text):
    n,*heap=map(int,text.split())
    heapify(heap)
    show(heap,"按初始重量建立小根堆，根是当前最轻的一堆。",heap_edges(heap),action="init")
    cost=0
    while len(heap)>1:
        a,b=heappop(heap),heappop(heap)
        cost+=a+b
        heappush(heap,a+b)
        show(heap,f"合并 {a} 与 {b}，本次代价 {a+b}，累计 {cost}",heap_edges(heap))
    return str(cost)

def P3367(text):
    rows=text.splitlines()
    n,m=map(int,rows[0].split())
    parent=list(range(n+1))
    show(range(1,n+1), "每个编号起初都是自己的代表元。", action="init")
    ans=[]
    def find(x):
        while x!=parent[x]:
            parent[x]=parent[parent[x]]
            x=parent[x]
        return x
    for row in rows[1:]:
        op,a,b=map(int,row.split())
        x,y=find(a),find(b)
        if op==1:parent[x]=y
        else:ans.append("Y" if x==y else "N")
        show(range(1,n+1),f"{'合并' if op==1 else '查询'} {a} 和 {b}；当前输出 {' '.join(ans) or '空'}",[(i-1,parent[i]-1) for i in range(1,n+1) if parent[i]!=i])
    return "\n".join(ans)

def P3375(text):
    s,t=text.split()
    pi=[0]*len(t)
    show(pi, f"模式串为 {t}。前缀表初值为 0，从下标 1 开始计算。", action="init")
    for i in range(1,len(t)):
        j=pi[i-1]
        while j and t[i]!=t[j]:j=pi[j-1]
        if t[i]==t[j]:j+=1
        pi[i]=j
        show(pi,f"计算模式前缀 {t[:i+1]} 的最长相等真前后缀，长度为 {j}",focus=i,action="prefix")
    ans=[]
    j=0
    for i,ch in enumerate(s):
        while j and ch!=t[j]:j=pi[j-1]
        if ch==t[j]:j+=1
        if j==len(t):
            ans.append(str(i-j+2))
            j=pi[j-1]
        show(list(s),f"读到 {ch}，已发现一基起点 {'、'.join(ans) or '无'}；保留匹配长度 {j}",focus=i,action="scan")
    return "\n".join(ans+[" ".join(map(str,pi))])

def P1144(text):
    data=iter(map(int,text.split()))
    n,m=next(data),next(data)
    graph=[[] for _ in range(n)]
    for _ in range(m):
        a,b=next(data)-1,next(data)-1
        graph[a].append(b);graph[b].append(a)
    dist,count=[-1]*n,[0]*n
    dist[0],count[0]=0,1
    show(count, "顶点 1 到自己的最短路径有 1 条，其余顶点暂记 0 条。", focus=0, action="init")
    q=deque([0])
    while q:
        a=q.popleft()
        show(count,f"顶点 {a+1} 出队，检查它通往下一层的边。",focus=a)
        for b in graph[a]:
            if dist[b]==-1:dist[b]=dist[a]+1;q.append(b)
            if dist[b]==dist[a]+1:
                count[b]=(count[b]+count[a])%100003
                show(count,f"沿 {a+1} → {b+1} 贡献 {count[a]} 条最短路径，顶点 {b+1} 的计数更新为 {count[b]}。",focus=b)
    return "\n".join(map(str,count))

def P3371(text):
    data=iter(map(int,text.split()))
    n,m,source=next(data),next(data),next(data)-1
    graph=[[] for _ in range(n)]
    for _ in range(m):
        a,b,w=next(data)-1,next(data)-1,next(data)
        graph[a].append((b,w))
    d=[float("inf")]*n;d[source]=0
    show(d, f"源点 {source+1} 的暂定距离为 0，其余距离初始为无穷大。",focus=source,action="init")
    heap=[(0,source)]
    while heap:
        length,a=heappop(heap)
        if length!=d[a]:continue
        for b,w in graph[a]:
            if length+w<d[b]:
                d[b]=length+w
                show(d,f"沿 {a+1} → {b+1} 松弛，边权 {w}，新距离 {d[b]}",focus=b)
                heappush(heap,(d[b],b))
    return " ".join(str(x if x!=float("inf") else 2147483647) for x in d)

def P3366(text):
    rows=text.splitlines()
    n,m=map(int,rows[0].split())
    edges=sorted((w,a,b) for a,b,w in (map(int,r.split()) for r in rows[1:]))
    parent=list(range(n+1));chosen=[];cost=0
    show(range(1,n+1),"起初没有选边，按边权从小到大依次检查。",action="init")
    def find(x):
        while x!=parent[x]:x=parent[x]
        return x
    for w,a,b in edges:
        x,y=find(a),find(b)
        if x!=y:
            parent[x]=y;chosen.append((a-1,b-1));cost+=w
            show(range(1,n+1),f"选择 {a} — {b}，权值 {w}，总代价 {cost}",chosen)
        else:show(range(1,n+1),f"跳过 {a} — {b}，两端已经连通",chosen)
        if len(chosen)==n-1:break
    return str(cost) if len(chosen)==n-1 else "orz"


def heap_edges(heap):
    return [((i - 1) // 2, i) for i in range(1, len(heap))]


class ExampleProgram:
    """Maintain a line map from the instrumented solver to its runnable display code."""

    def __init__(self, solver):
        self.name = solver.__name__
        source = ast.unparse(ast.parse(inspect.getsource(solver)))
        lines = source.splitlines()
        markers = ("show(", "show_tree(", "show_list(", "emit(")
        imports = []
        for module, names in (("collections", ("Counter", "deque")),
                              ("heapq", ("heapify", "heappop", "heappush"))):
            used = [name for name in names if re.search(r"\b" + name + r"\b", source)]
            if used:
                imports.append(f"from {module} import {', '.join(used)}")

        self.lines = imports + ([""] if imports else [])
        self.line_map = {}
        for index, line in enumerate(lines):
            statement = line.lstrip()
            # An else suite containing only a trace call disappears from display code.
            if statement == "else:" and lines[index + 1].lstrip().startswith(markers):
                continue
            if statement.startswith(markers):
                continue
            self.line_map[index + 1] = len(self.lines)
            self.lines.append(line)
        self.source = "\n".join(self.lines)
        self.instrumented = compile(source, self.name, "exec")
        scope = {}
        exec(self.source, scope)
        self.displayed_solver = scope[self.name]

    def find_line(self, statement):
        matches = [i for i, line in enumerate(self.lines) if line.strip().startswith(statement)]
        if len(matches) != 1:
            raise ValueError(f"{self.name}: expected a single line for {statement!r}, found {matches}")
        return matches[0]


class SampleRecorder:
    def __init__(self, program, sample):
        self.program = program
        self.frames = []
        self.line = next(iter(program.line_map.values()))
        self.tokens = re.findall(r"\d+|[+\-*/@]", sample["Input"]) if program.name == "P1449" else []
        self.cursor = -1
        self.stack_keys = []
        self.left = self.right = self.result = ""
        self.left_key = self.right_key = None

    def trace(self, frame, event, arg):
        if frame.f_code.co_filename != self.program.name:
            return None
        if event == "line" and frame.f_lineno in self.program.line_map:
            self.line = self.program.line_map[frame.f_lineno]
        return self.trace

    def show(self, values, text, edges=(), focus=-1, action="step", line=None, **extra):
        self.frames.append(dict(
            Action=action,
            Values=["∞" if x == float("inf") else str(x) for x in values],
            Text=text,
            Edges=[list(pair) for pair in edges],
            Focus=focus,
            Line=self.line if line is None else self.program.find_line(line),
            **extra,
        ))

    def show_list(self, head, right, text, active=None, **options):
        order = []
        while head:
            order.append(head)
            head = right[head]
        edges = [(i, i + 1) for i in range(len(order) - 1)]
        self.show(order, text, edges, order.index(active) if active in order else -1, **options)

    def show_tree(self, children, active, text, **options):
        nodes = list(children)
        positions = {node: i for i, node in enumerate(nodes)}
        edges = [(positions[node], positions[child])
                 for node in nodes for child in children[node] if child in positions]
        self.show(nodes, text, edges, positions.get(active, -1), **options)

    def emit(self, action):
        """Keep each popped operand's identity so playback can move its chip to the correct slot."""
        state = sys._getframe(1).f_locals
        stack = state["stack"]
        if action in ("read", "popRight", "output"):
            self.cursor += 1
            self.left = self.right = self.result = ""
            self.left_key = self.right_key = None
        token = self.tokens[self.cursor] if self.cursor >= 0 else ""
        if action == "init":
            text = "从空栈开始。从左向右读，点号结束一个整数。"
        elif action == "read":
            text = f"读到完整的整数 {token}，下一步将它压入栈。"
        elif action == "push":
            self.stack_keys.append(str(self.cursor))
            text = f"把 {token} 压入栈顶。"
        elif action == "popRight":
            self.right_key = self.stack_keys.pop()
            self.right = str(state["right"])
            text = f"遇到 {token}，先弹出 {self.right}，它是右操作数。"
        elif action == "popLeft":
            self.left_key = self.stack_keys.pop()
            self.left = str(state["left"])
            text = f"再弹出 {self.left} 作为左操作数，计算顺序为 {self.left} {token} {self.right}。"
        elif action == "calculate":
            self.result = str(state["result"])
            text = f"{self.left} {token} {self.right} 得到 {self.result}，此时结果还在栈外。"
        elif action == "pushResult":
            self.stack_keys.append("r" + str(self.cursor))
            text = f"把运算结果 {self.result} 压回栈，继续读下一个符号。"
        elif action == "output":
            self.line = len(self.program.lines) - 1
            text = f"遇到 @，输出栈顶的 {stack[-1]}。"
        else:
            raise ValueError(action)
        self.show(stack, text, focus=len(stack) - 1, action=action, Tokens=self.tokens,
                  TokenIndex=self.cursor, Token=token, Left=self.left, Right=self.right,
                  Result=self.result, Keys=list(self.stack_keys), LeftKey=self.left_key, RightKey=self.right_key)

    def record(self, sample):
        scope = dict(deque=deque, Counter=Counter, heapify=heapify, heappop=heappop,
                     heappush=heappush, heap_edges=heap_edges, show=self.show, show_tree=self.show_tree,
                     show_list=self.show_list, emit=self.emit)
        exec(self.program.instrumented, scope)
        previous_trace = sys.gettrace()
        sys.settrace(self.trace)
        try:
            answer = scope[self.program.name](sample["Input"].strip())
        finally:
            sys.settrace(previous_trace)
        if self.frames[-1]["Action"] != "output":
            final = self.frames[-1].copy()
            final.update(Action="output", Line=len(self.program.lines) - 1, Focus=-1,
                         Text="执行结束，输出 " + " / ".join(answer.splitlines()) + "。")
            self.frames.append(final)
        return answer


def output_lines(value):
    return [line.split() for line in value.strip().splitlines()]


def regenerate(path):
    tasks = json.loads(path.read_text("utf-8-sig"))
    for task in tasks:
        program = ExampleProgram(globals()[task["Id"]])
        task["Code"] = program.source
        for sample in task["Cases"]:
            recorder = SampleRecorder(program, sample)
            actual = recorder.record(sample)
            displayed = program.displayed_solver(sample["Input"].strip())
            if not output_lines(actual) == output_lines(displayed) == output_lines(sample["Answer"]):
                raise ValueError(f"{program.name}: sample outputs disagree: {actual!r}, {displayed!r}, {sample['Answer']!r}")
            if recorder.frames[0]["Action"] != "init" or recorder.frames[-1]["Action"] != "output":
                raise ValueError(f"{program.name}: incomplete frame sequence")
            sample["Frames"] = recorder.frames
    encoded = json.dumps(tasks, ensure_ascii=False, indent=1).encode("utf8")
    if path.read_bytes() != encoded:
        temporary = path.with_suffix(".json.tmp")
        temporary.write_bytes(encoded)
        temporary.replace(path)
    print(f"{len(tasks)} problems, {sum(len(task['Cases']) for task in tasks)} official cases")


if __name__ == "__main__":
    regenerate(Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[1] / "exercises.json")

