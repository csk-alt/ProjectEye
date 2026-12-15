# Project Eye

> **项目来源说明**  
> 本项目基于开源项目 [noberumotto/ProjectEye](https://github.com/noberumotto/ProjectEye)（原仓库，遵循 [MIT License](./LICENSE)）进行维护和二次开发。由于原仓库长期未更新，本分支在此基础上迁移至 `.NET Framework 4.8`，并修复了在现代 Windows（Win10 / Win11、高 DPI 缩放、多显示器）环境下的若干问题。

一个基于 `20-20-20` 规则的用眼休息提醒软件（Windows），帮助你保持健康的工作状态，追踪每天的用眼情况。

你可以设定好提醒间隔时间（默认 20 分钟）和休息时间（默认 20 秒），当程序启动后开始计时，每到达一次提醒间隔时间，就会弹出一个覆盖全屏幕的窗口提示该休息了。默认情况下你可以选择 `跳过` 或 `开始休息`，选择 `跳过` 窗口将关闭并重新开始计时，选择 `开始休息` 程序会从设定的休息时间（秒）开始倒计时，此时你应该将视线离开屏幕眺望远方至少 6 米远处放松双眼，当倒计时结束程序会播放提示音通知你。

<p align="center">
  <img alt="tipwindow" src="screenshot/tipwindow.jpg">
</p>

## 本分支主要改进与修复

- **框架升级与构建修复**：全解决方案（`ProjectEye`、`Project1.UI`、`ProjectEyeUp`、`ProjectEyeBug`）升级至 `.NET Framework 4.8`，统一改为 `PackageReference` 还原，兼容新版 Visual Studio / MSBuild。
- **重构全屏免打扰检测**：结合 Windows Shell `SHQueryUserNotificationState` 与同坐标系多显示器边界比对，修复高 DPI 缩放下浏览器/普通最大化窗口误判、点击桌面误判及副屏全屏漏判问题。
- **修复多显示器休息遮罩错位**：改用 Win32 `GetMonitorInfo` + `SetWindowPos` 精确定位各屏遮罩，解决混杂 DPI、左侧负坐标屏以及显示器热插拔/主屏切换后的遮罩偏移与溢出；为每块屏幕独立分配 `TipViewModel`，修复多屏重复触发倒计时/提示音的问题。
- **优化离开与锁屏检测**：改用 `GetLastInputInfo` 同时检测键盘与鼠标活动（避免纯打字时误判离开），拆分离开阈值（5 分钟）与轮询间隔（10 秒）消除采样盲区，并新增 Windows 锁屏/解锁（`SessionSwitch`）监听，锁屏自动暂停、解锁后从头计时。
- **优化设置页弹窗体验**：修复点击“应用”后「选项已更新」过渡遮罩点击无法立即跳过/偶发卡住的问题，点击窗口任意位置可立即关闭。
- **稳定性修复**：修复预提醒跳过状态残留到下一轮以及统计服务 `StatisticService.Add` 的空引用隐患。

## 什么是 20-20-20 规则

即每 **20** 分钟，将注意力集中在至少 **20** 英尺（**6** 米）远的地方 **20** 秒。遵循这个规则可以有效地缓解你的用眼疲劳，保护视力健康。

[参考资料：https://opto.ca/health-library/the-20-20-20-rule](https://opto.ca/health-library/the-20-20-20-rule)

## 亮点

- 全屏状态（全屏游戏、全屏看视频）免打扰功能；
- 进程跳过白名单设置功能，在运行白名单中的程序时不弹出提醒；
- 多个扩展显示器支持；
- 数据统计，用眼时长、休息时长、跳过次数；
- 离开与锁屏监听，当检测到用户离开电脑或锁屏时停止计时直到回来；
- 所见即所得地自定义（设计）全屏提示窗口；
- 番茄时钟功能；

*部分功能需要自行在选项中开启才生效。*

## 运行环境

- **OS**：Windows 10 / Windows 11（兼容 Windows 7 SP1+）
- **Runtime**：[.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48)（Windows 10 1903+ / Windows 11 系统默认自带）

## 本地编译

需要安装 Visual Studio 或 Visual Studio Build Tools（勾选 **`.NET 桌面生成工具`** 与 **`.NET Framework 4.8 开发工具`**）。

在 `src/Local/ProjectEye` 目录下执行：

```powershell
# 还原 NuGet 依赖
msbuild .\ProjectEye.Local.sln /t:Restore

# 编译 Release 版本（产物位于 src/Local/ProjectEye/bin/Release/ProjectEye.exe）
msbuild .\ProjectEye.Local.sln /t:Build /p:Configuration=Release /p:Platform="Any CPU"
```

成功启动后你将在右下角托盘看到 😎 图标，右键显示菜单，双击启动或关闭番茄时钟模式。

## 致谢与开源协议

- 原项目地址：[https://github.com/noberumotto/ProjectEye](https://github.com/noberumotto/ProjectEye)
- 原项目文档：[https://littlepanda.gitbook.io/project-eye/](https://littlepanda.gitbook.io/project-eye/)
- 本项目沿用原项目的 [MIT License](./LICENSE)，保留原作者版权声明。
