using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Markup;

namespace LinkBudsSpeaker.Localization;

/// <summary>Runtime bilingual strings. XAML uses <c>{loc:Tr Key}</c>; code uses Get/Format.</summary>
public static class Loc
{
    public const string Chinese = "zh-CN";
    public const string English = "en-US";

    private static bool _chinese = true;

    public static event Action? LanguageChanged;

    public static bool IsChinese => _chinese;
    public static string LanguageName => _chinese ? Chinese : English;
    public static LocProxy Proxy { get; } = new();

    public static void Apply(string? name)
    {
        _chinese = !(name?.StartsWith("en", StringComparison.OrdinalIgnoreCase) ?? false);
        Proxy.RaiseChanged();
        LanguageChanged?.Invoke();
    }

    public static string Get(string key) => (_chinese ? Zh : En).TryGetValue(key, out var text) ? text : key;

    public static string Format(string key, params object?[] args) => string.Format(Get(key), args);

    private static readonly Dictionary<string, string> Zh = new()
    {
        ["Header.Firmware"] = "  ·  固件 ",
        ["Header.Refresh"] = "刷新",
        ["Header.Device"] = "设备",
        ["Header.RefreshDevices"] = "刷新设备列表",
        ["Pair.Title"] = "立体声配对",
        ["Pair.HintConnected"] = "检测到 {0} 台 LinkBuds Speaker（Stereo Pair）。Windows 只保留一条控制链路，从机由主音箱转发，客户端只能控制已连接的那台。",
        ["Pair.HintNoneConnected"] = "检测到 {0} 台 LinkBuds Speaker，但当前都没有和电脑建立连接。",
        ["Battery.Title"] = "电量",
        ["Battery.Care"] = "电池保养",
        ["Battery.Codec"] = "编码",
        ["Battery.PairedCount"] = "多点设备",
        ["Battery.Firmware"] = "固件",
        ["Power.Title"] = "电源与指示灯",
        ["Power.Care"] = "电池保养",
        ["Power.CareHint"] = "开启后充到 90% 即停，电量也按 90% 封顶显示",
        ["Power.Led"] = "待机指示灯",
        ["Power.LedHint"] = "关闭蓝牙待机，关机后不再亮红灯（开机时无变化）",
        ["Multi.Title"] = "多点连接",
        ["Multi.Hint"] = "这里列出与音箱配对过的主机，可把播放切到另一台。",
        ["Multi.SwitchHere"] = "切到这里",
        ["Multi.SourceFree"] = "允许其它设备抢占播放",
        ["Multi.SourceFreeHint"] = "关闭后播放会固定在当前设备",
        ["Sound.DseeHint"] = "为压缩音源做升频补偿",
        ["Sound.Eq"] = "均衡器",
        ["Sound.EqPreset"] = "当前预设：{0}",
        ["Action.Reread"] = "重新读取",
        ["Action.ResetEq"] = "全部归零",
        ["Action.Apply"] = "应用",
        ["Log.Title"] = "日志",
        ["Footer.Info"] = "非官方客户端 · SRS-LS1 · Sony v2",
        ["Status.Searching"] = "正在查找音箱…",
        ["Status.Connecting"] = "正在连接…",
        ["Status.Connected"] = "已连接",
        ["Status.Disconnected"] = "未连接",
        ["Status.Connect"] = "连接",
        ["Status.Disconnect"] = "断开",
        ["Status.ConnectFailed"] = "连接失败: {0}",
        ["Status.DisconnectedMsg"] = "已断开",
        ["Status.LinkLost"] = "连接已断开：{0}",
        ["Status.SelectDeviceFirst"] = "请先选择一个设备",
        ["Status.NoDeviceConnected"] = "未发现已连接的蓝牙设备，请先在系统设置里连接 LinkBuds Speaker",
        ["Status.SpeakerNotFound"] = "未找到 LinkBuds Speaker，请从下拉列表选择设备后点“连接”",
        ["Status.SlaveNotConnected"] = "这台音箱没有和电脑建立连接：Stereo Pair 下从机由主音箱转发，PC 无法单独控制它",
        ["Status.InitNoReply"] = "INIT 握手无应答（设备可能被手机占用）",
        ["Status.Switching"] = "正在切换播放设备…",
        ["Status.SwitchedTo"] = "已切换到 {0}",
        ["Status.SwitchFailed"] = "切换失败（设备可能拒绝或超时）",
        ["Status.SourceFreeUpdated"] = "已更新播放抢占设置",
        ["Status.SourceFreeFailed"] = "播放抢占设置写入失败",
        ["Status.EqReloaded"] = "已重新读取均衡器",
        ["Status.EqApplied"] = "均衡器已应用",
        ["Status.EqWriteFailed"] = "EQ 写入失败",
        ["Status.DseeWriteFailed"] = "DSEE 写入失败",
        ["Status.CareOn"] = "电池保养已开启（限充 90%）",
        ["Status.CareOff"] = "电池保养已关闭（充到 100%）",
        ["Status.CareWriteFailed"] = "电池保养写入失败",
        ["Status.LedOn"] = "待机指示灯已开启",
        ["Status.LedOff"] = "待机指示灯已关闭",
        ["Status.LedWriteFailed"] = "待机指示灯写入失败",
        ["Address.Hide"] = "隐藏蓝牙地址",
        ["Address.Show"] = "显示蓝牙地址",
        ["Charging.Charging"] = "正在充电",
        ["Charging.Full"] = "已充满",
        ["Charging.CareLimit"] = "已到保养上限（90%）",
        ["Charging.Paused"] = "充电已暂停",
        ["Charging.OnBattery"] = "使用电池",
        ["Care.On"] = "开启 · 限充 90%",
        ["Care.Off"] = "关闭",
        ["Eq.Preset.Off"] = "关闭",
        ["Eq.Preset.Bright"] = "明亮",
        ["Eq.Preset.Excited"] = "激昂",
        ["Eq.Preset.Mellow"] = "醇厚",
        ["Eq.Preset.Relaxed"] = "放松",
        ["Eq.Preset.Vocal"] = "人声",
        ["Eq.Preset.Treble"] = "高音增强",
        ["Eq.Preset.Bass"] = "低音增强",
        ["Eq.Preset.Speech"] = "语音",
        ["Eq.Preset.Manual"] = "手动",
        ["Eq.Preset.Custom"] = "自定义",
        ["Paired.Playing"] = "播放中",
        ["Paired.Connected"] = "已连接",
        ["Multi.CountNone"] = "无",
        ["Multi.CountOne"] = "1 台",
        ["Multi.Count"] = "{0} 台",
        ["Common.On"] = "开",
        ["Common.Off"] = "关",
        ["Common.Success"] = "成功",
        ["Common.Failed"] = "失败",
        ["Common.NoReply"] = "<无应答>",
        ["Log.Started"] = "Sony LinkBuds Speaker 客户端启动",
        ["Log.DevicesFound"] = "发现 {0} 台蓝牙设备（{1} 台已连接）",
        ["Log.SkipNotConnected"] = "跳过连接 {0}：设备未连接",
        ["Log.Connected"] = "已连接",
        ["Log.ConnectFailed"] = "连接失败: {0}",
        ["Log.InitReply"] = "INIT 应答: {0}",
        ["Log.Disconnected"] = "已断开控制连接",
        ["Log.LinkLost"] = "连接断开: {0}",
        ["Log.DseeWriteFailed"] = "DSEE 写入失败",
        ["Log.Dsee"] = "DSEE → {0}",
        ["Log.EqWriteFailed"] = "EQ 写入失败",
        ["Log.EqWritten"] = "EQ 已写入: {0}",
        ["Log.CareWriteFailed"] = "电池保养写入失败",
        ["Log.Care"] = "电池保养 → {0}",
        ["Log.LedWriteFailed"] = "待机指示灯写入失败",
        ["Log.Led"] = "待机指示灯 → {0}",
        ["Log.SourceFree"] = "允许抢占播放 → {0}",
        ["Log.Switch"] = "切换播放 → {0}: {1}",
        ["Transport.SocketFailed"] = "socket() 失败: {0}",
        ["Transport.Refused"] = "音箱拒绝连接（WSAEHOSTDOWN 10064）：可能被手机上的 Sound Connect 占用，或刚断开需要等几秒",
        ["Transport.NotFound"] = "找不到服务（WSAEADDRNOTAVAIL 10049）：音箱可能未开机或未连接",
        ["Transport.Timeout"] = "连接超时（10060）",
        ["Transport.ConnectFailed"] = "connect 失败: {0}",
        ["Transport.AttemptConnected"] = "已连接（第 {0} 次尝试）",
        ["Transport.AttemptFailed"] = "第 {0} 次连接失败: {1}",
        ["Transport.NotConnected"] = "尚未连接",
        ["Transport.Disconnected"] = "已断开",
        ["Transport.LinkClosed"] = "音箱断开了控制连接",
        ["Transport.ReceiveFailed"] = "接收失败: {0}",
        ["Transport.SendFailed"] = "发送失败: {0}",
        ["Crash.Message"] = "程序遇到了一个未处理的错误：\n\n{0}\n\n详情已写入 %AppData%\\LinkBudsSpeaker\\crash.log",
        ["Settings.Title"] = "设置",
        ["Settings.Open"] = "设置",
        ["Settings.Language"] = "语言",
        ["Settings.Theme"] = "主题",
        ["Settings.ThemeSystem"] = "跟随系统",
        ["Settings.ThemeLight"] = "浅色",
        ["Settings.ThemeDark"] = "深色",
        ["Settings.Hint"] = "修改后立即生效。",
        ["Nav.Device"] = "设备",
        ["Nav.Settings"] = "设置",
    };

