using Godot;
using System;

public partial class Demo : Control
{
    private const float Speed = 380.0f;
    private const int MixRate = 22050;
    private static readonly Color[] PlayerColors =
    {
        new(0.35f, 0.65f, 1.0f),
        new(1.0f, 0.55f, 0.35f),
        new(0.5f, 0.9f, 0.5f),
        new(0.95f, 0.8f, 0.3f),
        new(0.85f, 0.5f, 1.0f)
    };

    private Control _playArea;
    private ColorRect _player;
    private Button _settingsButton;
    private AudioStreamPlayer _music;
    private AudioStreamPlayer _sfx;
    private SettingsMenu _menu;
    private SettingsManager _manager;
    private int _colorIndex;

    public override void _Ready()
    {
        _playArea = GetNode<Control>("%PlayArea");
        _player = GetNode<ColorRect>("%Player");
        _settingsButton = GetNode<Button>("%SettingsButton");
        _music = GetNode<AudioStreamPlayer>("%Music");
        _sfx = GetNode<AudioStreamPlayer>("%Sfx");

        RegisterDemoActions();
        _music.Stream = MakeMusic();
        _music.Bus = "Music";
        _music.Play();
        _sfx.Stream = MakeBlip();
        _sfx.Bus = "SFX";

        _menu = GD.Load<PackedScene>("res://addons/settings_menu/SettingsMenu.tscn").Instantiate<SettingsMenu>();
        _menu.PauseGameWhileOpen = true;
        _menu.Hide();
        AddChild(_menu);
        _menu.Closed += OnMenuClosed;
        _settingsButton.Pressed += OpenSettings;

        _manager = GetNodeOrNull<SettingsManager>("/root/SettingsManager");
        if (_manager != null)
            _manager.SettingChanged += OnSettingChanged;
        _player.Color = PlayerColors[0];
        Callable.From(CenterPlayer).CallDeferred();
    }

    public override void _Process(double delta)
    {
        Vector2 direction = Input.GetVector("demo_left", "demo_right", "demo_up", "demo_down");
        if (direction == Vector2.Zero)
            return;
        Vector2 maxPosition = _playArea.Size - _player.Size;
        _player.Position = (_player.Position + direction * Speed * (float)delta).Clamp(Vector2.Zero, maxPosition);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("demo_jump"))
            Jump();
        else if (@event.IsActionPressed("ui_cancel") && !_menu.Visible)
        {
            GetViewport().SetInputAsHandled();
            OpenSettings();
        }
    }

    public void OpenSettings() => _menu.Open();

    private void Jump()
    {
        _colorIndex = (_colorIndex + 1) % PlayerColors.Length;
        _player.Color = PlayerColors[_colorIndex];
        _player.PivotOffset = _player.Size / 2.0f;
        Tween tween = CreateTween();
        tween.TweenProperty(_player, "scale", new Vector2(1.35f, 1.35f), 0.08);
        tween.TweenProperty(_player, "scale", Vector2.One, 0.14);
        _sfx.Play();
    }

    private void CenterPlayer() => _player.Position = (_playArea.Size - _player.Size) / 2.0f;

    private void OnMenuClosed() => _settingsButton.GrabFocus();

    private void OnSettingChanged(string section, string key, Variant value)
    {
        if (section == "audio" && key == "SFX" && !_sfx.Playing)
            _sfx.Play();
    }

    private static void RegisterDemoActions()
    {
        AddDemoAction("demo_left", Key.Left, JoyAxis.LeftX, -1.0f);
        AddDemoAction("demo_right", Key.Right, JoyAxis.LeftX, 1.0f);
        AddDemoAction("demo_up", Key.Up, JoyAxis.LeftY, -1.0f);
        AddDemoAction("demo_down", Key.Down, JoyAxis.LeftY, 1.0f);
        if (!InputMap.HasAction("demo_jump"))
        {
            InputMap.AddAction("demo_jump");
            var keyEvent = new InputEventKey { PhysicalKeycode = Key.Space };
            InputMap.ActionAddEvent("demo_jump", keyEvent);
            var button = new InputEventJoypadButton { Device = -1, ButtonIndex = JoyButton.A };
            InputMap.ActionAddEvent("demo_jump", button);
        }
    }

    private static void AddDemoAction(string action, Key key, JoyAxis axis, float axisValue)
    {
        if (InputMap.HasAction(action))
            return;
        InputMap.AddAction(action);
        InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
        var motion = new InputEventJoypadMotion { Device = -1, Axis = axis, AxisValue = axisValue };
        InputMap.ActionAddEvent(action, motion);
    }

    private static AudioStreamWav MakeMusic()
    {
        float[] notes = { 261.63f, 329.63f, 392.0f, 523.25f, 392.0f, 329.63f, 293.66f, 349.23f };
        float[] bass = { 130.81f, 130.81f, 130.81f, 130.81f, 98.0f, 98.0f, 110.0f, 110.0f };
        const float noteLength = 0.22f;
        int samplesPerNote = (int)(MixRate * noteLength);
        byte[] data = new byte[notes.Length * samplesPerNote * 2];
        for (int n = 0; n < notes.Length; n++)
        for (int i = 0; i < samplesPerNote; i++)
        {
            float t = (float)i / MixRate;
            float envelope = MathF.Min(1.0f, t * 80.0f) * MathF.Min(1.0f, (noteLength - t) * 30.0f);
            float value = (MathF.Sin(Mathf.Tau * notes[n] * t) * 0.22f + MathF.Sin(Mathf.Tau * bass[n] * t) * 0.12f) * envelope;
            WriteSample(data, (n * samplesPerNote + i) * 2, Mathf.Clamp(value, -1.0f, 1.0f));
        }
        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = MixRate,
            Stereo = false,
            Data = data,
            LoopMode = AudioStreamWav.LoopModeEnum.Forward,
            LoopEnd = notes.Length * samplesPerNote
        };
    }

    private static AudioStreamWav MakeBlip()
    {
        const float length = 0.12f;
        int count = (int)(MixRate * length);
        byte[] data = new byte[count * 2];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / MixRate;
            float frequency = Mathf.Lerp(660.0f, 1320.0f, t / length);
            float value = MathF.Sin(Mathf.Tau * frequency * t) * 0.4f * (1.0f - t / length);
            WriteSample(data, i * 2, value);
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = MixRate, Data = data };
    }

    private static void WriteSample(byte[] data, int offset, float value)
    {
        short sample = (short)(value * 32767.0f);
        data[offset] = (byte)(sample & 0xff);
        data[offset + 1] = (byte)((sample >> 8) & 0xff);
    }
}
