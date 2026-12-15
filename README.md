# 结构手记 v1.6.0

在 Windows 画布上改一条指针，观察从表头还能走到哪些节点。你也可以用自己搭的结构运行算法，逐步对照画面、中文说明和 C、C++、Java 或 Python 代码。

**[下载 Windows 版](https://github.com/Benswell/structure-notes/releases/download/v1.6.0/structure-notes-1.6.exe)** · [版本说明](https://github.com/Benswell/structure-notes/releases/tag/v1.6.0) · [图文教程](docs/tutorial.md)

![在画布上让 A 指向 C，右侧显示链表的可达路径](docs/screenshots/lab-canvas.png)

## 第一次使用

在装有 .NET Framework 4.8 或更高版本的 Windows 10 或 11 上，下载并双击 `structure-notes-1.6.exe`，无需安装。讲义、实验、示例代码和题目动画都可离线使用。课程视频和洛谷原题通过浏览器联网打开。

1. 在 **上手指南** 里，从 A 右侧的 `next` 圆点拖到 C，或切换 **改线前** 和 **改线后**。
2. 点 **开始链表练习**，在实验画布上完成改线、断开和接回。观察 B 仍在画布上时，为什么从 A 可能走不到它。
3. 打开 **实例库**，搜索「环入口」。先播放 **内置样例**，再用 **我的画布** 验证自己的连线。

![上手指南中的链表预览](docs/screenshots/guide.png)

[打开图文使用手册](docs/tutorial.md) · [查看源码许可](LICENSE)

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

![顺序表分步回看时高亮每次复制的源位置、目标位置和代码行](docs/screenshots/array-review.png)

## 播放课程实例

从 **实例库** 选择内置样例，或用 **我的画布** 运行同一算法。按空格暂停，用左右方向键逐步查看。切换 C、C++、Java 或 Python 时会保留当前步骤。

![快慢指针定位环入口](docs/screenshots/player-cycle.png)

## 从源码构建

使用 Visual Studio 2022 时，安装 **.NET 桌面开发** 工作负载和 **.NET Framework 4.8 目标包**。打开 `StructureNotes.sln`，选择 `Release / Any CPU`，生成解决方案。

也可以在项目根目录打开 PowerShell，使用随 .NET Framework 提供的 C# 编译器。

```powershell
.\build.ps1
& '.\artifacts\Release\结构手记练习版.exe'
```

构建产物沿用项目原文件名 `结构手记练习版.exe`。GitHub Actions 构建的文件名为 `structure-notes.exe`，发布时命名为 `structure-notes-1.6.exe`。构建时会将三份 JSON 资源嵌入程序，修改资源后需要重新构建。

在已登录的 Windows 桌面中，可执行以下命令运行界面和播放测试。测试用的设置与截图写入 `artifacts/tests/`。

```powershell
.\build.ps1 -Test
```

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
| `src/qa/` | 回归测试和样例生成工具 |

## 课程与例题来源

讲义目录与分 P 编号参照[王道数据结构课程](https://www.bilibili.com/video/BV1b7411N798/)。讲义和画布示例按相应知识点整理，标题右侧的 **本节视频** 可打开对应分 P。

题目用洛谷题号标识，原题可从练习页打开，例如 [P1160 队列安排](https://www.luogu.com.cn/problem/P1160)、[P1449 后缀表达式](https://www.luogu.com.cn/problem/P1449) 和 [P2249 查找](https://www.luogu.com.cn/problem/P2249)。
