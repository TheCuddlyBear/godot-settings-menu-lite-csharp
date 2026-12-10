using Godot;
using System;
using System.Collections.Generic;

public partial class SettingsMenu : Control
{
    [Signal]
    public delegate void ClosedEventHandler();

    [Export] public bool PauseGameWhileOpen { get; set; }
    [Export] public bool FreeOnClose { get; set; }
    [Export] public bool RevertUnsavedOnClose { get; set; } = true;
    [Export] public bool CloseOnCancel { get; set; } = true;

    [ExportGroup("Appearance")]
    [Export(PropertyHint.Enum, "Night,Light,Ocean,Candy,Dusk,Custom")]
    public string ColorPreset { get; set; } = "Candy";
    [Export] public Color AccentColor { get; set; } = new(0.42f, 0.52f, 1.0f);
    [Export] public Color PanelColor { get; set; } = new(0.075f, 0.085f, 0.12f);
    [Export] public Color SurfaceColor { get; set; } = new(0.12f, 0.135f, 0.185f);
    [Export] public Color TextColor { get; set; } = new(0.92f, 0.94f, 0.97f);
    [Export] public Color MutedTextColor { get; set; } = new(0.56f, 0.6f, 0.7f);
    [Export] public Color OnAccentColor { get; set; } = Colors.White;
    [Export(PropertyHint.Range, "0,32,1")] public int CornerRadius { get; set; } = 14;
    [Export] public Vector2 MaxPanelSize { get; set; } = new(1100, 760);
    [Export] public bool Animate { get; set; } = true;
    [Export] public Theme CustomTheme { get; set; }

    private ColorRect _dim;
    private MarginContainer _frame;
    private TabContainer _tabs;
    private VBoxContainer _audioList;
    private OptionButton _resolutionOption;
    private CheckButton _fullscreenCheck;
    private CheckButton _vsyncCheck;
    private Label _statusLabel;
    private Button _saveButton;
    private Button _defaultsButton;
    private Button _closeButton;
    private SettingsManager _manager;
    private readonly Dictionary<string, HSlider> _audioSliders = new();
    private readonly Dictionary<string, Label> _audioValueLabels = new();
    private Vector2I[] _resolutions = Array.Empty<Vector2I>();
    private bool _wasPaused;
    private bool _isReady;
    private Tween _tween;
    private Tween _statusTween;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _dim = GetNode<ColorRect>("%Dim");
        _frame = GetNode<MarginContainer>("%Frame");
        _tabs = GetNode<TabContainer>("%Tabs");
        _audioList = GetNode<VBoxContainer>("%AudioList");
        _resolutionOption = GetNode<OptionButton>("%ResolutionOption");
        _fullscreenCheck = GetNode<CheckButton>("%FullscreenCheck");
        _vsyncCheck = GetNode<CheckButton>("%VSyncCheck");
        _statusLabel = GetNode<Label>("%StatusLabel");
        _saveButton = GetNode<Button>("%SaveButton");
        _defaultsButton = GetNode<Button>("%DefaultsButton");
        _closeButton = GetNode<Button>("%CloseButton");

        ApplyTheme();
        _frame.AnchorLeft = 0;
        _frame.AnchorTop = 0;
        _frame.AnchorRight = 1;
        _frame.AnchorBottom = 1;
        Resized += UpdateFrameSize;
        UpdateFrameSize();
        _tabs.SetTabTitle(0, Tr("Audio"));
        _tabs.SetTabTitle(1, Tr("Graphics"));
        _saveButton.Pressed += OnSavePressed;
        _defaultsButton.Pressed += OnDefaultsPressed;
        _closeButton.Pressed += Close;
        _resolutionOption.ItemSelected += OnResolutionSelected;
        _fullscreenCheck.Toggled += OnFullscreenToggled;
        _vsyncCheck.Toggled += OnVsyncToggled;

        _manager = ResolveManager();
        BuildAudioTab();
        _manager.SettingsLoaded += RefreshAll;
        _manager.SettingsReset += RefreshAll;
        _manager.SettingChanged += OnSettingChanged;
        VisibilityChanged += OnVisibilityChanged;

