# HWWCIP · 桓月考试助手联动

ClassIsland 侧的联动插件，将 ClassIsland 当前日程提供给「桓月的考试助手」，并把考试助手的考程状态带回 ClassIsland。

主程序仓库：[Huan-Yue-s-Exam-Helper](https://github.com/79stardown/Huan-Yue-s-Exam-Helper)

## 功能

- 通过本机回环接口提供 ClassIsland 当前日程、状态和下一节课；
- 自动化行动「启动考试助手全屏」；
- 主界面组件「考试日程」；
- 规则「考试事态变化」，支持“开考 / 收卷”；
- 考试模式：从当天第一场考试开始到最后一堂考试结束，临时关闭 ClassIsland 的全部提醒，两场考试之间也保持关闭。

插件不修改 ClassIsland 的课表，只读取当前时间点、当前班级课表和科目信息。

## 接口

监听 `http://127.0.0.1:32188/`，仅绑定本机回环地址：

- `GET /v1/schedule`
- `GET /v1/status`
- `GET /v1/ping`

返回 JSON。`plugin` 字段固定为 `HWWCIP`，供考试助手确认插件身份。

## 安装

将构建生成的 `HWWCIP.cipx` 安装到 ClassIsland 插件中，重启 ClassIsland。

安装后可在 HWWCIP 设置中：

- 选择考试助手路径；
- 开启或关闭考试模式。

考试助手运行时会将考程状态写入：

```text
%LOCALAPPDATA%\HuanYueExamHelper\classisland-exam-state.json
```

## 构建

需要 .NET 8 SDK 和 PowerShell：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

插件包输出到 `cipx/HWWCIP.cipx`。`bin/`、`obj/`、`cipx/` 不纳入源码仓库。

## 许可

MIT License，见 [LICENSE](LICENSE)。
