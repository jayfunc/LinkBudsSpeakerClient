using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using LinkBudsSpeaker.Localization;
using LinkBudsSpeaker.Protocol;
using Wpf.Ui.Controls;

namespace LinkBudsSpeaker.ViewModels;

public sealed class EqBand : INotifyPropertyChanged
{
    private int _value;

    public EqBand(string name, int value)
    {
        Name = name;
        _value = value;
    }

    public string Name { get; }

    public int Value
    {
        get => _value;
        set
        {
            if (_value == value) return;
            _value = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Display));
        }
    }

    public string Display => _value > 0 ? $"+{_value} dB" : $"{_value} dB";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class PairedDeviceVm
{
    public PairedDeviceVm(PairedDevice device)
    {
        Address = device.Address;
        Name = string.IsNullOrWhiteSpace(device.Name) ? device.Address : device.Name;
        Playing = device.Playing;
    }

    public string Address { get; }
    public string Name { get; }
    public bool Playing { get; }
    public string StateText => Loc.Get(Playing ? "Paired.Playing" : "Paired.Connected");
    public bool CanSwitch => !Playing;
}

public sealed class MainViewModel : INotifyPropertyChanged
{
    private const string DeviceNameHint = "linkbuds speaker";
    private const string AltDeviceNameHint = "srs-ls1";

    private readonly SpeakerDevice _device = new();
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly DispatcherTimer _pollTimer;
    private readonly StringBuilder _log = new();

    private bool _initialized;
    private bool _busy;
    private bool _showPairHint;
    private string _pairHintText = string.Empty;

    public MainViewModel()
    {
        Bands = new ObservableCollection<EqBand>
        {
            new("Clear Bass", 0),
            new("400 Hz", 0),
            new("1 kHz", 0),
            new("2.4 kHz", 0),
            new("6 kHz", 0),
            new("12 kHz", 0)
        };

        _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        _pollTimer.Tick += async (_, _) => await PollAsync();

        _device.BatteryChanged += info => PostUi(() =>
        {
            BatteryLevel = info.Level;
            ChargeStatus = info.ChargeStatus;
        });

        Loc.LanguageChanged += OnLanguageChanged;
    }

    public ObservableCollection<BluetoothDeviceInfo> Devices { get; } = new();
    public ObservableCollection<EqBand> Bands { get; }
    public ObservableCollection<PairedDeviceVm> PairedDevices { get; } = new();

    private BluetoothDeviceInfo? _selectedDevice;
    public BluetoothDeviceInfo? SelectedDevice
    {
        get => _selectedDevice;
        set { _selectedDevice = value; OnPropertyChanged(); }
    }

