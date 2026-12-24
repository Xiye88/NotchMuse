<h1 align="center"><img src="docs/assets/readme/notchmuse-wordmark.svg" alt="NotchMuse" width="560"></h1>

<p align="center"><strong>原生 · 轻量 · 免费开源</strong></p>

<p align="center">适用于 macOS 14+（Apple 芯片）和 Windows 11/10（安装版 .exe / 便携版 .zip）的同步桌面歌词。<br>兼容 39+ 款音乐播放器，从 Spotify、Apple Music 到网易云音乐和 QQ 音乐。</p>

<p align="center">
  <a href="https://github.com/Xiye88/NotchMuse/stargazers"><img alt="Stars" src="https://img.shields.io/github/stars/Xiye88/NotchMuse?label=Stars&amp;color=E86C36&amp;style=flat-square&amp;labelColor=303030"></a>
  <a href="https://github.com/Xiye88/NotchMuse/releases"><img alt="Latest release" src="https://img.shields.io/github/v/release/Xiye88/NotchMuse?label=Release&amp;color=707078&amp;style=flat-square&amp;labelColor=303030"></a>
  <a href="#quick-start"><img alt="Desktop: macOS 14+ | Windows 10/11" src="https://img.shields.io/badge/Desktop-macOS%2014%2B%20%7C%20Windows%2010%2F11-707078?style=flat-square&amp;labelColor=303030"></a>
  <a href="#39-supported-players"><img alt="39+ players" src="https://img.shields.io/badge/Players-39%2B-707078?style=flat-square&amp;labelColor=303030"></a>
  <a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/License-MIT-707078?style=flat-square&amp;labelColor=303030"></a>
</p>

<p align="center">
  <a href="https://notchmuse.com/zh/"><img src="docs/assets/readme/button-website.svg" alt="访问官网" width="175" height="42"></a>
  <a href="https://github.com/Xiye88/NotchMuse/releases"><img src="docs/assets/readme/button-download.svg" alt="下载 v0.9" width="175" height="42"></a>
  <a href="#community--support"><img src="docs/assets/readme/button-community.svg" alt="QQ 用户群 1137981671" width="185" height="42"></a>
  <a href="mailto:support@notchmuse.com"><img src="docs/assets/readme/button-contact.svg" alt="反馈与合作" width="180" height="42"></a>
</p>

<p align="center"><a href="README.md">English</a> · <a href="#whats-new-v094">版本亮点</a> · <a href="#macos-showcase">macOS 演示</a> · <a href="#windows-showcase">Windows 演示</a> · <a href="#39-supported-players">39+ 款播放器</a> · <a href="#quick-start">快速上手</a> · <a href="#community--support">社区与支持</a> · <a href="#contact">联系方式</a></p>

<a name="whats-new-v094"></a>

## v0.9.4 版本亮点

- **Windows 网易云 3.x 匹配率大幅突破与网络抗超时升级。** 通过只读解析本地缓存与 `webdb.dat` 还原真实曲目 ID 与时长，搭配直连/代理自动回退网络层与异步封面加载，显著提升歌词命中率与跟拍体验，并为网易云只读进度条补充可关闭清晰提示。
- **双端新增「问题反馈」入口与 Windows 免梯子自动更新。** macOS 与 Windows 左侧栏版本条正上方均新增中英双语一键反馈窗；Windows 自动更新升级为优先走 `notchmuse.com` 检测与 `dl.notchmuse.com` 高速直链下载，国内无梯子也能顺畅升级。

### v0.9.3 更新回顾

- **Studio 沉浸双栏升级与 60 FPS 逐字扫词（macOS + Windows 双端）。** 左侧专辑封面居中呈现，切歌封面切换更稳；修复超长音卡顿，逐字推进更贴合真实人声节奏。
- **手动匹配歌词、汽水官方逐字秒出与 AMLL 词库。** 支持多源搜索实时预览、单曲偏移微调（`±0.1s` / `±0.5s`）与本地 `.lrc` 导入；双端接入汽水音乐官方逐字歌词并优化至秒级出词（Windows 支持进度条直接单击跳转），同步接入 CC0 开源 AMLL 逐字词库与 Windows 空闲性能优化。

### v0.9.2 更新回顾

