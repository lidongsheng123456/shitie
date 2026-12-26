<p align="center"><img src="assets/logo.png" width="76" alt="拾贴 Logo"></p>
<h1 align="center">拾贴 · Shitie</h1>
<p align="center">文字、截图、文件，复制之后随时找回。</p>
<p align="center"><a href="https://github.com/lidongsheng123456/shitie/releases/latest"><strong>下载 Windows 版</strong></a> · <a href="README.en.md">English</a> · <a href="https://github.com/lidongsheng123456/shitie/issues/new/choose">反馈问题</a> · <a href="LICENSE">MIT</a></p>

[![Windows build](https://github.com/lidongsheng123456/shitie/actions/workflows/build.yml/badge.svg)](https://github.com/lidongsheng123456/shitie/actions/workflows/build.yml)

**离线、本机保存、无需账号。** 拾贴是一款开源 Windows 剪贴板助手：记住运行期间复制的内容，用分组和标签整理，再快速复制到需要的地方。

![界面交互概览，使用演示数据](docs/images/interaction-demo.gif)

*交互概览使用受控演示数据，展示实际界面的预览、整理、设置和图片查看。*

## 可以帮你做什么

- **少翻找**：搜索以前复制的文字、链接、图片和文件名，常用内容可以置顶。
- **整理资料**：一个记录归入一个分组，可添加多个标签；点击标签或搜索 `#标签名` 筛选。
- **看清截图**：点击图片放大，滚轮缩放、拖动平移，支持100%、适应窗口和另存为PNG。
- **留住文件副本**：复制实际文件或文件夹时另存副本，原路径变化后仍可从历史恢复。
- **操作不断线**：整理、设置、详情在按钮旁展开气泡，点空白或按 Esc 收起；反馈固定在底部，不遮挡按钮。

## 一分钟开始

1. 从 [Releases](https://github.com/lidongsheng123456/shitie/releases/latest) 下载 `Shitie-版本号-windows.zip` 并解压。
2. 双击 `Shitie.exe`，之后复制的内容会自动保存。
3. 按 **Ctrl+Shift+V** 呼出。单击记录看预览，**双击或回车复制**，回到目标软件按 Ctrl+V。

需要桌面快捷方式时，在解压目录运行：

```powershell
powershell -ExecutionPolicy Bypass -File scripts/install.ps1
```

Windows 10 / 11，需 .NET Framework 4.8，不需要 .NET SDK。关闭窗口后仍在托盘记录；从托盘或设置中退出。登录启动为可选设置。安装包未进行代码签名，同页提供 `SHA256SUMS.txt` 供校验。

## 常用操作

| 想做什么 | 怎样操作 |
| --- | --- |
| 快速打开 | `Ctrl+Shift+V` |
| 搜索 | 顶部搜索框，或 `Ctrl+F` |
| 再次复制 | 双击记录 / 回车 / 右侧「复制」 |
| 只要纯文字 | 预览工具栏的 `T` |
| 新建分组 | 左侧分组旁 `+`，输入名称后回车 |
| 分组、打标签 | 选中记录后点击 `⌗`；标签回车添加，修改自动保存 |
| 查看大图 | 点击右侧图片；滚轮缩放，拖动平移，`Esc` 关闭 |
| 暂停记录 | 顶部暂停按钮 |

<details>
<summary>更多界面：整理、设置、图片查看</summary>

![整理气泡](docs/images/organize.png)
![设置页](docs/images/settings.png)
![图片查看器](docs/images/image-viewer.png)

</details>

## 保存范围和隐私

支持普通文字、URL、HTML/RTF 富文本、截图与图片、实际文件和文件夹；同时尽量保留应用提供的原始格式。**无法保证永久恢复所有软件的内部对象、虚拟附件或私有句柄。** 具体格式和容量边界见 [保存范围](docs/clipboard-formats.md)。

历史保存在 `%LOCALAPPDATA%\Programs\Shitie\data\history`，默认永久保留，手动删除，不上传服务器。当前**没有应用层加密**，密码等敏感内容也可能被记录。请按需要暂停记录和删除历史，不要在 Issue 中上传真实历史目录。

启动前已被替换的剪贴板内容无法找回。旧版历史会自动迁移；同一文字的格式更新合并为一条，已有重复记录合并显示，原文件不批量删除。升级前先从托盘退出，只替换程序，不删除 `data/`。

## 开发与参与

```powershell
./scripts/build.ps1
./build/Shitie.Tests.exe
# 在独立 Windows 桌面执行交互测试，先退出运行中的拾贴：
./build/Shitie.Tests.exe --clipboard
```

WPF + C#，使用系统 .NET Framework 编译器，无外部 NuGet 包依赖。XAML、PNG和多尺寸ICO嵌入可执行文件。验证范围见 [检查记录](docs/validation.md)，发布步骤见 [维护者说明](docs/releasing.md)。

欢迎帮助完善多屏与显示缩放、键盘/辅助功能、应用格式兼容和界面翻译。先看 [贡献指南](CONTRIBUTING.md)，问题请带复现步骤和脱敏截图。

如果拾贴对你有帮助，欢迎点一个 Star，方便以后找到它。项目采用 [MIT 许可证](LICENSE)。