    private bool _isConnected;
    public bool IsConnected
    {
        get => _isConnected;
        private set
        {
            if (_isConnected == value) return;
            _isConnected = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ConnectButtonText));
            OnPropertyChanged(nameof(StatusBrush));
            OnPropertyChanged(nameof(StatusText));
        }
    }

    public string ConnectButtonText => Loc.Get(IsConnected ? "Status.Disconnect" : "Status.Connect");

    private Func<string> _status = () => Loc.Get("Status.Searching");
    public string StatusMessage => _status();

    private void SetStatus(Func<string> status)
    {
        _status = status;
        OnPropertyChanged(nameof(StatusMessage));
    }

    public Brush StatusBrush => IsConnected ? new SolidColorBrush(Color.FromRgb(0x3D, 0xD5, 0x8C)) : new SolidColorBrush(Color.FromRgb(0x8A, 0x90, 0x99));

    public string StatusText => Loc.Get(IsConnected ? "Status.Connected" : "Status.Disconnected");

    private string _deviceName = "LinkBuds Speaker";
    public string DeviceName
    {
        get => _deviceName;
        private set { _deviceName = value; OnPropertyChanged(); }
    }

    private string _deviceAddress = "—";
    public string DeviceAddress
    {
        get => _deviceAddress;
        private set { _deviceAddress = value; OnPropertyChanged(); OnPropertyChanged(nameof(DeviceAddressDisplay)); }
    }

    private bool _addressVisible = true;
    public bool AddressVisible
    {
        get => _addressVisible;
        set
        {
            if (_addressVisible == value) return;
            _addressVisible = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DeviceAddressDisplay));
            OnPropertyChanged(nameof(AddressToggleSymbol));
            OnPropertyChanged(nameof(AddressToggleText));
        }
    }

    public string DeviceAddressDisplay =>
        !_addressVisible && _deviceAddress != "—" ? "••:••:••:••:••:••" : _deviceAddress;

    public SymbolRegular AddressToggleSymbol => _addressVisible ? SymbolRegular.Eye24 : SymbolRegular.EyeOff24;

    public string AddressToggleText => Loc.Get(_addressVisible ? "Address.Hide" : "Address.Show");

    public void ToggleAddressVisibility() => AddressVisible = !AddressVisible;

    private void OnLanguageChanged()
    {
        OnUi(() =>
        {
            OnPropertyChanged(string.Empty);
            RebuildPaired();
            if (_initialized) _ = RefreshDevicesAsync();
        });
    }

    private string _firmware = "—";
    public string Firmware
    {
        get => _firmware;
        private set { _firmware = value; OnPropertyChanged(); }
    }

    private string _protocol = "Sony v2";
    public string Protocol
    {
        get => _protocol;
        private set { _protocol = value; OnPropertyChanged(); }
    }

    private int _batteryLevel = -1;
    public int BatteryLevel
    {
        get => _batteryLevel;
        private set
        {
            if (_batteryLevel == value) return;
            _batteryLevel = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(BatteryText));
            OnPropertyChanged(nameof(BatteryBrush));
            OnPropertyChanged(nameof(BatteryValue));
            OnPropertyChanged(nameof(ChargingText));
        }
    }

    public string BatteryText => BatteryLevel < 0 ? "—" : $"{BatteryLevel}%";

    public double BatteryValue => BatteryLevel < 0 ? 0 : BatteryLevel;

    public Brush BatteryBrush => BatteryLevel switch
    {
        < 0 => new SolidColorBrush(Color.FromRgb(0x5A, 0x60, 0x68)),
        <= 20 => new SolidColorBrush(Color.FromRgb(0xF2, 0x6D, 0x5F)),
        _ => new SolidColorBrush(Color.FromRgb(0x3D, 0xD5, 0x8C))
    };

    private byte _chargeStatus;
    public byte ChargeStatus
    {
        get => _chargeStatus;
        private set
        {
            if (_chargeStatus == value) return;
            _chargeStatus = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ChargingText));
        }
    }

    public string ChargingText => ChargeStatus switch
    {
        1 => Loc.Get("Charging.Charging"),
        >= 2 => BatteryLevel >= 100
            ? Loc.Get("Charging.Full")
            : BatteryCare ? Loc.Get("Charging.CareLimit") : Loc.Get("Charging.Paused"),
        _ => Loc.Get("Charging.OnBattery")
    };

    private bool _dsee;
    public bool DseeEnabled
    {
        get => _dsee;
        set
        {
            if (_dsee == value) return;
            _dsee = value;
            OnPropertyChanged();
        }
    }

    private bool _batteryCare;
    public bool BatteryCare
    {
        get => _batteryCare;
        private set
        {
            if (_batteryCare == value) return;
            _batteryCare = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(BatteryCareText));
            OnPropertyChanged(nameof(ChargingText));
        }
    }

    public string BatteryCareText => Loc.Get(BatteryCare ? "Care.On" : "Care.Off");

    private string _codecText = "—";
    public string CodecText
    {
        get => _codecText;
        private set { _codecText = value; OnPropertyChanged(); }
    }

    private bool _ledOn = true;
    public bool LedOn
    {
        get => _ledOn;
        set { if (_ledOn == value) return; _ledOn = value; OnPropertyChanged(); }
    }

    private byte? _eqPreset;
    public string EqPresetText => _eqPreset is null ? "—" : _eqPreset.Value switch
    {
        0x00 => Loc.Get("Eq.Preset.Off"),
        0x10 => Loc.Get("Eq.Preset.Bright"),
        0x11 => Loc.Get("Eq.Preset.Excited"),
        0x12 => Loc.Get("Eq.Preset.Mellow"),
        0x13 => Loc.Get("Eq.Preset.Relaxed"),
        0x14 => Loc.Get("Eq.Preset.Vocal"),
        0x15 => Loc.Get("Eq.Preset.Treble"),
        0x16 => Loc.Get("Eq.Preset.Bass"),
        0x17 => Loc.Get("Eq.Preset.Speech"),
        0xA0 => Loc.Get("Eq.Preset.Manual"),
        0xA1 => Loc.Get("Eq.Preset.Custom"),
        _ => $"0x{_eqPreset.Value:X2}"
    };

    public string EqPresetDisplay => Loc.Format("Sound.EqPreset", EqPresetText);

    private bool _sourceFree = true;
    public bool SourceFree
    {
        get => _sourceFree;
        set
        {
            if (_sourceFree == value) return;
            _sourceFree = value;
            OnPropertyChanged();
        }
    }

    private string _logText = string.Empty;
    public string LogText
    {
        get => _logText;
        private set { _logText = value; OnPropertyChanged(); }
    }

    public bool IsBusy
    {
        get => _busy;
        private set { _busy = value; OnPropertyChanged(); }
    }

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        _initialized = true;
        Log(Loc.Get("Log.Started"));
        await RefreshDevicesAsync();

        var saved = SettingsStore.Load().LastMac;
        var candidates = Devices.Where(d => Matches(d.Name)).ToList();
        var target = candidates.FirstOrDefault(d => d.Connected)
                     ?? Devices.FirstOrDefault(d => d.Connected && d.Address == saved)
                     ?? candidates.FirstOrDefault()
                     ?? Devices.FirstOrDefault();
        if (target is null)
        {
            var noDevices = Devices.Count == 0;
            SetStatus(() => Loc.Get(noDevices ? "Status.NoDeviceConnected" : "Status.SpeakerNotFound"));
            return;
        }

        SelectedDevice = target;
        await ConnectAsync();
    }

    public async Task RefreshDevicesAsync()
    {
        var previous = SelectedDevice?.Address;
        var list = await Task.Run(BluetoothDevices.GetDevices);
        Devices.Clear();
        foreach (var device in list.OrderByDescending(d => d.Connected).ThenBy(d => d.Name)) Devices.Add(device);
        Log(Loc.Format("Log.DevicesFound", Devices.Count, list.Count(d => d.Connected)));
        if (previous is not null)
            SelectedDevice = Devices.FirstOrDefault(d => d.Address == previous);
        SelectedDevice ??= Devices.FirstOrDefault(d => d.Connected && Matches(d.Name));
        SelectedDevice ??= Devices.FirstOrDefault(d => d.Connected);
        SelectedDevice ??= Devices.FirstOrDefault();
        UpdatePairHint();
    }

    private void UpdatePairHint()
    {
        var speakers = Devices.Where(d => Matches(d.Name)).ToList();
        if (speakers.Count >= 2)
        {
            var connected = speakers.Count(d => d.Connected);
            ShowPairHint = true;
            PairHintText = connected == 1
                ? Loc.Format("Pair.HintConnected", speakers.Count)
                : Loc.Format("Pair.HintNoneConnected", speakers.Count);
        }
        else
        {
            ShowPairHint = false;
            PairHintText = string.Empty;
        }
    }

    public bool ShowPairHint
    {
        get => _showPairHint;
        private set { _showPairHint = value; OnPropertyChanged(); }
    }

    public string PairHintText
    {
        get => _pairHintText;
        private set { _pairHintText = value; OnPropertyChanged(); }
    }

    public async Task ToggleConnectionAsync()
    {
        if (IsConnected) await DisconnectAsync();
        else await ConnectAsync();
    }

    public async Task ConnectAsync()
    {
        if (IsBusy) return;
        var target = SelectedDevice;
        if (target is null)
        {
            SetStatus(() => Loc.Get("Status.SelectDeviceFirst"));
            return;
        }

        if (!target.Connected)
        {
            SetStatus(() => Loc.Get("Status.SlaveNotConnected"));
            Log(Loc.Format("Log.SkipNotConnected", target.Address));
            return;
        }

        IsBusy = true;
        SetStatus(() => Loc.Get("Status.Connecting"));
        try
        {
            var (ok, error) = await Task.Run(() =>
            {
                var connected = _device.Connect(target.Address, out var err, Log);
                if (!connected) return (false, err);
                if (!_device.Init())
                {
                    _device.Disconnect();
                    return (false, Loc.Get("Status.InitNoReply"));
                }
                return (true, string.Empty);
            });

            if (!ok)
            {
                IsConnected = false;
                SetStatus(() => error);
                Log(Loc.Format("Log.ConnectFailed", error));
                return;
            }

            IsConnected = true;
            DeviceAddress = target.Address;
            DeviceName = target.Name;
            SettingsStore.Update(s => s.LastMac = target.Address);
            SetStatus(() => Loc.Get("Status.Connected"));
            Log(Loc.Format("Log.InitReply", SonyTransport.Hex(_device.InitReply)));

            await RefreshAllAsync();
            _pollTimer.Start();
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task DisconnectAsync()
    {
        _pollTimer.Stop();
        await Task.Run(_device.Disconnect);
        IsConnected = false;
        BatteryLevel = -1;
        ChargeStatus = 0;
        SetStatus(() => Loc.Get("Status.DisconnectedMsg"));
        Log(Loc.Get("Log.Disconnected"));
    }

    public async Task RefreshAllAsync()
    {
        await UseDeviceAsync(async () =>
        {
            var firmware = _device.ReadFirmware();
            if (firmware is not null) Firmware = firmware;

            var battery = _device.ReadBattery();
            if (battery is not null)
            {
                BatteryLevel = battery.Level;
                ChargeStatus = battery.ChargeStatus;
            }

            var dsee = _device.ReadDsee();
            if (dsee is not null) DseeEnabled = dsee.Value;

            var care = _device.ReadBatteryCare();
            if (care is not null) BatteryCare = care.Value;
            var led = _device.ReadIndicatorLed();
            if (led is not null) LedOn = led.Value;

            var status = _device.ReadStatus();
            if (status is not null)
            {
                BatteryCare = status.BatteryCare;
                CodecText = status.Codec switch
                {
                    "S" => "SBC",
                    "A" => "AAC",
                    "L" => "LDAC",
                    _ => status.Codec
                };
            }

            ReadEqCore();
            RefreshPairedCore();
        });
    }

    public async Task PollAsync()
    {
        if (!IsConnected || IsBusy) return;
        await UseDeviceAsync(() =>
        {
            var battery = _device.ReadBattery();
            if (battery is not null)
            {
                BatteryLevel = battery.Level;
                ChargeStatus = battery.ChargeStatus;
            }
            return Task.CompletedTask;
        });
    }

    public async Task SetDseeAsync(bool enabled)
    {
        var ok = await UseDeviceAsync(() => Task.FromResult(_device.WriteDsee(enabled)));
        if (!ok)
        {
            DseeEnabled = !enabled;
            SetStatus(() => Loc.Get("Status.DseeWriteFailed"));
            Log(Loc.Get("Log.DseeWriteFailed"));
            return;
        }
        await Task.Delay(250);
        var readBack = await UseDeviceAsync(() => Task.FromResult(_device.ReadDsee()));
        if (readBack is not null) DseeEnabled = readBack.Value;
        Log(Loc.Format("Log.Dsee", Loc.Get(enabled ? "Common.On" : "Common.Off")));
    }

    public async Task ApplyEqAsync()
    {
        var values = Bands.Select(b => b.Value).ToArray();
        var ok = await UseDeviceAsync(() => Task.FromResult(_device.WriteEq(values)));
        if (!ok)
        {
            SetStatus(() => Loc.Get("Status.EqWriteFailed"));
            Log(Loc.Get("Log.EqWriteFailed"));
            return;
        }

        await Task.Delay(250);
        var state = await UseDeviceAsync(() => Task.FromResult(_device.ReadEq()));
        if (state is not null) ApplyEqState(state);
        SetStatus(() => Loc.Get("Status.EqApplied"));
        Log(Loc.Format("Log.EqWritten", string.Join(", ", values.Select(v => (v > 0 ? "+" : "") + v))));
    }

    public async Task ResetEqAsync()
    {
        foreach (var band in Bands) band.Value = 0;
        await ApplyEqAsync();
    }

    public async Task SetBatteryCareAsync(bool care)
    {
        var ok = await UseDeviceAsync(() => Task.FromResult(_device.WriteBatteryCare(care)));
        BatteryCare = ok ? care : !care;
        SetStatus(() => ok ? Loc.Get(care ? "Status.CareOn" : "Status.CareOff") : Loc.Get("Status.CareWriteFailed"));
        Log(ok ? Loc.Format("Log.Care", Loc.Get(care ? "Common.On" : "Common.Off")) : Loc.Get("Log.CareWriteFailed"));
    }

    public async Task SetLedAsync(bool on)
    {
        var ok = await UseDeviceAsync(() => Task.FromResult(_device.WriteIndicatorLed(on)));
        LedOn = ok ? on : !on;
        SetStatus(() => ok ? Loc.Get(on ? "Status.LedOn" : "Status.LedOff") : Loc.Get("Status.LedWriteFailed"));
        Log(ok ? Loc.Format("Log.Led", Loc.Get(on ? "Common.On" : "Common.Off")) : Loc.Get("Log.LedWriteFailed"));
    }

    public void Shutdown() => _device.Dispose();

    public async Task RefreshEqAsync()
    {
        await UseDeviceAsync(() => { ReadEqCore(); return Task.CompletedTask; });
        SetStatus(() => Loc.Get("Status.EqReloaded"));
    }

    public async Task SetSourceFreeAsync(bool free)
    {
        var ok = await UseDeviceAsync(() => Task.FromResult(_device.SetSourceSwitch(free)));
        SetStatus(() => ok ? Loc.Get("Status.SourceFreeUpdated") : Loc.Get("Status.SourceFreeFailed"));
        Log(Loc.Format("Log.SourceFree", Loc.Get(free ? "Common.On" : "Common.Off")));
        SourceFree = ok ? free : !free;
    }

    public async Task SwitchPlaybackAsync(PairedDeviceVm target)
    {
        SetStatus(() => Loc.Get("Status.Switching"));
        var ok = await UseDeviceAsync(() => Task.FromResult(_device.SwitchPlayback(target.Address)));
        SetStatus(() => ok ? Loc.Format("Status.SwitchedTo", target.Name) : Loc.Get("Status.SwitchFailed"));
        Log(Loc.Format("Log.Switch", target.Name, Loc.Get(ok ? "Common.Success" : "Common.Failed")));
        if (ok)
        {
            await Task.Delay(700);
            await UseDeviceAsync(() => { RefreshPairedCore(); return Task.CompletedTask; });
        }
    }

    private void ReadEqCore()
    {
        var state = _device.ReadEq();
        if (state is not null) ApplyEqState(state);
    }

    private void ApplyEqState(EqState state)
    {
        OnUi(() => ApplyEqStateCore(state));
    }

    private void ApplyEqStateCore(EqState state)
    {
        for (var i = 0; i < Bands.Count && i < state.Bands.Length; i++)
            Bands[i].Value = Math.Clamp(state.Bands[i], -10, 10);

        _eqPreset = state.Preset;
        OnPropertyChanged(nameof(EqPresetText));
        OnPropertyChanged(nameof(EqPresetDisplay));
    }

    private List<PairedDevice> _pairedCache = new();

    private void RefreshPairedCore()
    {
        var list = _device.ReadPairedDevices();
        var source = _device.ReadSourceSwitch();
        _pairedCache = list;
        OnUi(() => ApplyPairedCore(list, source));
    }

    private void ApplyPairedCore(List<PairedDevice> list, bool? source)
    {
        PairedDevices.Clear();
        foreach (var device in list) PairedDevices.Add(new PairedDeviceVm(device));
        OnPropertyChanged(nameof(PairedCountText));
        if (source is not null) SourceFree = source.Value;
    }

    private void RebuildPaired() => OnUi(() => ApplyPairedCore(_pairedCache, null));


    public string PairedCountText => PairedDevices.Count switch
    {
        0 => Loc.Get("Multi.CountNone"),
        1 => Loc.Get("Multi.CountOne"),
        var count => Loc.Format("Multi.Count", count)
    };

    private async Task<T> UseDeviceAsync<T>(Func<Task<T>> action)
    {
        if (!IsConnected)
        {
            return default!;
        }

        await _gate.WaitAsync();
        try
        {
            return await Task.Run(action);
        }
        catch (SonyDisconnectedException ex)
        {
            HandleDisconnect(ex.Message);
            return default!;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task UseDeviceAsync(Func<Task> action)
    {
        await UseDeviceAsync<object?>(async () => { await action(); return null; });
    }

    private void HandleDisconnect(string reason)
    {
        _pollTimer.Stop();
        _device.Disconnect();
        IsConnected = false;
        BatteryLevel = -1;
        ChargeStatus = 0;
        SetStatus(() => Loc.Format("Status.LinkLost", reason));
        Log(Loc.Format("Log.LinkLost", reason));
    }

    private static bool Matches(string name)
    {
        var lower = name.ToLowerInvariant();
        return lower.Contains(DeviceNameHint) || lower.Contains(AltDeviceNameHint);
    }

    private static void OnUi(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess()) action();
        else dispatcher.Invoke(action);
    }

    private static void PostUi(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess()) action();
        else dispatcher.BeginInvoke(action);
    }

    public void Log(string message)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        if (Application.Current?.Dispatcher is { } dispatcher && !dispatcher.CheckAccess())
        {
            dispatcher.BeginInvoke(() => AppendLog(line));
            return;
        }
        AppendLog(line);
    }

    private void AppendLog(string line)
    {
        _log.AppendLine(line);
        var text = _log.ToString();
        if (text.Length > 12000) text = text[^12000..];
        LogText = text;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
