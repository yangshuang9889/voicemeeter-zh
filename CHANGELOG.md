---
AIGC:
    Label: "1"
    ContentProducer: 001191440300708461136T1XGW3
    ProduceID: b39d940f30a0c1cf547a23c927f28498_440f704cfa6011f1afe0525400d738b0
    ReservedCode1: 5cUcQBjKJrBPi4gswNLvlCnx13wYbHDLub9Uz3Wxl64m8Rwh5E4/it0125K0jlHmasSolFUE9FkoywyC8zXUvkLVfO2jzBzHZJzkENNaQDdHAEuTUc+pl65mfSqr93CkrTA6CQStnpN3nuEm3o6+IDgDsBdBp1b8PomdBQQGWjFRn//u5EB05vka+6c=
    ContentPropagator: 001191440300708461136T1XGW3
    PropagateID: b39d940f30a0c1cf547a23c927f28498_440f704cfa6011f1afe0525400d738b0
    ReservedCode2: 5cUcQBjKJrBPi4gswNLvlCnx13wYbHDLub9Uz3Wxl64m8Rwh5E4/it0125K0jlHmasSolFUE9FkoywyC8zXUvkLVfO2jzBzHZJzkENNaQDdHAEuTUc+pl65mfSqr93CkrTA6CQStnpN3nuEm3o6+IDgDsBdBp1b8PomdBQQGWjFRn//u5EB05vka+6c=
---

﻿# 变更记录

## V1.4 — 2026-12-18（启动器 v10）

### 背景
官方于 2026-12-18 04:54 把 Voicemeeter 自动升级到 **3.1.3.4**（`voicemeeter8x64.exe`
13,548,576 → 13,605,408 字节）。新版 exe 内部布局整体挪位：

| 节 | 3.1.3.0 | 3.1.3.4 |
| --- | --- | --- |
| `.rdata` | 0x14b000 | 0x151000 |
| `.data` | 0x174000 | 0x17a000 |
| `.pdata` / `text` / `data` | 无 | 0x456000 / 0x461000 / 0x463000 |

旧补丁 987 条中仅 **13 条** 仍落在原 RVA 的可打印串上，974 条错位（62 条写进 `.text`
代码段），表现为拉起后约 10 秒崩溃：`voicemeeter8x64.exe` 3.1.3.4，异常 `0xc0000005`，
偏移 `0x150637`。

### 修复
- `gen_blob_multi.py` 新增 **旧版已汉化副本 + 新版英文副本常量池对齐** 流程：
  用 `_private\voicemeeter8x64.exe`（3.1.3.0 汉化副本）取中文，用当前 3.1.3.4 原版
  取英文原文，`difflib` 对齐 `.rdata` / `.data` 串池，回收英文原文 906 条，未命中 27 条；
- `ORIG` 改为候选链（`exe1` → `_private` 旧版副本），避免硬编码路径失效；
- 新增 `build_dicts_align()` / `build_off_map()` / `_read_ascii()` / `_zlist()`，
  字典构建统一加 `len(key) >= 3` 过滤，去掉单字符误匹配；
- 重新生成六版本 blob：Potato 64 位 **984**、32 位 980，Banana 671 / 668，Voicemeeter 489 / 487；
- `gen_v9.py` 的 `potato_x64` 改为直接取 `patch_blobs_multi.json`（原先仍用 v8 源码内嵌的旧 blob）。

### 新增
- 启动画面新增「**汉化补丁**」一行：`VMCN V1.4 · 适配 Voicemeeter 3.1.3.4`，
  副标题升为 `V1.4 免安装分享版`，画面高度 520 → 556；
- 常量 `PATCH_VER` / `PATCH_TARGET` 便于后续版本只改一处；
- `deploy_v9.py` 校验新增「补丁适配标注」一项，版本串校验改为 V1.4。

### 验证
- 补丁写入点 984 条全部落在串起点（0 异常）；
- 启动器拉起后进程连续存活 **31 秒以上**，事件日志无新崩溃记录（修复前约 10 秒崩溃）；
- 进程内存逐条回读校验：**984 条全部生效，0 条失败**；
- 界面实测中文正常，仍为英文的只剩混音台加密资源层标注（MENU / EQ / MUTE 等）。

### v10 功能增强（同日追加，版本号仍为 V1.4）

- **崩溃日志**：新增 `%APPDATA%\VoicemeeterZH\logs\launcher-YYYYMMDD.log`，记录汉化成功 / 失败（命中条数）、
  找不到目标程序、启动失败错误码、目标程序正在运行等；每条日志附环境行（启动器版本 / 系统版本 / 位数 / 自身路径）；
- 启动器自身未处理异常（`UnhandledException` / `ThreadException`）会被捕获，
  弹窗提示「启动器遇到异常」并给出日志路径，点「是」或 `--show-log` 可直接打开日志目录；
- **汉化失败告知**：`ApplyPatches` 未命中时弹窗标题「汉化未成功」，
  正文说明已按原版英文启动、多半是 Voicemeeter 刚更新，并提示「麻烦告诉杨爽一声：该更新汉化补丁了」；
- 启动画面第二排文案由「制作工具 Marvis」改为「**提醒 告诉杨爽该更新**」；
- `gen_v9.py` 新增 crash / log 代码块与 3 处异常路径 `WriteLog` 注入，版本号未改动（`PATCH_VER` 仍为 V1.4）。

## V1.3 — 2026-11-24（启动器 v9）

