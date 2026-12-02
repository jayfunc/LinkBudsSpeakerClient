# LinkBuds Speaker 桌面客户端

[English](README.md) | 简体中文

专为 **Sony LinkBuds Speaker（SRS-LS1）** 写的非官方 Windows 客户端。不经过手机 App，直接通过蓝牙
RFCOMM/SPP 使用索尼第二代耳机协议（v2）控制音箱。

![截图](docs/screenshot.zh-CN.png)

## 功能

- 自动发现并连接已配对的 LinkBuds Speaker，也可以手动选设备（已连接 / 未连接分开标注）
- Stereo Pair（双音箱）识别：会提示「检测到 2 台」，并自动连到真正持有链路的那台主音箱
- 电量百分比 + 充电状态（连接后每 8 秒轮询；设备推送的电量变更即时刷新）
- DSEE HX 开关（写入后自动回读确认）
- 6 段自定义均衡器：Clear Bass + 5 段，`-10 ~ +10 dB`
- 多设备连接：列出已配对设备、把播放切到另一台、允许/禁止其它设备抢占播放
- **电池保养**开关（开=充电停在 90%，关=充满 100%；电量显示按设备保养档位换算）
- **蓝牙待机**开关（关掉顶部那颗红色待机灯：关蓝牙待机后，关机不再亮红灯）
- 固件版本、当前编码、多点设备数；设备蓝牙地址可一键隐藏（截图/分享用）
- 协议日志（可展开排查问题）
- Fluent UI（WPF-UI 4.x）+ Mica 背景，深色主题
- 界面中/英双语（在设置里切换，默认跟随系统语言）
- 主题支持 跟随系统 / 浅色 / 深色（在设置里切换）

## 关于 Stereo Pair（两台音箱）

两台 LinkBuds Speaker 组成 Stereo Pair 后，Windows 只会保留**一条**音频 + 控制链路：另一台从机是连到主音箱上的，
在系统里显示为「已配对、未连接」（音频端点状态是 `8 = 未插入`），它的 SPP 控制通道也会超时（实测 `WSAETIMEDOUT 10060`）。

所以客户端的处理是：

- 设备下拉框里两台都会出现，标注「已连接 / 未连接」；
- 自动连接**已连接**的那台主音箱；
- 顶部信息条提示当前处于 Stereo Pair，并说明从机不可单独控制；
- 选到「未连接」的那台点连接时，会直接给出原因而不是干等超时。

EQ / DSEE 写入是发给主音箱的，Stereo Pair 下由主音箱同步给从机，所以调音效对两只音箱是一起生效的。
从机自己的电量目前读不到——主音箱的协议里没有转发从机电池的命令（`22 09` / `22 0A` 均无应答），
要做得靠手机端抓包确认。

## 不做的部分

- **没有降噪 / 环境声 / 音效定位**：SRS-LS1 本身没有这些硬件，设备对 `66 17`、`72 01` 等命令只回 ACK、不应答。
- **音量不在这里**：索尼这套协议没有音量写入命令，请用系统音量或音箱按键（走 AVRCP）。

## 运行

环境：Windows 10/11。构建需要 .NET 8 SDK 或更高；直接运行发布版需要 .NET 8 Desktop Runtime。

1. 先在系统蓝牙设置里连接 LinkBuds Speaker，并放一段音频确认链路已建立；
2. `dotnet run --project LinkBudsSpeakerClient.csproj -c Release`，或下载 Release 后双击 `LinkBudsSpeaker.exe`；
3. 程序会自动找到音箱并连接。

> 音箱同一时间只接受**一条**控制链路。如果手机上的 Sound Connect 正开着设备页面，PC 会连不上
> （日志里是 `WSAEHOSTDOWN 10064`）。退出手机 App 后等两三秒再点「连接」。

## 构建

```powershell
dotnet build LinkBudsSpeakerClient.csproj -c Release
dotnet publish LinkBudsSpeakerClient.csproj -c Release -r win-x64 --self-contained false -o publish
```