        _isReady = true;
        RefreshAll();
        SetStatus("");
        if (Visible)
            OnVisibilityChanged();
    }

    public void Open() => Show();

    public void ApplyTheme()
    {
        if (CustomTheme != null)
            Theme = CustomTheme;
        else if (SettingsMenuTheme.Presets.ContainsKey(ColorPreset))
            Theme = SettingsMenuTheme.BuildPreset(ColorPreset, CornerRadius);
        else
            Theme = SettingsMenuTheme.Build(AccentColor, PanelColor, SurfaceColor, TextColor, MutedTextColor, OnAccentColor, CornerRadius);

        Color[] preset = SettingsMenuTheme.Presets.GetValueOrDefault(ColorPreset, Array.Empty<Color>());
        Color panel = preset.Length > 0 ? preset[1] : PanelColor;
        _dim.Color = Luminance(panel) > 0.5f
            ? new Color(0.12f, 0.12f, 0.22f, 0.45f)
            : new Color(panel.Darkened(0.6f), 0.72f);
    }

    public void Close()
    {
        if (_manager != null && RevertUnsavedOnClose && _manager.HasUnsavedChanges())
            _manager.LoadSettings();
        if (Animate && Visible && IsInsideTree())
        {
            KillTween();
            _tween = NewTween();
            _tween.TweenProperty(_frame, "modulate:a", 0.0, 0.14);
            _tween.TweenProperty(_frame, "scale", new Vector2(0.97f, 0.97f), 0.14);
            _tween.TweenProperty(_dim, "modulate:a", 0.0, 0.14);
            _tween.Finished += FinishClose;
        }
        else
            FinishClose();
    }

    private void FinishClose()
    {
        Hide();
        _frame.Modulate = new Color(_frame.Modulate, 1);
        _frame.Scale = Vector2.One;
        _dim.Modulate = new Color(_dim.Modulate, 1);
        EmitSignal(SignalName.Closed);
        if (FreeOnClose)
            QueueFree();
    }

    public override void _Input(InputEvent @event)
    {
        if (!Visible || !_isReady)
            return;
        if (CloseOnCancel && @event.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Close();
        }
    }

    private SettingsManager ResolveManager()
    {
        Node existing = GetNodeOrNull("/root/SettingsManager");
        if (existing is SettingsManager manager)
            return manager;
        GD.PushWarning("SettingsMenu: SettingsManager autoload not found (plugin disabled?). Creating a temporary instance.");
        manager = new SettingsManager { Name = "SettingsManager" };
        GetTree().Root.AddChild(manager);
        return manager;
    }

    private void BuildAudioTab()
    {
        foreach (Node child in _audioList.GetChildren())
            child.QueueFree();
        _audioSliders.Clear();
        _audioValueLabels.Clear();

        foreach (string busName in _manager.AudioBuses)
        {
            var card = new PanelContainer
            {
                ThemeTypeVariation = "SettingsCard",
                SizeFlagsHorizontal = SizeFlags.ExpandFill
            };
            var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            row.AddThemeConstantOverride("separation", 20);
            card.AddChild(row);

            var label = new Label
            {
                ThemeTypeVariation = "SettingsLabel",
                Text = _manager.GetBusDisplayName(busName),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsStretchRatio = 1.0f,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis
            };
            row.AddChild(label);

            var slider = new HSlider
            {
                MinValue = 0,
                MaxValue = 100,
                Step = 1,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                SizeFlagsStretchRatio = 2,
                CustomMinimumSize = new Vector2(120, 24)
            };
            slider.ValueChanged += value => OnVolumeChanged(value, busName);
            row.AddChild(slider);

            var valueLabel = new Label
            {
                ThemeTypeVariation = "SettingsValue",
                CustomMinimumSize = new Vector2(64, 0),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            row.AddChild(valueLabel);
            _audioList.AddChild(card);
            _audioSliders[busName] = slider;
            _audioValueLabels[busName] = valueLabel;
        }
    }

    private void RefreshAll()
    {
        if (!_isReady)
            return;
        RefreshAudio();
        RefreshGraphics();
    }

    private void RefreshAudio()
    {
        foreach (string busName in _audioSliders.Keys)
        {
            float percent = Mathf.Round(_manager.GetVolume(busName) * 100.0f);
            _audioSliders[busName].SetValueNoSignal(percent);
            _audioValueLabels[busName].Text = $"{(int)percent} %";
        }
    }

    private void RefreshGraphics()
    {
        _resolutions = _manager.GetAvailableResolutions();
        _resolutionOption.Clear();
        Vector2I current = _manager.GetResolution();
        for (int i = 0; i < _resolutions.Length; i++)
        {
            Vector2I resolution = _resolutions[i];
            _resolutionOption.AddItem($"{resolution.X} × {resolution.Y}", i);
            if (resolution == current)
                _resolutionOption.Select(i);
        }
        _fullscreenCheck.SetPressedNoSignal(_manager.IsFullscreen());
        _vsyncCheck.SetPressedNoSignal(_manager.IsVsyncEnabled());
        _resolutionOption.Disabled = _manager.IsFullscreen();
        _resolutionOption.TooltipText = _manager.IsFullscreen()
            ? Tr("Turn off fullscreen to choose the resolution.")
            : "";
    }

    private void OnVolumeChanged(double value, string busName)
    {
        _manager.SetVolume(busName, (float)value / 100.0f);
        _audioValueLabels[busName].Text = $"{(int)value} %";
    }

    private void OnResolutionSelected(long index)
    {
        if (index >= 0 && index < _resolutions.Length)
            _manager.SetResolution(_resolutions[index]);
    }

    private void OnFullscreenToggled(bool enabled)
    {
        _manager.SetFullscreen(enabled);
        RefreshGraphics();
    }

    private void OnVsyncToggled(bool enabled) => _manager.SetVsync(enabled);

    private void OnSavePressed()
    {
        if (_manager.SaveSettings() == Error.Ok)
            SetStatus(Tr("Settings saved."));
        else
            SetStatus(Tr("Error: could not save the settings."));
    }

    private void OnDefaultsPressed()
    {
        _manager.ResetToDefaults();
        SetStatus(Tr("Defaults restored. Click \"Save\" to keep them."));
    }

    private void OnSettingChanged(string section, string key, Variant value) => SetStatus(Tr("Unsaved changes."));

    private void OnVisibilityChanged()
    {
        if (!_isReady)
            return;
        if (Visible)
        {
            RefreshAll();
            if (PauseGameWhileOpen)
            {
                _wasPaused = GetTree().Paused;
                GetTree().Paused = true;
            }
            Callable.From(_tabs.GetTabBar().GrabFocus).CallDeferred();
            PlayOpenAnimation();
        }
        else if (PauseGameWhileOpen)
            GetTree().Paused = _wasPaused;
    }

    private void SetStatus(string text)
    {
        if (text == _statusLabel.Text)
            return;
        _statusLabel.Text = text;
        if (string.IsNullOrEmpty(text) || !Animate || !IsInsideTree())
            return;
        if (_statusTween != null && _statusTween.IsValid())
            _statusTween.Kill();
        _statusLabel.Modulate = new Color(_statusLabel.Modulate, 0);
        _statusTween = NewTween();
        _statusTween.TweenProperty(_statusLabel, "modulate:a", 1.0, 0.25);
    }

    private void UpdateFrameSize()
    {
        Vector2 target = new(Mathf.Min(Size.X * 0.92f, MaxPanelSize.X), Mathf.Min(Size.Y * 0.92f, MaxPanelSize.Y));
        Vector2 margin = new(Mathf.Max((Size.X - target.X) / 2.0f, 0), Mathf.Max((Size.Y - target.Y) / 2.0f, 0));
        _frame.OffsetLeft = margin.X;
        _frame.OffsetRight = -margin.X;
        _frame.OffsetTop = margin.Y;
        _frame.OffsetBottom = -margin.Y;
        _frame.PivotOffset = target / 2.0f;
    }

    private void PlayOpenAnimation()
    {
        if (!Animate)
            return;
        KillTween();
        _frame.PivotOffset = _frame.Size / 2.0f;
        _frame.Scale = new Vector2(0.96f, 0.96f);
        _frame.Modulate = new Color(_frame.Modulate, 0);
        _dim.Modulate = new Color(_dim.Modulate, 0);
        _tween = NewTween();
        _tween.TweenProperty(_frame, "scale", Vector2.One, 0.24);
        _tween.TweenProperty(_frame, "modulate:a", 1.0, 0.18);
        _tween.TweenProperty(_dim, "modulate:a", 1.0, 0.2);
    }

    private Tween NewTween()
    {
        Tween tween = CreateTween();
        tween.SetParallel(true);
        tween.SetPauseMode(Tween.TweenPauseMode.Process);
        tween.SetTrans(Tween.TransitionType.Cubic);
        tween.SetEase(Tween.EaseType.Out);
        return tween;
    }

    private void KillTween()
    {
        if (_tween != null && _tween.IsValid())
            _tween.Kill();
    }

    private static float Luminance(Color color) =>
        0.2126f * color.R + 0.7152f * color.G + 0.0722f * color.B;
}
