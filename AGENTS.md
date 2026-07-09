# 仓库规则

本仓库作为 MCodexCore 的嵌套项目管理。

修改本仓库前，先读取父级 MCodexCore 规则：

- `../AGENTS.md`
- `../.codex/skills/`

如果无法找到父级 MCodexCore 规则，停止操作，并请用户将本仓库按 MCodexCore 嵌套形式放置，或确认正确的父级路径。

## 编码与读取

在 PowerShell 中读取父级 `../AGENTS.md`、本项目 `AGENTS.md`、README、Markdown 或 Skill 文件时，必须显式使用 UTF-8，例如：

`[IO.File]::ReadAllText($path, [Text.UTF8Encoding]::UTF8)`

若终端显示中文乱码，先用显式 UTF-8 重新读取确认，不要直接根据乱码内容判断规则、项目事实或用户意图。
