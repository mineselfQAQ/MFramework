# MFramework

MFramework 是面向 Unity URP 项目的模块化运行时框架，提供框架生命周期、模块与 IOC，以及 AB、HotUpdate、Coroutine、MText、Pool、Socket、Tween 和 UI 等功能模块。

> 本项目仍处于持续开发阶段，公共 API、模块职责和工程结构可能发生调整。版本节点以 [Git tags](https://github.com/mineselfQAQ/MFramework/tags) 为准。

## 环境

- Unity Editor 版本见 [`ProjectSettings/ProjectVersion.txt`](ProjectSettings/ProjectVersion.txt)。
- Unity Package 及版本见 [`Packages/manifest.json`](Packages/manifest.json) 和 [`Packages/packages-lock.json`](Packages/packages-lock.json)。
- 渲染管线使用 URP。

## 快速开始

1. 使用 `ProjectVersion.txt` 指定的 Unity Editor 打开项目。
2. 创建一个继承 `MEntryBase` 的项目入口，并将其挂载到场景中的 GameObject。
3. 在 `ConfigureModules()` 中声明项目需要的模块。
4. 通过 `Core.Container` 获取模块注册的运行时服务。

```csharp
using MFramework.Core;
using MFramework.Core.CoreEx;
using MFramework.Coroutines;

public sealed class GameEntry : MEntryBase
{
    protected override IModule[] ConfigureModules()
    {
        return new IModule[]
        {
            new CoroutineModule(),
        };
    }
}
```

一个项目只应保留一个 `MEntryBase` 实现。

## 项目导航

- [`Assets/MFramework/`](Assets/MFramework/)：框架源码。
- [`Assets/MFrameworkExamples/`](Assets/MFrameworkExamples/)：框架和模块接入示例。
- [`Assets/Tests/`](Assets/Tests/)：Unity EditMode 测试。
- [`CORE/`](CORE/)：AB 构建设置和本地化等源数据。

## 开发与验证

- 代码机械格式以 [`.editorconfig`](.editorconfig) 为准。
- Codex 项目入口和规则映射见 [`AGENTS.md`](AGENTS.md)。
- 测试通过 Unity Test Runner 的 EditMode 测试执行。
- 提交前根据改动范围完成 Unity 编译和相关测试验证。

## 版本

框架版本通过 Git annotated tags 管理，不在 README 中复制当前版本号。