- **+391 首歌词召回提升与伴奏守卫扩展（macOS + Windows 双端同步）。** 合入 Batch 3 艺人尾缀清洗优化，在 Batch 1/2 零回退前提下新增 **391 组**人声命中，并补齐显式 `Minus One` 曲名/专辑拦截及多源时轴回退。
- **Windows 端歌词精准度与国产播放器体验重构。** 与 macOS 对齐 9 项核心选词/解析/清洗规则，修复多行歌词扫词同步错乱、支持无时长受控匹配与零时长进度条防假跳保护，新增网易云多端点搜索回退与「开启 SMTC」醒目引导、汽水音乐纯文本与任务栏实时歌词兜底，以及内置 30 秒诊断录制。

### v0.9.1 更新回顾

- **4,000 首极端曲库守卫零误配（Batch 1+2 合计 `0/2,549`）。** 双端同步拦截含和声伴奏版（`Instrumental with Background Vocals`），修复 CV/客演检索署名与倒退时轴源，Batch 1 保持 **90.72% (`15,423/17,000`)** 零回退。
- **Windows 安装包瘦身 + 双形态分发。** 移除 WinForms 依赖改用原生 Win32 调用，体积缩小约 11 MB，现同步提供标准安装版 `NotchMuse-Windows-Setup.exe` 与免安装 `NotchMuse-Windows-win-x64-portable.zip`。
- **全球下载加速与零 SDK 崩溃收集。** 上线 `dl.notchmuse.com` 边缘缓存镜像，并为双端补齐自动脱敏崩溃上报与 Windows 匿名统计总开关（可在「设置 → 通用」随时一键关闭）。

### v0.9.0 核心特性回顾

- **Mac 与 Windows 双端发布。** 两端共用自由悬浮歌词、黑胶工作室与歌词匹配引擎，同时保留各自的桌面歌词布局。
- **黑胶工作室。** Hi-Fi 播放界面用旋转黑胶展示专辑封面。点击带时间戳的歌词即可跳转进度，也能生成歌词分享卡。
- **歌词匹配更准确。** 覆盖 7 个平台 × 800 首歌曲的测评中，**280 首纯音乐没有一首误配歌词**。
- **双端合计兼容 39+ 款播放器。** Windows 支持左下角任务栏歌词、顶部浮岛和带自动翻转工具条的自由悬浮歌词。

<a name="macos-showcase"></a>

## macOS 实机演示

| 菜单栏歌词 | 刘海模式 |
| --- | --- |
| ![菜单栏歌词](docs/assets/demos/github/status-bar-demo.gif) | ![刘海模式](docs/assets/demos/github/notch-demo.gif) |

| 自由悬浮歌词与六键工具条 | 黑胶工作室沉浸歌词与单点跳转 |
| --- | --- |
| ![自由悬浮歌词与六键工具条](docs/assets/demos/github/floating-demo.gif) | ![黑胶工作室沉浸歌词与单点跳转](docs/assets/demos/github/v09-immersive-demo.gif) |

<a name="windows-showcase"></a>

## Windows 11/10 实机演示

| Win11 左下角任务栏歌词 | 自由悬浮歌词与自动翻转六键工具条 |
| --- | --- |
| ![Win11 左下角任务栏歌词](docs/assets/demos/github/win-taskbar-demo.gif) | ![自由悬浮歌词与自动翻转六键工具条](docs/assets/demos/github/win-floating-demo.gif) |

### 顶部浮岛与黑胶工作室实时联动

![顶部浮岛与黑胶工作室实时联动](docs/assets/demos/github/win-top-island-demo.gif)

## macOS 与 Windows 功能对比

| 功能 | macOS 14+ | Windows 11/10 |
| --- | --- | --- |
| 下载格式 | Apple 芯片版 DMG | x64 安装版 .exe / 便携版 .zip |
| 系统栏布局 | 菜单栏 · MacBook 刘海 | Win11 任务栏 · 顶部浮岛 |
| 自由悬浮 | 双行滚动高亮、六键悬浮工具条、七色调色板、锁定与点击穿透 | 双行滚动高亮、自动翻转六键工具条、七色调色板、锁定与点击穿透 |
| 黑胶工作室 | 旋转专辑唱片、沉浸歌词、点击跳转、歌词分享卡 | 旋转专辑唱片、沉浸歌词、点击跳转、歌词分享卡 |