`publish/` 已在 `.gitignore` 中排除。

也可以不本地构建：每次 push 到 `main` 且包含代码改动时，GitHub Actions 会自动构建并发布 Release（版本号 `v1.0.<run_number>`，纯文档提交会跳过），
附件是 `LinkBudsSpeaker-win-x64-*.zip`，解压后运行 `LinkBudsSpeaker.exe`（需要 .NET 8 Desktop Runtime）。

## 协议速查（实测，固件 2190）

传输：RFCOMM，服务 UUID `956C7B26-D49A-4BA8-B03F-B17D393CB6E2`（v2）。
帧格式：`3E <转义>(<类型> <序号> <4字节BE长度> <载荷> <校验和>) 3C`，表 1 = `0x0C`，表 2 = `0x0E`。
设备发来的每个数据帧都必须回 `0x01` ACK（序号取反），否则会重传。

| 用途 | 表 | 请求 | 应答 |
|---|---|---|---|
| 握手 | 1 | `00 00` | `01 00 03 00 20 09 00 00`（末两字节 `00 00` = 两张表都支持） |
| 电量 | 1 | `22 00` | `23 00 <电量> <充电状态>` |
| DSEE 读 | 1 | `E6 01` | `E7 01 <0/1>` |
| DSEE 写 | 1 | `E8 01 <0/1>` | 仅 ACK |
| EQ 读 | 1 | `56 00` | `57 00 <预设> 06 <6 个值>` |
| EQ 写 | 1 | `58 00 A1 06 <6 个值>` | 仅 ACK |
| 固件 | 1 | `04 02` | `05 02 <长度> <ASCII>` |
| 已配对设备 | 2 | `36 00` | `37 00 <数量> (<地址17> <槽位> <名长> <名字>)* <播放槽位>` |
| 播放抢占状态 | 2 | `36 01` | `37 01 <0=固定 / 1=自由>` |
| 切换播放设备 | 2 | `3C 01 <地址17>` | `3D 01 <结果> <地址17>` |
| 读设置 | 1 | `26 <id>` | `27 <id> <值>` |
| 写设置 | 1 | `28 <id> <值>` | `29 <id> <值>`；个别设置先收到 `99 <a> <b> …` 确认请求，须立即回 `98 <a> <b> 01` |
| 主动通知 | 1 | 无需请求 | `25 00 <电量> <充电状态>`，同样要回 ACK |

充电状态：`0` = 使用电池，`1` = 充电中，`3` = 充电暂停/完成（保养上限 90% 或已充满；抓包见 `23 00 5a 03`、`25 00 64 03`）。
电量按约 10% 一档上报。开保养时设备把 90% 当满电上限：写 `28 0c 01`（关）后 38ms 就推 `25 00 64 03`（100%），写回 `28 0c 00`（开）又推 `25 00 5a 01`（90%）——同一物理电量在两种档位下刻度不同，不是读错。
注意 `25 0C` / `25 0D` 也会在保养、待机灯变更时推送，但抓包里尾字节恒为 `00`、不代表设置取值，别拿来改开关状态；设置状态仍以 `26/27` 读取为准。

设置项 id（实测）：`0x0C` = 电池保养（`0` 开启/限充 90%，`1` 关闭/充到 100%）；`0x0D` = **蓝牙待机 / Bluetooth Standby**
（`0` 开启 / `1` 关闭，**方向是反的**）。它不是独立的灯控：开启蓝牙待机时，音箱关机后状态指示灯亮红灯；关掉它红灯才会熄灭。
用手机 App 交叉验证过：App 显示待机开启时 `0x0D` 回 `00`，关闭时回 `01`。
注意 `0x28` 是**写**、`0x26` 才是读。把 `0x28` 当读用（缺参数）会被设备当成一次畸形写入，开关状态会被改乱。
`98 <a> <b> 01` 只是对设备 `99 …` 的应答，**不能**在每次写设置后无条件补发：设备会把它当成一次请求并回 `99`，
导致后续 `29` 应答错位（实测表现为一次写 `00` 却回 `29 0D 01`、甚至连续重传电量帧、写入失败）。

