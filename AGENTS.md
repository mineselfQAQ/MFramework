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

## 测试与问题寻找证据

- 问题查找、复现和缺陷确认阶段的材料固定放在项目根目录 `Tests/Evidence/` 下，并按模块和子模块分组，例如 `Tests/Evidence/IOC/SL/MSLContainerDisposalOrderEvidence/`。
- 问题证据目录不属于 Unity Test Runner 的正式测试目录；其中的测试源代码是可复现快照，不要求由当前项目自动编译执行。
- 标准问题证据包包含四类文件：说明复现流程的 `README.md`、可复现测试源代码快照、测试框架自动生成的结果文件、测试运行日志。
- `README.md` 和测试源代码快照由检测过程编写。仓库保存测试框架自动生成的结果和运行日志的脱敏副本，保留测试名称、断言、异常、执行顺序和通过或失败状态。未经脱敏的原件仅保存在本机的仓库外目录。
- 暂存前检查证据包中的日志、XML 和 README 摘录。将机器名、账号、邮箱、IP、绝对路径、授权标识和凭据替换为可辨认的占位符，并在 README 中说明脱敏范围。提交前复核暂存内容，推送前逐个检查将上传的本地提交；发现未脱敏的证据时先清理相关本地提交，再复核待推送历史。
- 问题确认并修复后，在原 `README.md` 追加根因、解决方案和修复后验证结果；不得覆盖修复前的失败结果和日志，修复后结果应使用独立文件或 `BeforeFix` / `AfterFix` 分组保存。
- 成型模块的正式单元测试套件直接放在 `Assets/Tests/` 下，按模块组织并通过测试程序集和 `.asmdef` 接入 Unity Test Runner；正式测试应代表模块的完整单元测试集合，不是单个问题复现用例。
- 单个问题查找测试默认只保留在 `Tests/Evidence/`；不得因为问题已修复就自动复制到 `Assets/Tests/`。只有用户明确要求将其纳入完整模块测试套件时，才允许放入 `Assets/Tests/`。

## 变更授权门槛

- 用户的“考虑一下”“应该”“我需要……”等讨论、偏好或目标描述，不等于对文件系统、规则文件或版本库的执行授权。
- 助手在评论中提出的计划、承诺或“我会……”不等于用户确认；计划必须先停在待确认状态。
- 移动、创建、删除或持久化证据文件，修改 `AGENTS.md`，以及选择未明确的目标路径，都必须先向用户说明准确的目标、文件范围和影响，获得明确确认后才能执行。
- 新规则只能在用户明确要求“写入/固化/更新规则”时写入 `AGENTS.md`；不能因为一次讨论或一次检测自行推断并持久化。
- 任务明确要求提交或推送时，也只能暂存和提交已确认范围内的文件；发现无关修改或未确认的未跟踪文件时，必须先停下说明，不得顺手纳入提交。
- 需求、路径、保留方式或授权范围存在歧义时，优先提问，不得用助手自己的合理假设替代确认。

## 编码与读取

在 PowerShell 中读取父级 `../AGENTS.md`、本项目 `AGENTS.md`、README、Markdown 或 Skill 文件时，必须显式使用 UTF-8，例如：

`[IO.File]::ReadAllText($path, [Text.UTF8Encoding]::UTF8)`

若终端显示中文乱码，先用显式 UTF-8 重新读取确认，不要直接根据乱码内容判断规则、项目事实或用户意图。
