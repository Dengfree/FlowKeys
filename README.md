<div align="center">
  <img src="FlowF_IconPack/FlowF_256.png" alt="FlowKeys 图标" width="128" height="128">
  <h1>FlowKeys</h1>
  <p>适用于 Windows 的轻量级悬浮键盘、键位可视化与替代布局练习工具。</p>
</div>

## 项目简介

FlowKeys 是一个使用 .NET 8 和 WPF 开发的 Windows 悬浮键盘。它能够实时显示物理键盘按键状态，也可以作为屏幕键盘向当前窗口发送输入。

项目提供多种内置键盘布局、外观定制、学习模式、全局快捷键、自动隐藏、鼠标穿透、自定义布局与 Kanata 层同步等功能，适合练习 Colemak、Dvorak、Canary、Graphite 等替代键盘布局。

## 主要功能

- 实时显示物理键盘按键状态
- 点击屏幕按键向前台窗口发送输入
- 支持普通、矩阵、分体矩阵和完整 QWERTY 键盘
- 可选顶部数字行、重音符键和六列布局
- 支持主布局与备用布局同时显示
- 支持 Shift 响应式符号映射
- 支持自定义键盘布局、按键别名和忽略按键
- 支持 held 与 toggle 类型的自定义键盘层
- 支持通过 TCP 与 Kanata 同步当前层
- 学习模式按手指负责区域显示不同颜色
- 可调整按键尺寸、间距、圆角、边框、阴影、字体和动画
- 内置 RGBA 颜色编辑器，支持键盘实时预览
- 支持窗口透明度、位置记忆和跟随鼠标所在显示器
- 支持自动隐藏和鼠标穿透观察模式
- 支持系统托盘、开机启动和全局快捷键
- 单实例运行，避免重复注册快捷键和托盘图标
- 支持高 DPI 和多显示器环境

## 系统要求

### 直接运行

- Windows 10 或 Windows 11（64 位）
- .NET 8 Desktop Runtime（使用框架依赖发布时需要）
- 管理员权限

程序清单当前使用 `requireAdministrator`，启动时 Windows 会显示 UAC 提示。这用于提高向其他应用发送键盘输入时的兼容性。

### 从源码构建

- Windows 10 或 Windows 11（64 位）
- .NET 8 SDK
- Visual Studio 2022、Visual Studio Code 或其他支持 .NET 8 的开发环境

项目所需的 DM Mono 和 Manrope 字体已包含在 `Assets/Fonts` 中，克隆后无需额外准备字体目录。

## 快速开始

### 1. 克隆项目

```powershell
git clone <your-repository-url>
cd FlowKeys
```

将 `<your-repository-url>` 替换为上传后的 GitHub 仓库地址。

### 2. 还原并构建

```powershell
dotnet restore .\FlowKeys.sln
dotnet build .\FlowKeys.sln -c Release
```

### 3. 运行

```powershell
dotnet run --project .\FlowKeys.csproj -c Release
```

应用启动后会驻留在系统托盘。默认使用 `Ctrl + Shift + K` 显示或隐藏悬浮键盘，也可以双击托盘图标进行切换。

## 默认快捷键

| 功能 | 默认快捷键 |
| --- | --- |
| 显示或隐藏键盘 | `Ctrl + Shift + K` |
| 切换自动隐藏 | `Ctrl + Alt + W` |
| 切换观察模式（鼠标穿透） | `Ctrl + Alt + E` |
| 显示或隐藏顶部数字行 | `Ctrl + Alt + R` |
| 打开设置 | `Ctrl + Alt + T` |
| 提高窗口透明度 | `Ctrl + Alt + ↑` |
| 降低窗口透明度 | `Ctrl + Alt + ↓` |
| 隐藏键盘 | `Esc` |

所有全局快捷键都可以在设置窗口中修改或禁用。启用的快捷键必须至少包含一个修饰键，并且不能使用重复组合。

## 内置布局

项目当前包含以下布局：

- QWERTY
- QWERTY Full
- Colemak
- Dvorak
- Colemak-DH
- Colemak-DH Matrix
- Canaria
- Canary
- Canary Matrix
- Engram
- Focal
- Gallium
- Gallium V2
- Graphite
- Halmak
- Hands Down
- NERPS
- Norman
- Sturdy
- Sturdy Angle
- Workman

还可以通过高级配置添加自定义布局，并覆盖同名的内置布局。

## 配置文件

应用配置保存在：

```text
%AppData%\FlowKeys\
├── config.json
├── flowkeys_config.json
└── logs\
  └── flowkeys.log
```

### `config.json`

由设置窗口管理，保存以下内容：

- 启动行为和全局快捷键
- 自动隐藏、鼠标穿透和窗口透明度
- 键盘布局、尺寸、位置和缩放
- 字体、颜色、边框、阴影和动画
- 学习模式配色
- Kanata 与多显示器相关开关

未按下键帽背景色和统一文字颜色采用 CSS RGBA 格式：`#RRGGBBAA`。其他颜色配置采用 WPF ARGB 格式：`#AARRGGBB`。

