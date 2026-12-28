## 银铃 2.0.1

Windows 和 Apple Silicon Mac 现在使用同一套 23 个完整帧动作。待机、思考、敲键盘、挥手、点脸、拖动和睡眠都包含在下载包里。

| 平台 | 下载 | 安装 |
| --- | --- | --- |
| Windows 10 / 11 x64 | [SilverBell-2.0.1-windows-x64.exe](https://github.com/JJDBT/SilverBell/releases/download/v2.0.1/SilverBell-2.0.1-windows-x64.exe) | 打开 Codex 后运行向导。[更新与卸载](https://github.com/JJDBT/SilverBell/blob/v2.0.1/INSTALL.md) |
| Apple Silicon · macOS 13+ | [SilverBell-2.0.1-macOS-universal.zip](https://github.com/JJDBT/SilverBell/releases/download/v2.0.1/SilverBell-2.0.1-macOS-universal.zip) | 解压后从 plugins/silverbell-mac 取出 SilverBell.app，复制到「应用程序」，手动启动。[Mac 指南](https://github.com/JJDBT/SilverBell/blob/v2.0.1/macOS/README.md) |

[下载 SHA-256 校验清单](https://github.com/JJDBT/SilverBell/releases/download/v2.0.1/SHA256SUMS.txt)。Windows 安装器未签名，Mac 使用临时签名，未经 Apple 公证。若系统阻止启动，请保留系统防护。源码压缩包供开发者使用。

### 这次改了什么

- 两端按本地会话识别任务。无法确认唯一窗口或对话时显示未知，减少串话。修复切换会话、重复完成、并行工具和中断后的状态残留。
- Windows 改善跨屏停靠、触摸反馈、收起后缓存释放和升级处理。保留原有手账、偏好和外置动画，旧的自定义动画包仍优先。
- Mac 新增连续动画、打字与多种触摸反馈，挥手后保留完成提示。保留轻量手账和手动启动。完整好感度来信、模型定制与登录监听器仍只在 Windows 提供。

### 验证范围

Windows 已做回归和完整包检查。Mac 通用包同时包含 arm64 和 x86_64。相同 Swift 源码在 Apple Silicon 通过合成动画、会话和 AppKit 测试，完整 23 动作及通用包解压启动在 macOS 15 x86_64 验证。未在个人 Mac 上联动 Codex，真实用户登录重启、不同显示器组合、macOS 13 实机仍需要更多反馈。欢迎参考 [Mac 测试清单](https://github.com/JJDBT/SilverBell/blob/v2.0.1/macOS/TESTING.md)。

原画来自 B 站作者 [「-洛洛i-」的《gpt娘》图集](https://www.bilibili.com/opus/1267049901094600705)，角色图和衍生动作限本项目非商业分发。感谢 [@18103735510](https://github.com/18103735510) 贡献 macOS 移植。[许可和署名](https://github.com/JJDBT/SilverBell/blob/v2.0.1/NOTICE.md)。
