发布清单（npm）
================

前置条件
--------
- npm 账号已登录：`npm login`
- 包名 `dsh-diy-deskpet` 在发布前再次确认可用
- 当前 DSH 版本：44.7.0（索引里 engines.dsh = ^44.7.0）

重要：npm registry
------------------
如果 `npm config get registry` 显示 `https://registry.npmmirror.com`，
`npm login` 会跳到 CNPM，而 CNPM 是镜像，不能发布 npm 包。

本项目已放置 `.npmrc`：

  registry=https://registry.npmjs.org/

在该目录下执行 `npm config get registry` 应显示官方地址。
如果仍显示镜像，登录/发布时显式加参数：

  npm login --registry=https://registry.npmjs.org/
  npm publish --registry=https://registry.npmjs.org/ --access public

不需要把全局 registry 改掉；这个 `.npmrc` 只影响当前项目。

一、本地检查
------------
  cd D:\SoftWare\OJJ\WorkSpace\New1\dsh-diy-deskpet
  node --check index.js
  npm pack --dry-run

确认打包内容包含：
  index.js
  cordis.patch.yml
  locale/en.json, locale/zh.json
  icon.png, screenshot.png
  market-index.json
  bin/DesktopPet.exe, bin/char.png
  README.md, README.zh.md, LICENSE

二、发布到 npm
--------------
  npm whoami
  npm publish --access public

如果是 scoped 包（例如 @yourname/dsh-diy-deskpet），也使用 --access public。

发布后验证：
  npm view dsh-diy-deskpet version
  npm view dsh-diy-deskpet dist.tarball

三、验证插件索引
----------------
索引文件在 npm 包里，可用 CDN 直接访问：

  https://cdn.jsdelivr.net/npm/dsh-diy-deskpet@0.1.0/market-index.json

备用：

  https://unpkg.com/dsh-diy-deskpet@0.1.0/market-index.json

用浏览器或 PowerShell 确认返回 JSON（200，不是重定向）。

四、在 DSH 中安装测试
---------------------
1. 打开 插件 → 发现 → 添加索引源
2. 填入上面的索引 URL
3. 在索引中找到 DIY 桌宠并安装
4. 到 插件 → 已安装 启用它
5. 确认桌宠启动；禁用后确认进程关闭
6. 检查 %LOCALAPPDATA%\DIY Deskpet 下是否生成配置

如果市场安装失败，也可以先用本地目录测试：
  plugin_manager install_bundle（target 指向
  D:\SoftWare\OJJ\WorkSpace\New1\dsh-diy-deskpet）
安装后同样启用/禁用验证。

五、上架/分享
-------------
当前 DSH 44.7.0 没有官方插件索引，所以：
- 把索引 URL 发到社区/群里，用户手动添加即可看到；
- 如果社区维护了公共索引仓库，按格式把 market-index.json 里的
  plugins[0] 条目提交 PR；
- 安装来源是 npm 的 `dsh-diy-deskpet@0.1.0`。

六、版本更新
------------
1. 修改 package.json version（例如 0.1.1）
2. 同步修改 market-index.json 的 versions（version、publishTimestamp）
3. 同步 README 里的索引 URL 版本号
4. 重新 npm publish
5. 新索引 URL 使用新版本号；已安装用户需要卸载再安装
   （当前市场不支持直接升级）

七、注意事项
------------
- 不要提交任何 API Key、个人预设、char.png 的私人版本
- exe 目前未签名；正式发布建议代码签名
- 插件启用即启动桌宠，禁用即关闭；数据在：
  %LOCALAPPDATA%\DIY Deskpet
- 仅支持 Windows 10/11，package.json 已声明 os: ["win32"]
- 索引中的 publishTimestamp 是 Unix 秒；发布时更新
- 若包名被占用，改成 @你的scope/dsh-diy-deskpet 并同步修改：
  package.json、cordis.patch.yml、market-index.json、README 中的 URL
