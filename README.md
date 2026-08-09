# MFramework

MFramework 是面向 Unity URP 项目的模块化运行时框架基础。目前保留纯 C# 协议层、Unity 核心层、模块生命周期与 IOC；具体功能模块、示例和测试将在后续架构调整中重新建设。

> 本项目仍处于持续开发阶段，公共 API、模块职责和工程结构可能发生调整。版本节点以 [Git tags](https://github.com/mineselfQAQ/MFramework/tags) 为准。

## 环境

- Unity Editor 版本见 [`ProjectSettings/ProjectVersion.txt`](ProjectSettings/ProjectVersion.txt)。
- Unity Package 及版本见 [`Packages/manifest.json`](Packages/manifest.json) 和 [`Packages/packages-lock.json`](Packages/packages-lock.json)。
- 渲染管线使用 URP。

## 当前结构

- [`Assets/MFramework/CoreEx/`](Assets/MFramework/CoreEx/)：不依赖 UnityEngine 的纯 C# 协议、生命周期与核心能力。
- [`Assets/MFramework/Core/`](Assets/MFramework/Core/)：框架入口、`ModuleHost`、IOC、日志、公共 `MPath` 及 Unity 桥接。
- [`Assets/MFramework/Module/`](Assets/MFramework/Module/)：保留运行时模块程序集边界，具体模块待重建。
- [`Assets/MFramework/Editor/`](Assets/MFramework/Editor/)：Editor-only 工具程序集，目前保留工作区打开菜单。

依赖方向保持为 `CoreEx <- Core <- Module`。

## 最小入口

使用 `ProjectVersion.txt` 指定的 Unity Editor 打开项目，创建一个继承 `MEntryBase` 的入口并挂载到场景中的 GameObject：

```csharp
using MFramework.Core;

public sealed class GameEntry : MEntryBase
{
}
```

一个项目只应保留一个 `MEntryBase` 实现。后续模块通过 `ConfigureModules()` 接入；需要扩展框架级启动与关闭时，通过 `ConfigureLifecycles()` 返回成对实现 `Bootstrap` 与 `Shutdown` 的 `IFrameworkLifecycle`。

## 开发与验证

- 代码机械格式以 [`.editorconfig`](.editorconfig) 为准。
- Codex 项目入口和规则映射见 [`AGENTS.md`](AGENTS.md)。
- 当前没有项目测试程序集；重建功能模块时应同步补充对应测试或验证资产。
- 提交前根据改动范围完成 Unity 编译和相关验证。

## 版本

框架版本通过 Git annotated tags 管理，不在 README 中复制当前版本号。
