# 参与开发

欢迎通过 Issue 报告问题，通过 Pull Request 提交改进。

请使用中文说明复现步骤、Windows 版本、缩放比例和预期结果。截图前请遮住剪贴板中的个人内容，不要上传 `data/`、`history/`、密钥或真实剪贴板数据。

运行 `./scripts/build.ps1` 构建，再运行 `./build/Shitie.Tests.exe` 验证持久化。需要 Windows 桌面的测试使用 `--clipboard`；它会临时替换系统剪贴板，结束时尝试恢复，建议先退出正在运行的拾贴。不要在 CI 中运行 `--real-store` 或 `--app-probe`。

源码按 UI、Services、Platform、Domain 分工，注释解释限制与原因。新增复制格式时请提供脱敏的测试样本和恢复验证。当前接口仍处于早期阶段。

界面源文件在 `src/Desktop/`，XAML 和品牌资源会嵌入 EXE。分组和标签属于记录元数据；修改记录保存流程时须验证富文本通知合并后仍保留组织信息。
