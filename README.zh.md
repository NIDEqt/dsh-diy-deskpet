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

1. 打开 DSH 的 **插件 → 发现**。
2. 点 **添加索引源**，填入：

   ```
   https://cdn.jsdelivr.net/npm/dsh-diy-deskpet@0.1.0/market-index.json
   ```

3. 在索引中安装 **DIY 桌宠**。
4. 到 **插件 → 已安装** 启用该组合包。

> 当前 DSH 版本没有官方插件索引，所以需要手动添加索引源。
> 如果 jsDelivr 地址发生重定向，可改用 unpkg：
> `https://unpkg.com/dsh-diy-deskpet@0.1.0/market-index.json`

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

## 隐私

- 插件本身不收集统计信息，也不向作者服务器发送数据。
- 只有在你启用聊天并配置自己的 API Key 后，聊天内容才会发送到
  `https://api.deepseek.com`。
- API Key、人物设定、预设和图片都保存在 `%LOCALAPPDATA%\DIY Deskpet`。
- 原生 Windows 程序，和独立运行的 DIY 桌宠是同一套应用。

## 卸载 / 清理

禁用或卸载组合包会停止桌宠。若要删除本地数据，请删除：

```
%LOCALAPPDATA%\DIY Deskpet
```

## 许可证

MIT，详见 [LICENSE](./LICENSE)。

本项目为非官方第三方项目，与 DeepSeek 无隶属关系。