### 新增
- **设置窗口 `SettingsForm`**（620×476）：三块设置集中管理
  - ① 汉化目标程序：6 个版本下拉选择，实时显示「已在本机检测到 / 未检测到」与该版本汉化条目数；
  - ② 启动画面等待秒数：`NumericUpDown` 0–15 秒，0 = 不显示启动画面；
  - ③ 开机自动启动：勾选后写入 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`，
    值名 `VoicemeeterZHLauncher`，值内容 `"<启动器路径>" --autostart`；取消勾选并保存即删除该值；
  - 底部按钮：打开设置文件目录 / 保存并应用 / 取消；保存前若目标版本本机未安装会二次确认；
- **多版本汉化**：目标程序从 Potato 64 位扩展为 6 个版本
  | 目标键 | 程序文件 | 条目数 |
  | --- | --- | --- |
  | `potato_x64` | `voicemeeter8x64.exe` | 1043 |
  | `potato_x86` | `voicemeeter8.exe` | 983 |
  | `banana_x64` | `voicemeeterpro_x64.exe` | 674 |
  | `banana_x86` | `voicemeeterpro.exe` | 671 |
  | `vm_x64` | `voicemeeter_x64.exe` | 492 |
  | `vm_x86` | `voicemeeter.exe` | 490 |
- 启动画面新增「设置」按钮（三按钮布局：设置 / 打开配置目录 / 授权与激活帮助），
  副标题与「适用版本」「汉化条目数」按所选目标动态显示；设置里改秒数后按新值继续倒计时；
- 命令行新增 `--settings`（直接开设置窗口，不启动 Voicemeeter）与 `--autostart`
  （供开机自启使用，跳过启动画面）；
- 设置持久化：`%APPDATA%\VoicemeeterZH\settings.ini`，键 `Target` / `SplashSeconds` / `AutoStart`；
- `ConfigInfo` 按目标前缀定位 `VoiceMeeterPotatoDefault.xml` / `VoiceMeeterBananaDefault.xml` /
  `VoiceMeeterDefault.xml`；
- 新增 `gen_v9.py`（生成 6 套 gzip+base64 blob 与设置窗口源码）、`deploy_v9.py`（14 项校验 + 部署）、
  `pack_v9.py`（打分享包 zip）、`src\patch\gen_blob_multi.py`（多版本 blob 生成）。

### 变更
- 交付主程序更名：`Voicemeeter8中文启动器.exe` → `Voicemeeter中文启动器.exe`（Old 版本备份进
  `src\launcher\_archive\`）；
- blob 由单份 base64 改为「6 份 gzip 压缩后 base64」，启动器体积 91 KB → 157 KB；
- `SplashForm.ShowSplash()` 改为接收 `(毫秒, TargetInfo)`，标题与信息区随目标版本变化。

### 已知限制
- Banana 与 Voicemeeter 版本词条覆盖率低于 Potato，`INTELLIPAN` / `VIRTUAL INPUTS` / `VBAN`
  等核心标签仍为英文（词条未覆盖，非乱码）；
- 开机自启仍会弹 UAC，需要用户点「是」才能写入汉化。

## V1.2 — 2026-11-16（启动器 v8）

### 新增
- 启动画面右下角新增「打开配置目录」按钮，一键打开 `%APPDATA%` 并选中
  `VoiceMeeterPotatoDefault.xml`；
- 授权与激活帮助面板底部新增同功能按钮，两个入口共用 `ConfigInfo.OpenConfigDir()`；
- 文件不存在时先打开所在目录并提示「启动一次 Voicemeeter 后自动生成」。

### 变更
- 帮助面板底部按钮由 3 个改为 4 个并重新排版（宽 148 / 112 / 124 / 80，x = 20 / 176 / 296 / 428）；
- 项目结构整理：早期启动器源码与脚本移入 `legacy\launcher_history\`，旧二进制移入
  `legacy\bin_archive\`，`dist` 下 V1.1 解压残留移入 `legacy\dist_archive\`；
- VB-Audio 原版 exe 与重复副本移出仓库目录树（`_private\`，已 gitignore）；
- 新增 `.gitignore`、`LICENSE`（MIT）、`CHANGELOG.md`，重写 `README.md`，项目正式开源；
- 新增 `pack_v8.py`（10 项交付校验 + 打 zip）、`update_docs_v8.py`（交付文档升版）。

## V1.1 — 2026-11-16（启动器 v7）

### 新增
- 「授权与激活帮助」离线面板 `LicenseForm`（820×660），6 页内容：授权机制 / 挑战码变更原因 /
  变更后怎么办 / REGEN 权益 / 异常排查与支持 / 历史结论与免责；
- 启动画面增高 462 → 520，新增左侧圆角按钮「授权与激活帮助（挑战码 / 足迹 / REGEN）」；
- 命令行 `--license` / `-license` / `/license` / `license` 直接开面板，不进入注入流程；
- 面板底部「打开激活日志目录」「复制日志路径」两个操作。

## V1.0 — 2026-11-14（启动器 v5 / v6）

- 启动画面（600×462，5 秒淡出，可点击跳过）、「它能做什么」三条介绍、管理员权限提示、版权与分享声明；
- 补丁条目 530 → **1043 条**，覆盖激活 / 许可证对话框、选项面板、错误提示、VBAN / MIDI / 录音机 / 效果器；
- 对外发布 V1.0 分享包。

## v3 / v4 — 2026-11-14

- v3：补齐第二轮词条与 UTF-16 资源；
- v4：1043 条全量 blob（28,776 字符 base64），启动器稳定版与错误提示完善。

## v1 / v2 — 早期

- 内存注入可行性验证，blob 22,912 / 26,880 字符。

## 已废弃

- 直接修改磁盘上 `voicemeeter8x64.exe` 的汉化方案：约 10 秒后崩溃（`0xC0000005` / `0xC000041D`），
  代码存档于 `legacy\`，**勿用**。
*（内容由AI生成，仅供参考）*
