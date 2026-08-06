# MFramework 项目规则

本仓库是 MCodexCore 管理的 MFramework Unity 嵌套项目。

处理本项目任务前，必须依次读取：

- 父级规则：`../AGENTS.md`
- 项目默认 Skill：`../.codex/skills/projects/mframework/mp-mframework-default/SKILL.md`

如果无法找到上述父级规则或项目 Skill，停止操作，并请用户确认本项目是否按 MCodexCore 嵌套结构放置，或确认正确的父级路径。

## 项目身份

通过以下项目特征共同确认当前目标是 MFramework，不得只凭目录名称判断：

- `Assets/MFramework/`
- `Packages/manifest.json`
- `ProjectSettings/ProjectVersion.txt`

这是使用 URP 的 Unity 项目。Unity 版本以 `ProjectSettings/ProjectVersion.txt` 为准，框架源码主要位于 `Assets/MFramework/`。

## Skill 映射

涉及 Unity、C#、asmdef、`.meta`、`Assets/MFramework/`、`Packages/`、`ProjectSettings/`、模块、示例或测试的任务，使用：

`../.codex/skills/projects/mframework/mp-mframework-default/SKILL.md`

具体目录规则、代码风格、禁止行为和验证要求以该 Skill 为准。

## 关键边界

- 不删除或重新生成已有 `.meta` 文件。
- 不随意新增 `.asmdef`。
- 未经任务明确要求，不修改 `ProjectSettings/` 或 `Packages/manifest.json`。
- 不移动 `Assets/MFramework/` 下的既有模块结构，除非任务明确要求。
- 使用 Unity MCP 或 Editor 自动化前，必须只读确认连接实例对应当前 MFramework 项目。

## 编码与读取

在 PowerShell 中读取父级 `../AGENTS.md`、本项目 `AGENTS.md`、README、Markdown 或 Skill 文件时，必须显式使用 UTF-8，例如：

`[IO.File]::ReadAllText($path, [Text.UTF8Encoding]::UTF8)`

若终端显示中文乱码，先用显式 UTF-8 重新读取确认，不要直接根据乱码内容判断规则、项目事实或用户意图。
