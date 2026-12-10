# 企鹅大师Classland超级插件

一款支持最新版本的下课倒计时插件，拥有自动关闭应用、自动熄屏的功能。这个息屏的功能不像其他插件把屏幕变黑一样，而是真正的让屏幕熄屏。

当前版本：**1.1.6**

## 功能

### 1. 下课倒计时组件

在主界面实时显示距离下课的时间。

**时间完全自动计算**：由 ClassIsland 当前课表读取当前时间段的起止时间——上课中显示「距离下课」（当前课程结束时间），课间显示「距离上课」（下一节课开始时间），跟随主计时器每秒刷新。**无需、也没有任何开始/结束时间的手动设置项。**

设置项仅调整**显示样式**（参照原版倒计时组件的视觉风格）：

- **显示内容**：进度环 / 进度条切换、倒计时连接词（如「还有」）、进度反向
- **强调色**：字体颜色、进度条使用强调色、连接词使用强调色
- **字体大小**：可调

### 2. 高级计时关闭应用（自动化行动）

启动后显示倒计时窗口，到点后关闭所有任务栏应用（**包括文件资源管理器**）。窗口提供：

- 左下角「已阅」（收起到悬浮窗，计划继续）
- 右上角「取消」按钮（白底黑字）
- 右下角「延迟1分钟」「延迟3分钟」按钮（蓝底白字）

倒计时时长可自由选择单位（秒 / 分钟 / 小时），因此可设置 10 秒等短倒计时。

### 3. 高级计时息屏（自动化行动）

交互与「高级计时关闭应用」一致，到点后让屏幕**真正熄屏**。

实现原理：临时把当前电源计划的「关闭显示器」超时改为 2 秒并立即应用，让显示器进入硬件级休眠（而非软件黑屏），数秒后自动恢复原设置。

### 4. 高级计时关闭应用并息屏（自动化行动）

到点后先关闭应用，5 秒后再熄屏。

### 5. 立即关闭应用 / 立即息屏（自动化行动）

无倒计时，触发后立即执行对应操作。

### 6. 高级提醒（自动化行动）

显示一条可高度自定义的提醒，可设置：提醒文本、显示时长（0.5~99 秒）、淡入淡出特效（渐显渐出 / 弹入弹出 / 滑入滑出 / 打字机）、背景颜色、文字颜色、字体大小、提醒位置（屏幕上方避开主界面 / 屏幕下方）。

> 关闭应用与熄屏均由插件内 `scripts/关闭.hta`、`scripts/息屏.hta` 无窗口脚本实现，打开即执行、不弹窗。

## 兼容性

- 适配 **ClassIsland 2.0 及以上所有版本**（2.0.x / 2.1.x 及更高）
- 插件 API 版本：2.0.0.0
- 目标框架：.NET 8 / Windows x64
- 使用最低 2.x SDK 编译，确保程序集向前兼容，避免 `ClassIsland.Core` 版本加载失败

## 安装

### 方式一：直接导入（推荐）

1. 从 [Releases](https://github.com/xiaomiaoyouxi/PenguinMasterPlugin/releases) 下载 `PenguinMaster.cipx`。
2. 在 ClassIsland 【应用设置】→【插件】点击右上角「···」→ 导入插件（或将 cipx 拖入窗口）安装。
3. 在组件中添加「下课倒计时」；在自动化中添加「高级计时关闭应用」或「高级计时息屏」。

### 方式二：通过自定义插件源（可在插件市场搜索到）

本插件已提供独立插件源，无需等待官方市场收录：

1. 在 ClassIsland 【应用设置】→【插件】→【管理插件源】→【自定义插件源】中新增一项。
2. 地址填写：

   ```
   https://github.com/xiaomiaoyouxi/PenguinMasterPlugin/releases/download/v1.0.0/penguin-index.zip
   ```

3. 刷新插件源后，即可在插件市场搜索到「企鹅大师」并直接安装。

## 从源码构建

```powershell
dotnet restore PenguinMaster/PenguinMaster.csproj
dotnet publish PenguinMaster/PenguinMaster.csproj -p:CreateCipx=true -c Release
```

构建产物位于 `PenguinMaster/cipx/`。推送到 `main` 分支时，GitHub Actions 也会自动构建并上传 CIPX 工件。

## 致谢与许可证

本插件由 WorkBuddy 辅助编写。倒计时对话框机制、独立进程计时、悬浮窗与电源管理逻辑**引用了 [SystemTools（ClassIsland 插件）](https://github.com/Programmer-MrWang/SystemTools) 的代码**，作者为 Programmer-MrWang。

由于 SystemTools 采用 GNU GPLv3 许可证，本项目同样以 **GNU GPLv3** 开源，完整许可证见 [LICENSE](LICENSE)。 Source code of SystemTools is Copyright (C) Programmer-MrWang and licensed under GPLv3.