### `flowkeys_config.json`

高级配置文件支持 JSON 注释和尾随逗号，可配置：

- `DefaultUserLayout`：默认自定义布局
- `AltLayout`：备用布局
- `UserLayouts`：用户布局和自定义层
- `CustomShiftMappings`：Shift 状态显示映射
- `CustomAliases`：组合按键别名
- `CustomKeys`：自定义虚拟键码映射
- `IgnoredKeys`：不触发键盘显示或状态更新的按键
- `KanataHost` 和 `KanataPort`：Kanata TCP 地址

可以在设置窗口的“高级”页面打开或重新加载该文件。

## Kanata 集成

启用 Kanata 后，应用会连接默认地址 `127.0.0.1:4039`，根据收到的层状态消息切换当前显示布局。连接断开后应用会记录日志并自动尝试重新连接。

使用前需要：

1. 在 Kanata 中启用 TCP 服务。
2. 在 `flowkeys_config.json` 中配置对应主机和端口。
3. 定义与 Kanata 层名称匹配的用户布局。
4. 在设置窗口中启用 Kanata 集成。

## 发布

生成 Windows x64 单文件、框架依赖版本：

```powershell
dotnet publish .\FlowKeys.csproj `
  -c Release `
  -r win-x64 `
  --self-contained false `
  -p:PublishSingleFile=true
```

发布结果位于：

```text
bin\Release\net8.0-windows\win-x64\publish\
```

如果希望目标电脑不需要预装 .NET 8 Desktop Runtime，可将 `--self-contained false` 改为 `--self-contained true`。自包含版本体积会明显增大。

## 测试

项目使用自定义可执行测试运行器。运行完整测试：

```powershell
dotnet run --project .\tests\FlowKeys.Tests\FlowKeys.Tests.csproj `
  -c Debug `
  --no-restore
```

测试覆盖配置读写和迁移、键盘布局、按键输入、层状态、Kanata 消息、设置验证、实时颜色预览以及 WPF 窗口资源加载。

## 项目结构

```text
FlowKeys/
├── Controls/                 # 自定义 WPF 控件和按键动画
├── FlowF_IconPack/           # 多分辨率程序与托盘图标
├── Infrastructure/           # Win32、命令、通知与颜色工具
├── Models/                   # 配置、布局和状态模型
├── Services/                 # 输入、钩子、热键、配置、托盘与 Kanata 服务
├── ViewModels/               # 主窗口和设置窗口视图模型
├── tests/                    # 自定义测试项目
├── App.xaml                  # WPF 应用入口
├── MainWindow.xaml           # 悬浮键盘界面
├── SettingsWindow.xaml       # 设置界面
├── ColorPickerWindow.xaml    # RGBA 颜色编辑器
└── FlowKeys.csproj           # .NET 项目配置
```

## 开发说明

- 技术栈：.NET 8、C# 12、WPF、少量 Windows Forms 托盘 API
- 项目不依赖第三方 NuGet 包
- Windows Forms 仅用于 `NotifyIcon` 和托盘菜单
- 键盘监听、全局热键和输入发送通过 Win32 API 实现
- 普通设置支持实时预览；颜色拖动使用轻量预览通道，不会重复重建键盘布局
- 自动隐藏和鼠标穿透为互斥模式，鼠标穿透优先

## 常见问题

### 点击按键后目标程序没有收到输入

目标程序可能以更高完整性级别运行。请确认 FlowKeys 已通过 UAC 以管理员权限启动，并检查日志文件中的输入目标和错误信息。

### 全局快捷键无法注册

快捷键可能已被其他程序占用。可以通过托盘菜单打开设置并更换组合，也可以暂时禁用全局快捷键。

### 托盘图标或窗口图标没有更新

请完全退出旧实例后重新启动。Windows 资源管理器可能缓存可执行文件图标，重新生成发布目录或刷新图标缓存后即可更新。

### 配置损坏后程序无法按预期显示

应用会在配置无效时回退到安全默认值。可以备份后删除 `%AppData%\FlowKeys\config.json`，重新启动应用生成默认配置。

## 致谢

FlowKeys 的功能设计、键盘布局与配置能力参考并移植自 Angelo Convento 的开源项目 [OverKeys](https://github.com/conventoangelo/OverKeys)，在此向原作者和贡献者表示感谢。原项目采用 GPL-3.0 许可证；发布和分发 FlowKeys 时应保留来源说明，并遵守原项目许可证要求。

图标资源位于 `FlowF_IconPack`。发布前请确认图标和字体资源的授权条款允许在目标仓库中分发。

## 贡献

欢迎通过 Issue 或 Pull Request 提交问题修复和功能改进。提交前建议：

1. 确保项目能够在 Windows x64 环境构建。
2. 运行完整测试并确认全部通过。
3. 将改动限制在相关功能范围内。
4. 不要提交 `bin`、`obj`、`.vs` 和用户配置文件。

## 许可证

当前仓库尚未包含独立的 `LICENSE` 文件。公开发布前请根据项目来源、字体和图标授权情况选择并添加合适的开源许可证。