<a name="39-supported-players"></a>

## 兼容 39+ 款播放器

支持 Spotify、Apple Music、YouTube Music、网易云音乐、QQ 音乐、汽水音乐、TIDAL、Qobuz、Plexamp、Roon 等。Windows 通过系统媒体会话同步，MusicBee 和 foobar2000 等播放器可能需要先启用相应集成。兼容情况和播放控制能力随平台和播放器而异。

[查看兼容播放器目录](https://notchmuse.com/zh/compatible-players/)。

<a name="quick-start"></a>

## 快速上手

1. **下载 NotchMuse。**
   - **macOS 14+（Apple 芯片）** — 支持 Homebrew 或终端一键脚本安装，也可直接打开 [DMG](https://github.com/Xiye88/NotchMuse/releases/latest/download/NotchMuse.dmg) 拖入「应用程序」：
     ```bash
     brew install --cask xiye88/tap/notchmuse
     # 或无需 Homebrew 一键安装：
     curl -fsSL https://notchmuse.com/install.sh | bash
     ```
   - **Windows 11/10（64 位）** — 支持 PowerShell 一键安装，也可直接下载[便携版 .zip](https://github.com/Xiye88/NotchMuse/releases/latest/download/NotchMuse-Windows-win-x64-portable.zip) 或[安装版 .exe](https://github.com/Xiye88/NotchMuse/releases/latest/download/NotchMuse-Windows-Setup.exe)：
     ```powershell
     irm https://notchmuse.com/install.ps1 | iex
     ```
2. **播放一首歌。** 打开兼容的音乐播放器并开始播放。Mac 如有提示，允许自动化权限以同步曲目。两端都无需注册 NotchMuse 账号。
3. **选一个歌词位置。** 在设置中切换系统栏或自由悬浮，也可以打开黑胶工作室，从头到尾跟着歌词听。

## 隐私与安全

NotchMuse 无需注册。仅匿名使用统计（可在设置随时关闭 · 绝不收集歌名、歌手或音频）。在「设置 → 通用」中可以关闭「匿名使用统计」。应用不会录制或上传音频。应用读取播放信息，并可能将歌名、歌手、专辑和时长发给第三方歌词服务以匹配歌词。能否找到歌词取决于歌曲和服务覆盖情况。

若 macOS 首次打开官方版本时拦截了应用，可前往「系统设置 → 隐私与安全性 → 仍要打开」。详见[安装与权限说明](docs/community/SUPPORT.md)和 [Apple 指引](https://support.apple.com/zh-cn/102445)。

NotchMuse 采用 [MIT 许可证](LICENSE)。更多信息请见[第三方组件声明](THIRD_PARTY_NOTICES.md)和[开发文档](docs/README.md)。

<a name="community--support"></a>

## 社区与支持

| QQ 用户群（1137981671） | USDT · EVM |
| :---: | :---: |
| <a href="https://qm.qq.com/q/J6W0oSPtu0"><img src="docs/assets/readme/qq-group-qr.png" width="150" alt="QQ 用户群（1137981671）"></a> | <img src="docs/support/usdt-evm.png" width="150" alt="USDT · EVM"> |
| [点击加群](https://qm.qq.com/q/J6W0oSPtu0) | ETH · BSC · Arbitrum · Optimism<br>仅限 USDT |

<a name="contact"></a>

## 反馈与商务合作

- **邮箱** [support@notchmuse.com](mailto:support@notchmuse.com)，欢迎反馈与商务合作。
- **交流** [加入 QQ 用户群 1137981671](https://qm.qq.com/q/J6W0oSPtu0)，和其他用户交流。
- **GitHub** [提交 Issue](https://github.com/Xiye88/NotchMuse/issues)，报告问题或提出功能建议。

## Star 趋势

<a href="https://www.star-history.com/#Xiye88/NotchMuse&amp;Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=Xiye88/NotchMuse&amp;type=Date&amp;theme=dark">
    <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/svg?repos=Xiye88/NotchMuse&amp;type=Date">
    <img alt="Star 趋势 · Xiye88/NotchMuse" src="https://api.star-history.com/svg?repos=Xiye88/NotchMuse&amp;type=Date">
  </picture>
</a>
