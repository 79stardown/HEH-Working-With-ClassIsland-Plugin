# HWWCIP · 桓月考试助手联动

版本：**0.0.1.0** · 代号 **Aha（阿哈）**

独立仓库：<https://github.com/79stardown/HEH-Working-With-ClassIsland-Plugin>

ClassIsland 侧插件，将当前日程通过本机回环接口提供给「桓月的考试助手」。

## 接口

监听 `http://127.0.0.1:32188/`，仅绑定本机回环地址：

- `GET /v1/schedule`
- `GET /v1/status`
- `GET /v1/ping`

返回 JSON。`plugin` 字段固定为 `HWWCIP`，供考试助手确认插件身份。

## 安装

将构建生成的 `HWWCIP.cipx` 安装到 ClassIsland 插件中，重启 ClassIsland。

插件不修改 ClassIsland 的课表，只读取当前时间点、当前班级课表和科目信息。

## 联动扩展

- **自动化行动**：`启动考试助手全屏`。考试助手已运行时直接唤醒现有实例；仅在从关闭状态启动时需要填写 `ExamHelper.exe` 路径。
- **主界面组件**：`考试日程`，读取考试助手写入的考程状态。
- **规则**：`考试事态变化`，可选“开考 / 收卷”。

考试助手运行时会将考程状态写入：

```
%LOCALAPPDATA%\HuanYueExamHelper\classisland-exam-state.json
```

HWWCIP 设置中的「考试模式」开启后，从第一场考试开始到当天最后一场考试结束，插件会临时关闭 ClassIsland 的全部提醒；两场考试之间也保持关闭，开考前和最后一场结束后恢复，不修改提醒内容。

## 构建

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

插件包输出到 `cipx/HWWCIP.cipx`。
