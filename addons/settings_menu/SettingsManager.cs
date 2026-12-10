using Godot;
using System;
using System.Collections.Generic;

public partial class SettingsManager : Node
{
    [Signal]
    public delegate void SettingsLoadedEventHandler();

    [Signal]
    public delegate void SettingsSavedEventHandler();

    [Signal]
    public delegate void SettingsResetEventHandler();

    [Signal]
    public delegate void SettingChangedEventHandler(string section, string key, Variant value);

    public const string SettingsPath = "user://settings.cfg";
    public const int SaveFormatVersion = 1;
    public const string SectionMeta = "meta";
    public const string SectionAudio = "audio";
    public const string SectionGraphics = "graphics";
    public const string SectionControls = "controls";
    public const string SettingAudioBuses = "settings_menu/audio/buses";
    public const string SettingBuiltinFrench = "settings_menu/localization/builtin_french";
    public static readonly string[] DefaultAudioBuses = { "Master", "Music", "SFX" };

    private static readonly Vector2I[] CommonResolutions =
    {
        new(640, 360), new(800, 600), new(1024, 768), new(1152, 648),
        new(1280, 720), new(1280, 800), new(1366, 768), new(1440, 900),
        new(1600, 900), new(1680, 1050), new(1920, 1080), new(1920, 1200),
        new(2560, 1080), new(2560, 1440), new(3440, 1440), new(3840, 2160)
    };

    private readonly Dictionary<string, float> _volumes = new();
    private readonly Dictionary<string, float> _defaultVolumes = new();
    private Vector2I _resolution = new(1152, 648);
    private bool _fullscreen;
    private bool _vsync = true;
    private Vector2I _defaultResolution = new(1152, 648);
    private bool _defaultFullscreen;
    private bool _defaultVsync = true;
    private bool _dirty;

    public Godot.Collections.Dictionary BusDisplayNames { get; } = new()
    {
        ["Master"] = "Master Volume",
        ["Music"] = "Music",
        ["SFX"] = "Sound Effects"
    };

    public string[] AudioBuses { get; private set; } = Array.Empty<string>();

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        if (ProjectSettings.GetSetting(SettingBuiltinFrench, true).AsBool())
            SettingsMenuTranslations.Register();

