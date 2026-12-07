# qpdf GUI

给 [qpdf](https://github.com/qpdf/qpdf) 套的图形界面。加密解密、合并、拆分、页面处理、结构修复，点鼠标就行，不用记命令行参数。

所有操作都在本机完成，文件不会上传到任何服务器。

**兼容 Windows 7 SP1 及以上**，自带 qpdf，解压即用，不需要装 Python 或配环境变量。

---

## 功能

| 功能 | 说明 |
|---|---|
| **加密与解密** | 设置打开密码与权限密码，控制打印、修改、复制、注释权限；支持 AES-256 / AES-128 / RC4-40 三种强度；也可移除已有密码 |
| **合并文件** | 多个 PDF 按顺序拼成一个，每个文件可单独指定取哪几页，可保留第一个文件的书签大纲 |
| **拆分与提取** | 把指定页范围提取成新文件，或按每 N 页拆成多个文件 |
| **页面处理** | 旋转指定页面（90/180/270 度）并可展平到页面内容；按自定义顺序重排、删除页面 |
| **修复与转换** | 重建结构损坏的 PDF；转换 PDF 版本（1.4–2.0）；线性化；移除元数据 |
| **文件信息** | 查看页数、大小、加密状态、结构检查结果 |

## 下载

到 [Releases](https://github.com/freewowo/qpdf-gui/releases) 页面下载 `QpdfGui-1.0-win64.zip`，解压后双击 `QpdfGui.exe`。

解压后目录结构：

```
QpdfGui-1.0/
├── QpdfGui.exe
├── README.txt
├── LICENSE-qpdf-Apache-2.0.txt
└── qpdf/bin/          ← 内置 qpdf，不要单独把 exe 拿出来
```

## 系统要求

- Windows 7 SP1 / 8 / 10 / 11
- **64 位系统**（qpdf 官方只提供 x64 二进制）
- .NET Framework 4.0 或更高

Win7 默认带 3.5，若未安装 4.0，装一次 [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework) 即可。

## 页范围语法

```
1-5        第 1 到第 5 页
1,3,7      第 1、3、7 页
1-3,8,z    第 1 到 3 页、第 8 页、最后一页
z          最后一页
r2         倒数第 2 页
1-z:even   全部偶数页
1-z:odd    全部奇数页
1-10,x5    第 1 到 10 页，但不含第 5 页
```

## 从源码构建

需要 .NET SDK（任意 6.0+ 版本均可编译 net40 目标）。

```bash
cd QpdfGui
dotnet build -c Release
# 产物：bin/Release/net40/QpdfGui.exe
```

打包便携版时，把 qpdf 的 `qpdf.exe` 和同目录的 DLL 放到 `qpdf/bin/` 下即可。程序按以下顺序探测 qpdf：

1. 用户在界面中手动指定的路径（记录在 `%APPDATA%\QpdfGui\qpdf.path`）
2. `程序目录\qpdf\bin\qpdf.exe`
3. `程序目录\qpdf.exe`
4. 系统 `PATH` 中的 qpdf
5. `C:\Program Files\qpdf\bin\qpdf.exe`

## 测试

`TestHarness/` 是一个控制台测试程序，通过反射驱动各面板的 `OnRunClicked`，捕获生成的 qpdf 命令并实际执行，验证参数拼接与产出结果。

```bash
cd TestHarness
dotnet build -c Release
bin/Release/net40/TestHarness.exe
```

当前覆盖 26 项断言，全部通过。

## 技术说明

**为什么用 C# WinForms 而不是 Python/Qt？**

因为要支持 Windows 7。Qt 6（PySide6/PyQt6）最低要求 Windows 10，在 Win7 上无法启动；Qt 5 虽能跑，但搭配 Python 运行时后体积 50MB 以上、启动需数秒。C# + .NET Framework 4.0 的产物只有 62KB，启动瞬间完成，Win7 兼容性最好。

**qpdf 二进制为什么能跑在 Win7？**

qpdf 12.4.3 的 Windows 构建基于 MinGW-w64，PE 子系统版本 5.2，只依赖 `msvcrt.dll` 和 Vista 级别以下的 KERNEL32 函数（如 `AcquireSRWLockExclusive`、`InitializeConditionVariable`），不依赖 UCRT，也没有调用 Win8+ 专属 API。

## 许可

本项目的源代码采用 [MIT License](LICENSE)。

内置的 qpdf 由 Jay Berkenbilt 及贡献者开发，采用 [Apache License 2.0](QpdfGui/LICENSE-qpdf-Apache-2.0.txt) 授权，许可证全文随程序一同分发。

qpdf 附带的 MinGW 运行库（`libgcc_s_seh-1.dll`、`libstdc++-6.dll`、`libwinpthread-1.dll`）分别适用 GCC 运行时例外条款与 MIT 类许可，允许随程序分发。

## 注意

- 加密后请记住密码。qpdf 没有后门，忘记密码无法恢复。
- 输出路径与输入路径相同时程序会原地覆盖，操作前建议备份。
- 「强制转换 PDF 版本」只改写版本号，不会移除文件中的新特性，仅建议用于兼容性测试。
