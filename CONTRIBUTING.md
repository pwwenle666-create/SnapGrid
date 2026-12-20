# 贡献指南 (Contributing to SnapGrid)

感谢你关注并参与 **SnapGrid 灵动分屏** 的开发！为了让项目保持极简、稳定、零依赖，请在提交代码前阅读以下约定。

## 1. 开发环境

- **操作系统**：Windows 10 / 11
- **编译器**：Windows 内置 `.NET Framework 4.x` 编译器（`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`）
- **无需**：Visual Studio、.NET SDK、NuGet 包或任何第三方运行时

## 2. 核心编码约定

1. **严格使用 C# 5 语法**
   因为内置 `csc.exe` 使用 C# 5 编译器，**请勿使用 C# 6+ 语法**，包括但不限于：
   - 字符串插值 `$""`（请改用 `string.Format`）
   - 空值条件运算符 `?.`
   - 表达式体成员 `=>`
   - `nameof(...)`
   - 内联 `out var`
   - `using` 声明与目标类型 `new()`
2. **保持零外部依赖**
   仅引用 .NET Framework 自带程序集：`System.dll`、`System.Core.dll`、`System.Drawing.dll`、`System.Windows.Forms.dll`、`System.Web.Extensions.dll`。
3. **资源释放与低内存**
   GDI+ 对象（`Pen`、`Brush`、`Font`、`GraphicsPath`、`Icon`）需及时 `Dispose()`；低级钩子回调（`WH_MOUSE_LL`）必须保持委托引用存活，且避免在钩子内执行阻塞逻辑。
4. **不要提交二进制产物**
   `SnapGrid.exe`、`*.pdb` 等构建产物已被 `.gitignore` 忽略，请勿强制提交到 Git 历史。发布二进制请通过 GitHub Releases 附件分发。

## 3. 本地编译与自测

```powershell
# 1. 编译
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1

# 2. 运行自动化自测
$p = Start-Process -FilePath .\SnapGrid.exe -ArgumentList '--self-test' -NoNewWindow -Wait -PassThru -RedirectStandardOutput selftest_out.txt
Get-Content selftest_out.txt
Remove-Item selftest_out.txt -ErrorAction SilentlyContinue
Write-Output "ExitCode=$($p.ExitCode)"
```

提交 PR 前请确认：
- `build.ps1` 编译 **0 错误 0 警告**；
- `--self-test` 所有用例均为 **`PASS`** 且 **`ExitCode=0`**；
- 未硬编码任何本地个人路径（如 `C:\Users\<用户名>\...`）。

## 4. 发版流程（维护者参考）

1. 更新 `CHANGELOG.md` 中的版本号与变更说明。
2. 本地编译最新的 `SnapGrid.exe` 并跑通 `--self-test`。
3. 创建 Git 标签并推送：
   ```bash
   git tag -a v1.x.x -m "SnapGrid v1.x.x"
   git push origin main --tags
   ```
4. 在 GitHub **Releases** 页面基于该标签创建 Release，将 `SnapGrid.exe` 作为附件上传，并在说明中标注功能更新与 SmartScreen 未签名提示。
5. （可选）如有代码签名证书，可在上传前使用 `signtool` 对 `SnapGrid.exe` 进行签名，以消除 Windows SmartScreen 提示。