        Variant configuredBuses = ProjectSettings.GetSetting(SettingAudioBuses, DefaultAudioBuses);
        AudioBuses = configuredBuses.AsStringArray();
        EnsureAudioBuses();
        CaptureDefaults();
        LoadSettings();
    }

    public Error SaveSettings()
    {
        var config = new ConfigFile();
        config.SetValue(SectionMeta, "version", SaveFormatVersion);
        foreach (string busName in AudioBuses)
            config.SetValue(SectionAudio, busName, GetVolume(busName));
        config.SetValue(SectionGraphics, "resolution", _resolution);
        config.SetValue(SectionGraphics, "fullscreen", _fullscreen);
        config.SetValue(SectionGraphics, "vsync", _vsync);

        Error error = config.Save(SettingsPath);
        if (error != Error.Ok)
        {
            GD.PushError($"SettingsManager: could not save {SettingsPath} (error {(int)error}).");
            return error;
        }

        _dirty = false;
        EmitSignal(SignalName.SettingsSaved);
        return Error.Ok;
    }

    public void LoadSettings()
    {
        RestoreDefaultValues();
        var config = new ConfigFile();
        Error error = config.Load(SettingsPath);
        if (error == Error.Ok)
            ReadConfig(config);
        else if (error != Error.FileNotFound)
            GD.PushWarning($"SettingsManager: {SettingsPath} is unreadable (error {(int)error}), using defaults.");

        ApplyAll();
        _dirty = false;
        EmitSignal(SignalName.SettingsLoaded);
    }

    public void ResetToDefaults()
    {
        RestoreDefaultValues();
        ApplyAll();
        _dirty = true;
        EmitSignal(SignalName.SettingsReset);
    }

    public void ApplyAll()
    {
        foreach (string busName in AudioBuses)
            ApplyVolume(busName);
        ApplyGraphics();
    }

    public bool HasUnsavedChanges() => _dirty;

    private void ReadConfig(ConfigFile config)
    {
        foreach (string busName in AudioBuses)
        {
            Variant volume = config.GetValue(SectionAudio, busName, GetVolume(busName));
            if (volume.VariantType is Variant.Type.Float or Variant.Type.Int)
                _volumes[busName] = Mathf.Clamp((float)volume.AsDouble(), 0.0f, 1.0f);
        }

        Variant resolution = config.GetValue(SectionGraphics, "resolution", _resolution);
        if (resolution.VariantType == Variant.Type.Vector2I)
        {
            Vector2I value = resolution.AsVector2I();
            if (value.X > 0 && value.Y > 0)
                _resolution = value;
        }

        Variant fullscreen = config.GetValue(SectionGraphics, "fullscreen", _fullscreen);
        if (fullscreen.VariantType == Variant.Type.Bool)
            _fullscreen = fullscreen.AsBool();
        Variant vsync = config.GetValue(SectionGraphics, "vsync", _vsync);
        if (vsync.VariantType == Variant.Type.Bool)
            _vsync = vsync.AsBool();
    }

    private void RestoreDefaultValues()
    {
        foreach (string busName in AudioBuses)
            _volumes[busName] = _defaultVolumes.GetValueOrDefault(busName, 1.0f);
        _resolution = _defaultResolution;
        _fullscreen = _defaultFullscreen;
        _vsync = _defaultVsync;
    }

    private void CaptureDefaults()
    {
        foreach (string busName in AudioBuses)
        {
            int index = AudioServer.GetBusIndex(busName);
            float linear = 1.0f;
            if (index != -1)
                linear = AudioServer.IsBusMute(index)
                    ? 0.0f
                    : Mathf.Clamp(Mathf.DbToLinear(AudioServer.GetBusVolumeDb(index)), 0.0f, 1.0f);
            _defaultVolumes[busName] = linear;
        }

        int width = (int)ProjectSettings.GetSetting("display/window/size/window_width_override", 0).AsInt32();
        int height = (int)ProjectSettings.GetSetting("display/window/size/window_height_override", 0).AsInt32();
        if (width <= 0 || height <= 0)
        {
            width = (int)ProjectSettings.GetSetting("display/window/size/viewport_width", 1152).AsInt32();
            height = (int)ProjectSettings.GetSetting("display/window/size/viewport_height", 648).AsInt32();
        }
        _defaultResolution = new Vector2I(width, height);

        int mode = (int)ProjectSettings.GetSetting("display/window/size/mode", (int)DisplayServer.WindowMode.Windowed).AsInt32();
        _defaultFullscreen = mode is (int)DisplayServer.WindowMode.Fullscreen or (int)DisplayServer.WindowMode.ExclusiveFullscreen;
        int vsyncMode = (int)ProjectSettings.GetSetting("display/window/vsync/vsync_mode", (int)DisplayServer.VSyncMode.Enabled).AsInt32();
        _defaultVsync = vsyncMode != (int)DisplayServer.VSyncMode.Disabled;
    }

    public float GetVolume(string busName) => _volumes.GetValueOrDefault(busName, 1.0f);

    public void SetVolume(string busName, float linear)
    {
        linear = Mathf.Clamp(linear, 0.0f, 1.0f);
        if (Mathf.IsEqualApprox(GetVolume(busName), linear) && _volumes.ContainsKey(busName))
            return;
        _volumes[busName] = linear;
        ApplyVolume(busName);
        MarkChanged(SectionAudio, busName, linear);
    }

    public string GetBusDisplayName(string busName)
    {
        Variant label = BusDisplayNames.GetValueOrDefault(busName, busName);
        return Tr(label.AsString());
    }

    private void ApplyVolume(string busName)
    {
        int index = AudioServer.GetBusIndex(busName);
        if (index == -1)
            return;
        float linear = GetVolume(busName);
        AudioServer.SetBusMute(index, linear <= 0.0001f);
        AudioServer.SetBusVolumeDb(index, Mathf.LinearToDb(Mathf.Max(linear, 0.0001f)));
    }

    private void EnsureAudioBuses()
    {
        foreach (string busName in AudioBuses)
        {
            if (AudioServer.GetBusIndex(busName) != -1)
                continue;
            AudioServer.AddBus();
            int index = AudioServer.BusCount - 1;
            AudioServer.SetBusName(index, busName);
            AudioServer.SetBusSend(index, "Master");
        }
    }

    public Vector2I GetResolution() => _resolution;

    public void SetResolution(Vector2I resolution)
    {
        if (resolution.X <= 0 || resolution.Y <= 0 || resolution == _resolution)
            return;
        _resolution = resolution;
        ApplyGraphics();
        MarkChanged(SectionGraphics, "resolution", resolution);
    }

    public bool IsFullscreen() => _fullscreen;

    public void SetFullscreen(bool enabled)
    {
        if (enabled == _fullscreen)
            return;
        _fullscreen = enabled;
        ApplyGraphics();
        MarkChanged(SectionGraphics, "fullscreen", enabled);
    }

    public bool IsVsyncEnabled() => _vsync;

    public void SetVsync(bool enabled)
    {
        if (enabled == _vsync)
            return;
        _vsync = enabled;
        ApplyGraphics();
        MarkChanged(SectionGraphics, "vsync", enabled);
    }

    public Vector2I[] GetAvailableResolutions()
    {
        Vector2I screenSize = Vector2I.Zero;
        if (CanManageWindow())
            screenSize = DisplayServer.ScreenGetSize(DisplayServer.WindowGetCurrentScreen());

        var result = new List<Vector2I>();
        foreach (Vector2I resolution in CommonResolutions)
        {
            if (screenSize == Vector2I.Zero || (resolution.X <= screenSize.X && resolution.Y <= screenSize.Y))
                result.Add(resolution);
        }
        if (!result.Contains(_defaultResolution))
            result.Add(_defaultResolution);
        if (!result.Contains(_resolution))
            result.Add(_resolution);
        result.Sort((a, b) =>
        {
            int areaComparison = (a.X * a.Y).CompareTo(b.X * b.Y);
            return areaComparison != 0 ? areaComparison : a.X.CompareTo(b.X);
        });
        return result.ToArray();
    }

    public void ApplyGraphics()
    {
        if (DisplayServer.GetName() == "headless")
            return;
        DisplayServer.WindowSetVsyncMode(_vsync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
        if (_fullscreen)
        {
            if (DisplayServer.WindowGetMode() != DisplayServer.WindowMode.Fullscreen)
                DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
            return;
        }
        if (DisplayServer.WindowGetMode() != DisplayServer.WindowMode.Windowed)
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        Callable.From(ApplyWindowSize).CallDeferred();
    }

    private void ApplyWindowSize()
    {
        if (_fullscreen || !CanManageWindow())
            return;
        DisplayServer.WindowSetSize(_resolution);
        int screen = DisplayServer.WindowGetCurrentScreen();
        Rect2I usable = DisplayServer.ScreenGetUsableRect(screen);
        Vector2I windowSize = DisplayServer.WindowGetSize();
        DisplayServer.WindowSetPosition(usable.Position + (usable.Size - windowSize) / 2);
    }

    private static bool CanManageWindow() =>
        DisplayServer.GetName() != "headless" && !OS.HasFeature("web") && !OS.HasFeature("mobile");

    private void MarkChanged(string section, string key, Variant value)
    {
        _dirty = true;
        EmitSignal(SignalName.SettingChanged, section, key, value);
    }
}