EQ 的 6 个值是设备原始值（`0~20`），实际 dB = 值 − 10。

## 关于状态文档（CS）

音箱有个很好用的命令：表 1 `12 00` 会返回一整份 JSON 状态文档（`type: "CS"`），手机 App 的首页就是照它渲染的：

```json
{"type":"CS","formatVer":"BT15",
 "deviceInfo":{"model":"LinkBuds Speaker","softVer":"2190"},
 "battStatus":{"battLevel":"90","battCare":"On","chargeSupply":"1.5","fullChargeCount":"18","battCareFullChgCnt":"16"},
 "btInfo":{"codec":"S","connectQuality":"C"},
 "input":{"function":"BLUETOOTH","volume":"6"},
 "multiOp":{"stereoPair":"On"}}
```

客户端用这份文档显示电池保养（开/关）和编码；多点设备数来自表 2 的已配对设备列表。
注意 `battCare: "On"` 的那台充电停在 **90%**，不是 80%。

## 已知限制

- **EQ 预设写入只认 `0xA1`**：耳机上是 `0xA0`（手动），这台音箱会静默忽略 `0xA0`，写 `0xA1` 才生效
  （已用真机做过 `+2 dB` 写入 → 回读 → 归零验证）。
- **单控制链路**：手机 App 占用时连不上；断开后设备需要几秒才能重新接受连接，客户端已内置 5 次重试。
- **蓝牙待机（红灯）**：`0x0D` 写 `0` 开启、写 `1` 关闭（反逻辑）；回读走 `26 0D` → `27 0D <0/1>`。
  关掉蓝牙待机后，红灯只在**关机后**熄灭，开机状态下拨开关不会有可见变化；切换时音箱可能短暂断开控制链路。
- **自动播放 / 快捷访问** 的写命令同样还没验证，界面里没有做假按钮。
- 多设备「切到这里」只在单设备场景验证过接口通断，双设备实际切换未测。

## 目录结构

```
Protocol/SonyTransport.cs     传输层：组帧、转义、ACK、读线程、重连、超时
Protocol/SpeakerDevice.cs     业务命令：电量 / DSEE / EQ / 多点 / 固件
Protocol/BluetoothDevices.cs  用 bthprops.cpl 枚举已连接的蓝牙设备
ViewModels/MainViewModel.cs   状态、轮询、连接管理
Localization/Loc.cs           中/英文案表与运行时语言切换
Views/DevicePage.xaml/.cs     设备页（NavigationView 页面）
Views/SettingsPage.xaml/.cs   语言与主题设置页
AppPageProvider.cs            导航页面工厂（注入 ViewModel）
SettingsStore.cs              settings.json（上次设备、语言、主题）
ThemeService.cs               跟随系统 / 浅色 / 深色主题
MainWindow.xaml               Fluent 窗口 + NavigationView 外壳
tools/capture.ps1             截图小工具（PrintWindow）
tools/ui-test-eq.ps1          UI Automation 端到端测试
tools/make-icon.ps1           生成 Fluent 风格应用图标（Assets/app.ico + app-icon.png）
```

## 致谢

- [Plutoberth/SonyHeadphonesClient](https://github.com/Plutoberth/SonyHeadphonesClient)：最初的跨平台客户端与协议文档，破译了索尼第一代蓝牙协议；本项目的帧格式与命令号建立在其基础上。
- [mos9527/SonyHeadphonesClient](https://github.com/mos9527/SonyHeadphonesClient)：延续项目，覆盖新机型和 Sound Connect，是 v2 协议的重要参考。
- [WPF-UI](https://github.com/lepoco/wpfui)：本应用界面与主题所用的 Fluent UI 框架。

## 说明

非官方项目，与索尼无关。协议是逆向所得，仅供个人互操作使用，风险自负。

## 许可

MIT，见 [LICENSE](LICENSE)。
