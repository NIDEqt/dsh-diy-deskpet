# DIY 桌宠（DeepSeek Harness 插件）

一个用于 DSH 的 Windows 桌面宠物组合包。启用后会启动一只可自定义的桌宠：
支持拖动、点击互动、待机散步，也可以使用你自己的 DeepSeek API Key 聊天。

![screenshot](./screenshot.png)

## 功能

- 拖动、点击互动、待机散步、屏幕边缘限制
- 自定义预设形象、人物设定、互动台词、点击音效
- 预设包导出 / 导入
- 可选聊天：使用你自己的 DeepSeek API Key
- 原生 Windows 窗口，不依赖网页

## 系统要求

- Windows 10 / 11（64 位）
- .NET Framework 4.8
- DSH 44.7.0 或兼容的 44.x 版本

## 安装

1. 打开 DSH 的 **插件** 页面，进入插件市场（dshmarket）。
2. 搜索 **DIY 桌宠** 或 **DIY Deskpet**。
3. 安装后，在 **插件 → 已安装** 启用 **DIY 桌宠**。

插件已收录到 `awesome-dsh-plugin` 精选列表，不需要手动添加索引源。

### 如果安装时 GitHub 超时

插件市场安装前会检查 GitHub，默认只等 5 秒。
网络较慢时，在 profile 的 `cordis.patch.yml` 中加入：

```yaml
- id: plugin-manager
  name: "@deepseek-ai/dsh-plugin-manager"
  config:
    githubConnectionTimeoutMs: 60000
```

重启 DSH 后重试；也可以给 Git 配置代理。

## 工作方式

启用组合包后，插件会：

1. 把 `DesktopPet.exe` 和默认 `char.png` 复制到
   `%LOCALAPPDATA%\DIY Deskpet`；
2. 从该目录启动桌宠；
3. 禁用组合包时关闭桌宠进程。

你的配置、自定义形象和预设都保存在 `%LOCALAPPDATA%\DIY Deskpet`，
升级插件不会覆盖这些数据。

在插件管理里禁用组合包即可关闭桌宠；如果手动关闭了桌宠，
重新启用组合包即可再次启动。

## 已知问题

- 仅支持 Windows，macOS / Linux 不可用。
- 原生 exe 目前未签名，首次运行可能触发 SmartScreen。
- 网络较慢时，市场安装可能卡在 GitHub 连接检查；见上面的超时设置。
- 部分 QQ 拼音版本可能不显示聊天输入候选框；建议使用微软拼音或搜狗拼音。

## 数据与卸载

禁用或卸载组合包会停止桌宠。若要删除本地数据，请删除：

```
%LOCALAPPDATA%\DIY Deskpet
```

该目录包含 `pet-config.json`（包括你配置的 API Key）以及自定义预设和图片。

## 源码与构建

原生 WinForms 源码在
[`native-src/`](https://github.com/NIDEqt/dsh-diy-deskpet/tree/main/native-src)。
构建：

```powershell
cd native-src
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

插件本身是普通 ESM；`index.js` 负责启动和关闭原生程序。

## 隐私

- 插件本身不收集统计信息，也不向作者服务器发送数据。
- 只有在你启用聊天并配置自己的 API Key 后，聊天内容才会发送到
  `https://api.deepseek.com`。
- API Key、人物设定、预设和图片都保存在 `%LOCALAPPDATA%\DIY Deskpet`。

## 许可证

MIT，详见 [LICENSE](./LICENSE)。

本项目为非官方第三方项目，与 DeepSeek 无隶属关系。
