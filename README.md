# 结构手记 · 互动学习版 Plus（基于 1.6）

在 Windows 画布上改一条指针，观察从表头还能走到哪些节点。你也可以用自己搭的结构运行算法，逐步对照画面、中文说明和 C、C++、Java 或 Python 代码。

当前分支包含新版菜单、课程搜索和复习计划。请按[从源码构建](#从源码构建)生成本版程序。另可下载 [v1.6.0 旧版](https://github.com/Benswell/structure-notes/releases/tag/v1.6.0)。

## 第一次使用

在装有 .NET Framework 4.8 或更高版本的 Windows 上运行 `artifacts/Release/结构手记练习版.exe`。讲义、实验、示例代码和题目动画都可离线使用。课程视频和洛谷原题通过浏览器联网打开。

1. 在顶部选择 **上手指南**，从 A 右侧的圆点拖到 C，或切换 **改线前** 和 **改线后**。点 **演示路径**，观察可达节点数和访问顺序。
2. 点 **开始链表练习**，在实验画布上完成改线、断开和接回。观察 B 仍在画布上时，为什么从 A 可能走不到它。
3. 打开 **实例库**，搜索「环入口」。先播放 **内置样例**，再用 **我的画布** 验证自己的连线。

![上手指南中的链表预览](docs/screenshots/guide.png)

主窗口左侧显示当前页面的推荐讲义或目录。点顶部搜索框或按 **Ctrl + F** 可查编号、标题、正文和算法名。试试输入 `Ｐ７４` 或「折半」，用方向键选择后按回车。按 **F1** 查看其他快捷键。

![搜索课程中的折半查找结果](docs/screenshots/lookup.png)

[打开图文使用手册](docs/tutorial.md) · [查看源码许可](LICENSE)

## 章节与操作菜单

在「课程讲义」里点击左侧章节，或在选框获得焦点时按 **F4** 展开菜单。章节旁会显示页码范围。绿色勾选标明当前章节，灰色高亮表示正在浏览的候选项。用方向键或滚轮浏览，按 **Enter** 确认。按 **Esc** 或点击菜单外部，会保留原选择。

![章节菜单中已选中第七章，方向键移到了第六章](docs/screenshots/chapter-menu.png)

例题、样例、实验筛选、算法和代码语言也使用这套菜单。下方空间不足时菜单会向上展开。较长列表中可用 **Home**、**End**、**Page Up** 和 **Page Down** 快速定位。

![单向链表实验中向上展开的考研算法菜单](docs/screenshots/operation-menu.png)

## 复习计划

课程搜索和复习计划共用相同的检索规则。可输入半角或全角页码，精确标题会优先于正文命中。未匹配时可从搜索框下的建议词重新检索。

![复习计划中搜索链表](docs/screenshots/review-search.png)

请保留程序旁的两个 WebView2 DLL 和 `runtimes` 文件夹。新版交互图、全库搜索和复习面板使用 Microsoft Edge WebView2 运行时。若运行时不可用，上手页和搜索会回退到原生控件，讲义与实验仍可使用。

1. 在上手页点「复习这节讲义」可打开单链表讲义 P12 的计划入口。在主窗口按 **Ctrl + K** 打开「复习计划」。点日历上的日期，选择「加入当日」安排当前讲义，或再按 **Ctrl + K** 搜索编号或标题。用方向键选中，回车加入当天。
2. 拖动清单左侧手柄可排序。也可聚焦手柄，按空格开始，用方向键移动，再按空格完成。点击讲义标题可回到原文，勾选表示完成。计划内 **Ctrl + Z** 可撤销上一步。
3. 计划保存在本机。点「导出」保存 JSON 备份，拖入备份并确认即可合并。同一天的重复讲义保留本机进度和顺序。清空所有日期前，需要输入界面显示的四位数字，防止误触。

![复习日历与讲义清单](docs/screenshots/plan.png)

## 从哪里开始

| 想做什么 | 操作 |
| --- | --- |
| 查一个知识点 | 打开 **课程讲义**，按 `Ctrl + F` 搜索「折半查找」或 `P74`。全书共 104 节，含上手指南。 |
| 自己搭结构 | 打开 **交互实验**，从 10 类画布中选择一类。默认显示 **考研写法**。切换到具体语言可看 **本步展开** 和 **调用记录**。 |
| 看算法如何运行 | 打开 **实例库**，按实验类别、算法名或分 P 编号查找 32 个实例。按空格暂停，用左右方向键逐步查看。 |
| 做一道题 | 在讲义中选 **例题练习**，先算样例，再按需看提示、播放推演或核对答案。内置 19 道洛谷题、22 组样例。 |

## 把画布和考研代码对起来

打开 **交互实验 → 顺序表（数组）**，选中 27，输入 20。右侧会预览 `ListInsert(L, 2, 20);`。点 **在此插入** 后，再点 **分步回看**，观察 48、34、27 依次右移。可用方向键逐步查看每次赋值。

![顺序表插入及考研写法](docs/screenshots/array.png)

10 类实验的 49 个操作都可查看 **考研写法**。参考代码按 408 常用 C++ 约定独立编写，方便对照王道课程复习。画布中的自由改线、移除树节点等扩展操作另有说明。**复制参考代码** 包含类型和函数。需要包含入口的完整实验程序时，选择 C、C++、Java 或 Python，再点 **导出源码**。

## 从源码构建

使用 Visual Studio 2022 时，安装 **.NET 桌面开发** 工作负载和 **.NET Framework 4.8 目标包**。打开 `StructureNotes.sln`，选择 `Release / Any CPU`，生成解决方案。

也可以在项目根目录打开 PowerShell，使用随 .NET Framework 提供的 C# 编译器。

```powershell
.\build.ps1
& '.\artifacts\Release\结构手记练习版.exe'
```

构建产物沿用项目原文件名 `结构手记练习版.exe`。构建时会将三份 JSON 资源和 `ui/panel.html` 嵌入程序，修改资源后需要重新构建。

已附带生成后的面板。若修改前端，在 `ui` 目录依次运行 `npm ci --ignore-scripts`、`npm run build`，再重新构建桌面程序。第三方组件许可见 [ui/THIRD-PARTY.txt](ui/THIRD-PARTY.txt)。

在已登录的 Windows 桌面中，可执行以下命令运行界面和播放测试。测试用的设置与截图写入 `artifacts/tests/`。

```powershell
.\build.ps1 -Test
```

在仓库根目录执行 `node ui/plan.test.mjs` 可单独检查搜索优先级、按日索引、手动排序和计划合并。

## 源码导航

| 位置 | 内容 |
| --- | --- |
| `src/DeskWindow.cs`、`src/Controls.cs`、`src/Guide.cs` | 窗口边框、图标与上手练习 |
| `src/Studio.cs`、`src/ReaderUI.cs`、`src/Search.cs` | 主窗口、讲义、例题和搜索 |
| `src/ExamCode.cs`、`src/ExamView.cs`、`src/ShiftReview.cs` | 考研参考代码、操作预览和顺序表回看 |
| `src/Canvas*.cs`、`src/Model.cs`、`src/EditOperations.cs` | 画布、数据结构和编辑操作 |
| `src/ExampleCatalog.cs`、`src/ExampleLibrary.cs`、`src/CourseExamples*.cs`、`src/CoursePlayer.cs` | 实例目录、演示数据和算法推演 |
| `src/catalog.json`、`src/lessons.json` | 分节讲义、实验初始状态和四种语言的函数 |
| `src/exercises.json`、`src/Player.cs` | 例题、样例步骤、行号映射和例题播放器 |
| `src/GuideMap.cs`、`src/Planner.cs`、`src/PlannerStore.cs` | 本地 WebView2 界面、窗口通信与计划存储 |
| `ui/search.jsx`、`ui/plan.mjs` | 课程检索、日期索引和备份合并 |
| `ui/explore.jsx`、`ui/main.jsx`、`ui/common.jsx` | 交互链表、cmdk 检索、复习日历、NumberFlow 计数、Floating UI 提示与 Sonner 消息 |
| `src/qa/` | 回归测试和样例生成工具 |

## 课程与例题来源

讲义目录与分 P 编号参照[王道数据结构课程](https://www.bilibili.com/video/BV1b7411N798/)。讲义和画布示例按相应知识点整理，标题右侧的 **本节视频** 可打开对应分 P。

题目用洛谷题号标识，原题可从练习页打开，例如 [P1160 队列安排](https://www.luogu.com.cn/problem/P1160)、[P1449 后缀表达式](https://www.luogu.com.cn/problem/P1449) 和 [P2249 查找](https://www.luogu.com.cn/problem/P2249)。
