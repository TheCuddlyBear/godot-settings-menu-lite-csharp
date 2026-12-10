using Godot;
using System.Collections.Generic;

[Tool]
public partial class SettingsMenuPlugin : EditorPlugin
{
    private const string AutoloadName = "SettingsManager";

    public override void _EnterTree() => RegisterProjectSettings();

    public override void _EnablePlugin()
    {
        AddAutoloadSingleton(AutoloadName, "res://addons/settings_menu/SettingsManager.cs");
        RegisterProjectSettings();
        ProjectSettings.Save();
    }

    public override void _DisablePlugin() => RemoveAutoloadSingleton(AutoloadName);

    private static void RegisterProjectSettings()
    {
        AddSetting(SettingsManager.SettingAudioBuses, SettingsManager.DefaultAudioBuses, Variant.Type.PackedStringArray);
        AddSetting(SettingsManager.SettingBuiltinFrench, true, Variant.Type.Bool);
    }

    private static void AddSetting(string settingName, Variant defaultValue, Variant.Type type)
    {
        if (!ProjectSettings.HasSetting(settingName))
            ProjectSettings.SetSetting(settingName, defaultValue);
        ProjectSettings.SetInitialValue(settingName, defaultValue);
        ProjectSettings.AddPropertyInfo(new Godot.Collections.Dictionary
        {
            ["name"] = settingName,
            ["type"] = (int)type
        });
        ProjectSettings.SetAsBasic(settingName, true);
    }
}
