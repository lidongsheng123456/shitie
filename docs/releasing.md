# 维护者发布流程

1. 更新 `src/AssemblyInfo.cs` 中版本及 `CHANGELOG.md`。
2. Windows 上执行 `scripts/build.ps1`，运行 `build/Shitie.Tests.exe`；交互桌面再运行 `--clipboard`。
3. 提交源码后创建同版本标签，例如 `v0.2.0`，推送 main 和该标签。
4. `Windows release` 工作流核对 EXE 版本与标签，构建、测试并创建 GitHub Release。
5. 检查发布页存在 Windows ZIP 和 `SHA256SUMS.txt`，核对流水线为成功后再对外宣布。

可通过 Actions 中的手动触发重跑已有标签；已经创建的发布只替换同名附件。无需在仓库存放个人令牌，工作流仅使用 GitHub 自动提供且限定为内容写入的 `GITHUB_TOKEN`。

仓库默认分支使用 main。README、MIT许可证、CODEOWNERS、贡献说明、安全说明、问题模板、PR模板和Actions依赖更新配置均由源码管理。仓库描述、主题、分支保护或私密漏洞报告等网页设置需要维护者权限单独设置，配置文件不会假装替代这些开关。