    private static readonly Dictionary<string, string> En = new()
    {
        ["Header.Firmware"] = "  ·  Firmware ",
        ["Header.Refresh"] = "Refresh",
        ["Header.Device"] = "Device",
        ["Header.RefreshDevices"] = "Refresh devices",
        ["Pair.Title"] = "Stereo Pair",
        ["Pair.HintConnected"] = "{0} LinkBuds Speakers detected (Stereo Pair). Windows keeps a single control link; the slave is relayed by the master, so only the connected unit can be controlled.",
        ["Pair.HintNoneConnected"] = "{0} LinkBuds Speakers detected, but none is connected to this PC.",
        ["Battery.Title"] = "Battery",
        ["Battery.Care"] = "Battery care",
        ["Battery.Codec"] = "Codec",
        ["Battery.PairedCount"] = "Multipoint",
        ["Battery.Firmware"] = "Firmware",
        ["Power.Title"] = "Power & indicator",
        ["Power.Care"] = "Battery care",
        ["Power.CareHint"] = "Stops charging at 90%; the reported level is capped at 90% too",
        ["Power.Led"] = "Standby lamp",
        ["Power.LedHint"] = "Turns off the red standby lamp after power-off (no change while powered on)",
        ["Multi.Title"] = "Multipoint",
        ["Multi.Hint"] = "Hosts paired with the speaker; move playback to another one here.",
        ["Multi.SwitchHere"] = "Play here",
        ["Multi.SourceFree"] = "Allow other devices to take over playback",
        ["Multi.SourceFreeHint"] = "When off, playback stays on the current device",
        ["Sound.DseeHint"] = "Upscaling compensation for compressed sources",
        ["Sound.Eq"] = "Equalizer",
        ["Sound.EqPreset"] = "Preset: {0}",
        ["Action.Reread"] = "Reload",
        ["Action.ResetEq"] = "Reset",
        ["Action.Apply"] = "Apply",
        ["Log.Title"] = "Log",
        ["Footer.Info"] = "Unofficial client · SRS-LS1 · Sony v2",
        ["Status.Searching"] = "Looking for the speaker…",
        ["Status.Connecting"] = "Connecting…",
        ["Status.Connected"] = "Connected",
        ["Status.Disconnected"] = "Not connected",
        ["Status.Connect"] = "Connect",
        ["Status.Disconnect"] = "Disconnect",
        ["Status.ConnectFailed"] = "Connection failed: {0}",
        ["Status.DisconnectedMsg"] = "Disconnected",
        ["Status.LinkLost"] = "Link lost: {0}",
        ["Status.SelectDeviceFirst"] = "Select a device first",
        ["Status.NoDeviceConnected"] = "No connected Bluetooth device found. Connect the LinkBuds Speaker in Windows Settings first.",
        ["Status.SpeakerNotFound"] = "LinkBuds Speaker not found. Pick a device from the list and click Connect.",
        ["Status.SlaveNotConnected"] = "This speaker is not connected to the PC: in a Stereo Pair the slave is relayed by the master, so it cannot be controlled separately.",
        ["Status.InitNoReply"] = "INIT handshake got no reply (the phone may be holding the link)",
        ["Status.Switching"] = "Switching playback device…",
        ["Status.SwitchedTo"] = "Switched to {0}",
        ["Status.SwitchFailed"] = "Switch failed (the device may reject it or time out)",
        ["Status.SourceFreeUpdated"] = "Playback takeover setting updated",
        ["Status.SourceFreeFailed"] = "Failed to write playback takeover setting",
        ["Status.EqReloaded"] = "Equalizer reloaded",
        ["Status.EqApplied"] = "Equalizer applied",
        ["Status.EqWriteFailed"] = "EQ write failed",
        ["Status.DseeWriteFailed"] = "DSEE write failed",
        ["Status.CareOn"] = "Battery care on (charging stops at 90%)",
        ["Status.CareOff"] = "Battery care off (charges to 100%)",
        ["Status.CareWriteFailed"] = "Failed to write battery care",
        ["Status.LedOn"] = "Standby lamp on",
        ["Status.LedOff"] = "Standby lamp off",
        ["Status.LedWriteFailed"] = "Failed to write standby lamp",
        ["Address.Hide"] = "Hide Bluetooth address",
        ["Address.Show"] = "Show Bluetooth address",
        ["Charging.Charging"] = "Charging",
        ["Charging.Full"] = "Fully charged",
        ["Charging.CareLimit"] = "Care limit reached (90%)",
        ["Charging.Paused"] = "Charging paused",
        ["Charging.OnBattery"] = "On battery",
        ["Care.On"] = "On · limit 90%",
        ["Care.Off"] = "Off",
        ["Eq.Preset.Off"] = "Off",
        ["Eq.Preset.Bright"] = "Bright",
        ["Eq.Preset.Excited"] = "Excited",
        ["Eq.Preset.Mellow"] = "Mellow",
        ["Eq.Preset.Relaxed"] = "Relaxed",
        ["Eq.Preset.Vocal"] = "Vocal",
        ["Eq.Preset.Treble"] = "Treble Boost",
        ["Eq.Preset.Bass"] = "Bass Boost",
        ["Eq.Preset.Speech"] = "Speech",
        ["Eq.Preset.Manual"] = "Manual",
        ["Eq.Preset.Custom"] = "Custom",
        ["Paired.Playing"] = "Playing",
        ["Paired.Connected"] = "Connected",
        ["Multi.CountNone"] = "None",
        ["Multi.CountOne"] = "1 device",
        ["Multi.Count"] = "{0} devices",
        ["Common.On"] = "On",
        ["Common.Off"] = "Off",
        ["Common.Success"] = "Success",
        ["Common.Failed"] = "Failed",
        ["Common.NoReply"] = "<no reply>",
        ["Log.Started"] = "Sony LinkBuds Speaker client started",
        ["Log.DevicesFound"] = "{0} Bluetooth devices found ({1} connected)",
        ["Log.SkipNotConnected"] = "Skipping {0}: device not connected",
        ["Log.Connected"] = "Connected",
        ["Log.ConnectFailed"] = "Connection failed: {0}",
        ["Log.InitReply"] = "INIT reply: {0}",
        ["Log.Disconnected"] = "Control link closed",
        ["Log.LinkLost"] = "Link lost: {0}",
        ["Log.DseeWriteFailed"] = "DSEE write failed",
        ["Log.Dsee"] = "DSEE → {0}",
        ["Log.EqWriteFailed"] = "EQ write failed",
        ["Log.EqWritten"] = "EQ written: {0}",
        ["Log.CareWriteFailed"] = "Battery care write failed",
        ["Log.Care"] = "Battery care → {0}",
        ["Log.LedWriteFailed"] = "Standby lamp write failed",
        ["Log.Led"] = "Standby lamp → {0}",
        ["Log.SourceFree"] = "Allow playback takeover → {0}",
        ["Log.Switch"] = "Playback switch → {0}: {1}",
        ["Transport.SocketFailed"] = "socket() failed: {0}",
        ["Transport.Refused"] = "Speaker refused the connection (WSAEHOSTDOWN 10064): possibly held by Sound Connect on your phone, or wait a few seconds right after a disconnect",
        ["Transport.NotFound"] = "Service not found (WSAEADDRNOTAVAIL 10049): the speaker may be off or not connected",
        ["Transport.Timeout"] = "Connection timed out (10060)",
        ["Transport.ConnectFailed"] = "connect failed: {0}",
        ["Transport.AttemptConnected"] = "Connected (attempt {0})",
        ["Transport.AttemptFailed"] = "Connect attempt {0} failed: {1}",
        ["Transport.NotConnected"] = "Not connected yet",
        ["Transport.Disconnected"] = "Disconnected",
        ["Transport.LinkClosed"] = "The speaker closed the control link",
        ["Transport.ReceiveFailed"] = "Receive failed: {0}",
        ["Transport.SendFailed"] = "Send failed: {0}",
        ["Crash.Message"] = "An unhandled error occurred:\n\n{0}\n\nDetails were written to %AppData%\\LinkBudsSpeaker\\crash.log",
        ["Settings.Title"] = "Settings",
        ["Settings.Open"] = "Settings",
        ["Settings.Language"] = "Language",
        ["Settings.Theme"] = "Theme",
        ["Settings.ThemeSystem"] = "Follow system",
        ["Settings.ThemeLight"] = "Light",
        ["Settings.ThemeDark"] = "Dark",
        ["Settings.Hint"] = "Changes apply immediately.",
        ["Nav.Device"] = "Device",
        ["Nav.Settings"] = "Settings",
    };
}

/// <summary>Binding source for <c>{loc:Tr Key}</c>: indexer re-evaluates on language change.</summary>
public sealed class LocProxy : INotifyPropertyChanged
{
    private const string IndexerName = "Item[]";

    public string this[string key] => Loc.Get(key);

    public event PropertyChangedEventHandler? PropertyChanged;

    public void RaiseChanged() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(IndexerName));
}

[MarkupExtensionReturnType(typeof(string))]
public sealed class TrExtension : MarkupExtension
{
    public TrExtension() { }

    public TrExtension(string key) => Key = key;

    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider)
        => new Binding($"[{Key}]") { Source = Loc.Proxy, Mode = BindingMode.OneWay }.ProvideValue(serviceProvider);
}
