# 结构手记

一个面向数据结构学习的 Windows 桌面程序。你可以在画布上创建节点、改变指针，再用自己搭出的结构运行算法。播放器逐步显示代码、当前访问的节点与中文解释，支持 C、C++、Java 和 Python。

> 下载即用：[GitHub Releases](https://github.com/Benswell/structure-notes/releases) ｜ 图文上手：[详细使用教程](docs/tutorial.md)

![结构手记交互画布与代码面板](docs/screenshots/lab-canvas.png)

## 开始使用

前往 [Releases](https://github.com/Benswell/structure-notes/releases) 下载 Windows 可执行文件（如 `structure-notes-1.5.exe`；从源码自行编译的产物为 `结构手记练习版.exe`），在安装了 .NET Framework 4.8 或更高版本的 Windows 10 1903+ / 11 上双击即可运行。课程讲义、实验代码和题目动画随程序一起分发，可以离线使用；视频和原题链接会在浏览器中打开。首次运行如出现 Windows SmartScreen「未知发布者」提示，点击 **更多信息 → 仍要运行** 即可。

第一次打开时会显示 **上手指南**，点击 **开始链表练习** 即可跟着画布完成连线、断开和重新连接。左侧的 **上手指南** 可以随时打开。更多界面操作与学习路线见 [使用教程](docs/tutorial.md)。

在 **代码可视化 → 课程实例库** 搜索「环入口」，用 **内置样例** 观察快慢指针如何相遇、如何找到入口。也可以在单向链表画布上把尾节点连回某个节点，再选 **我的画布** 重做这段推演。退出播放器后可继续编辑原画布。

| 入口 | 可以做什么 |
| --- | --- |
| 数据结构教程 | 浏览 104 节讲义，按章节学习或搜索关键词，跳转到相关的视频、实验和例题。 |
| 代码可视化 | 操作链表、顺序表、栈、队列、散列表、搜索树、堆、图、排序和查找实验，查看函数实现、调用记录和逐步展开。 |
| 课程实例库 | 32 个课程实例覆盖 10 类实验。可按结构、算法名称或分 P 编号筛选，再选择内置样例或自己的画布。 |
| 例题推演 | 选择洛谷原题及样例，查看输入输出、运行代码和算法状态。内置 19 道题、22 组样例。 |

| 操作 | 快捷方式 |
| --- | --- |
| 搜索讲义 | Ctrl + F |
| 平移画布 | 拖动空白处，或按住鼠标中键拖动 |
| 删除选中的节点或连线 | Backspace |
| 进入或退出全屏画布 | F11 |
| 播放、暂停、前进一步、后退一步 | 空格键、→、← |

播放器提供四档速度。用 0.6× 观察指针移动或递归区间收缩，用 1.6× 或 2.8× 回顾完整过程。切换到另一种语言会保留当前步骤。

## 课程实例

实例库按王道课程章节组织，既有基础操作，也有完整算法流程。例如，快慢指针在首次相遇后继续定位环入口，无权图广度优先搜索会逐点标出距离和前驱并还原最短路径，快速排序会递归划分子区间，重复值查找会分别定位左右边界。还有单调栈、约瑟夫报数、队列前缀逆置、非递归中序遍历、堆调整和自底向上归并排序。

选择「内置样例」可直接观看固定输入，选择「我的画布」可把当前实验内容交给相同的逐步算法。每一步都有中文解释、代码行高亮与画布动画，代码可切换为 C、C++、Java 或 Python，也可以查看或复制整段代码。

![课程示例播放器：快慢指针定位环入口](docs/screenshots/player-cycle.png)

## 从源码构建

### 使用 Visual Studio

在 Visual Studio 2022 安装器中选择 **.NET 桌面开发**，并安装 **.NET Framework 4.8 目标包**。打开 `StructureNotes.sln`，选择 **Release / Any CPU** 后生成解决方案，或按 F5 开始调试。

### 使用 PowerShell

已安装 .NET Framework 4.8 的 Windows 机器也可以直接使用随系统提供的 C# 编译器。在项目根目录打开 PowerShell，执行以下命令。

```powershell
.\build.ps1
& '.\artifacts\Release\结构手记练习版.exe'
```

三份 JSON 资源会嵌入可执行文件。Visual Studio 和脚本使用同一套资源名，Release 产物位于 `artifacts/Release/`。

## 运行测试

在已登录的 Windows 桌面中运行以下命令。界面测试会创建窗口、推进动画并比较渲染结果，测试用的设置文件与截图保存在 `artifacts/tests/`。

```powershell
.\build.ps1 -Test
```

GitHub Actions 会在 Windows 上构建解决方案并校验内嵌课程资源。如需获取最新提交的自动构建产物，可在登录 GitHub 后打开仓库 **Actions → Windows build** 中一次成功的运行，在 **Artifacts** 下载 `structure-notes-windows`（压缩包内为 `structure-notes.exe`）；日常使用建议直接从 [Releases](https://github.com/Benswell/structure-notes/releases) 下载。

## 源码导航

| 路径 | 内容 |
| --- | --- |
| `src/Studio.cs`、`src/ReaderUI.cs` | 桌面界面、讲义阅读和模式切换 |
| `src/Canvas*.cs`、`src/Model.cs`、`src/EditOperations.cs` | 画布、数据结构与编辑操作 |
| `src/ExampleLibrary.cs`、`src/CourseExamples*.cs`、`src/CoursePlayer.cs` | 实例检索、课程算法、逐行代码映射与示例播放器 |
| `src/catalog.json`、`src/lessons.json` | 分节讲义、实验初始状态与四语言函数 |
| `src/exercises.json`、`src/Player.cs` | 洛谷题目、样例步骤与例题播放器 |
| `src/qa/` | 交互回归测试、例题样例数据生成工具 |

## 课程与例题来源

课程目录和分 P 编号对应王道数据结构课程，画布例程根据对应知识点及本项目的数据结构改写。讲义中的视频链接可以跳转到对应分 P。[王道数据结构课程视频](https://www.bilibili.com/video/BV1b7411N798/)

例题使用洛谷题号标识，原题链接、样例输入输出与动画放在同一题目页。下面是其中三个例子。[P1160 队列安排](https://www.luogu.com.cn/problem/P1160) · [P1449 后缀表达式](https://www.luogu.com.cn/problem/P1449) · [P2249 查找](https://www.luogu.com.cn/problem/P2249)
