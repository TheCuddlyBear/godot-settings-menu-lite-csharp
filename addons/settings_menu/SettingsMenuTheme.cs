using Godot;
using System.Collections.Generic;

public static class SettingsMenuTheme
{
    public static readonly Dictionary<string, Color[]> Presets = new()
    {
        ["Night"] = new[] { new Color(0.42f, 0.52f, 1.0f), new Color(0.075f, 0.085f, 0.12f), new Color(0.12f, 0.135f, 0.185f), new Color(0.92f, 0.94f, 0.97f), new Color(0.56f, 0.6f, 0.7f), Colors.White },
        ["Light"] = new[] { new Color(0.33f, 0.4f, 0.98f), new Color(0.955f, 0.962f, 0.985f), Colors.White, new Color(0.12f, 0.14f, 0.22f), new Color(0.42f, 0.45f, 0.55f), Colors.White },
        ["Ocean"] = new[] { new Color(0.28f, 0.86f, 0.76f), new Color(0.1f, 0.26f, 0.4f), new Color(0.15f, 0.33f, 0.49f), new Color(0.95f, 0.98f, 1.0f), new Color(0.66f, 0.8f, 0.88f), new Color(0.04f, 0.18f, 0.2f) },
        ["Candy"] = new[] { new Color(1.0f, 0.4f, 0.6f), new Color(0.97f, 0.94f, 1.0f), Colors.White, new Color(0.2f, 0.15f, 0.3f), new Color(0.5f, 0.44f, 0.6f), Colors.White },
        ["Dusk"] = new[] { new Color(1.0f, 0.56f, 0.34f), new Color(0.18f, 0.13f, 0.26f), new Color(0.26f, 0.19f, 0.36f), new Color(1.0f, 0.96f, 0.92f), new Color(0.8f, 0.7f, 0.85f), new Color(0.2f, 0.08f, 0.04f) }
    };

    public static Theme BuildPreset(string presetName, int radius)
    {
        Color[] colors = Presets.GetValueOrDefault(presetName, Presets["Night"]);
        return Build(colors[0], colors[1], colors[2], colors[3], colors[4], colors[5], radius);
    }

    public static Theme Build(Color accent, Color panel, Color surface, Color text, Color muted, Color onAccent, int radius)
    {
        var theme = new Theme { DefaultFontSize = 17 };
        var bold = new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 0.6f };
        int smallRadius = Mathf.Max(radius - 6, 4);
        bool light = Luminance(panel) > 0.5f;
        Color raised = Shift(surface, light, 0.06f);
        Color border = new(text, light ? 0.1f : 0.07f);
        Color accentText = light ? accent.Darkened(0.2f) : accent.Lightened(0.3f);
        Color shadow = light ? new Color(0.1f, 0.1f, 0.25f, 0.14f) : new Color(0, 0, 0, 0.45f);

        theme.SetTypeVariation("SettingsPanel", "PanelContainer");
        var panelBox = Box(panel, radius + 4, 32, 28);
        panelBox.BorderColor = border;
        panelBox.SetBorderWidthAll(1);
        panelBox.ShadowColor = shadow;
        panelBox.ShadowSize = 32;
        panelBox.ShadowOffset = new Vector2(0, 10);
        theme.SetStylebox("panel", "SettingsPanel", panelBox);

        theme.SetTypeVariation("SettingsCard", "PanelContainer");
        var card = Box(surface, radius, 20, 14);
        card.BorderColor = border;
        card.SetBorderWidthAll(1);
        theme.SetStylebox("panel", "SettingsCard", card);

        theme.SetColor("font_color", "Label", text);
        LabelVariation(theme, "SettingsTitle", text, 30, bold);
        LabelVariation(theme, "SettingsSubtitle", muted, 15, null);
        LabelVariation(theme, "SettingsLabel", text, 17, bold);
        LabelVariation(theme, "SettingsHint", muted, 14, null);
        LabelVariation(theme, "SettingsValue", accentText, 16, bold);
        LabelVariation(theme, "SettingsStatus", accentText, 15, null);
        LabelVariation(theme, "SettingsColumnHeader", muted, 13, bold);

        var tabPanel = new StyleBoxEmpty { ContentMarginTop = 18 };
        theme.SetStylebox("panel", "TabContainer", tabPanel);
        var tabBackground = Box(surface, radius, 5, 5);
        tabBackground.BorderColor = border;
        tabBackground.SetBorderWidthAll(1);
        theme.SetStylebox("tabbar_background", "TabContainer", tabBackground);
        theme.SetStylebox("tab_selected", "TabContainer", Box(accent, smallRadius, 22, 9));
        theme.SetStylebox("tab_unselected", "TabContainer", Box(new Color(0, 0, 0, 0), smallRadius, 22, 9));
        theme.SetStylebox("tab_hovered", "TabContainer", Box(new Color(text, 0.07f), smallRadius, 22, 9));
        theme.SetStylebox("tab_disabled", "TabContainer", Box(new Color(0, 0, 0, 0), smallRadius, 22, 9));
        theme.SetStylebox("tab_focus", "TabContainer", FocusRing(accent, smallRadius));
        theme.SetColor("font_selected_color", "TabContainer", onAccent);
        theme.SetColor("font_unselected_color", "TabContainer", muted);
        theme.SetColor("font_hovered_color", "TabContainer", text);
        theme.SetFont("font", "TabContainer", bold);
        theme.SetFontSize("font_size", "TabContainer", 16);
        theme.SetConstant("side_margin", "TabContainer", 0);

        ButtonStyles(theme, "Button", raised, border, smallRadius, accent, light);
        theme.SetColor("font_color", "Button", text);
        theme.SetColor("font_hover_color", "Button", text);
        theme.SetColor("font_pressed_color", "Button", text);
        theme.SetColor("font_focus_color", "Button", text);
        theme.SetColor("font_disabled_color", "Button", new Color(muted, 0.5f));
        theme.SetTypeVariation("PrimaryButton", "Button");
        ButtonStyles(theme, "PrimaryButton", accent, new Color(0, 0, 0, 0), smallRadius, accent, false);
        theme.SetFont("font", "PrimaryButton", bold);
        foreach (string colorName in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
            theme.SetColor(colorName, "PrimaryButton", onAccent);

        theme.SetTypeVariation("KeyButton", "Button");
        var keyNormal = Box(Shift(surface, light, 0.09f), 8, 12, 7);
        keyNormal.BorderWidthBottom = 3;
        keyNormal.BorderColor = surface.Darkened(light ? 0.22f : 0.35f);
        var keyHover = (StyleBoxFlat)keyNormal.Duplicate();
        keyHover.BgColor = Shift(surface, light, 0.14f);
        keyHover.BorderColor = accent;
        var keyPressed = (StyleBoxFlat)keyNormal.Duplicate();
        keyPressed.BgColor = accent;
        keyPressed.BorderWidthBottom = 1;
        keyPressed.ContentMarginTop = 9;
        theme.SetStylebox("normal", "KeyButton", keyNormal);
        theme.SetStylebox("hover", "KeyButton", keyHover);
        theme.SetStylebox("pressed", "KeyButton", keyPressed);
        theme.SetStylebox("focus", "KeyButton", FocusRing(accent, 8));
        theme.SetColor("font_color", "KeyButton", text);
        theme.SetColor("font_hover_color", "KeyButton", text);
        theme.SetColor("font_pressed_color", "KeyButton", onAccent);
        theme.SetFont("font", "KeyButton", bold);
        theme.SetFontSize("font_size", "KeyButton", 15);

        theme.SetTypeVariation("KeyButtonActive", "Button");
        var keyActive = Box(new Color(accent, 0.22f), 8, 12, 7);
        keyActive.BorderColor = accent;
        keyActive.SetBorderWidthAll(2);
        foreach (string style in new[] { "normal", "hover", "pressed", "focus" })
            theme.SetStylebox(style, "KeyButtonActive", keyActive);
        theme.SetColor("font_color", "KeyButtonActive", accentText);
        theme.SetColor("font_hover_color", "KeyButtonActive", accentText);
        theme.SetFontSize("font_size", "KeyButtonActive", 14);

        ButtonStyles(theme, "OptionButton", raised, border, smallRadius, accent, light);
        theme.SetColor("font_color", "OptionButton", text);
        theme.SetColor("font_hover_color", "OptionButton", text);
        theme.SetColor("font_disabled_color", "OptionButton", new Color(muted, 0.6f));
        var popup = Box(Shift(surface, light, 0.03f), smallRadius, 6, 6);
        popup.BorderColor = border;
        popup.SetBorderWidthAll(1);
        popup.ShadowColor = shadow;
        popup.ShadowSize = 12;
        theme.SetStylebox("panel", "PopupMenu", popup);
        theme.SetStylebox("hover", "PopupMenu", Box(new Color(accent, 0.3f), 6, 8, 4));
        theme.SetColor("font_color", "PopupMenu", text);
        theme.SetColor("font_hover_color", "PopupMenu", text);
        theme.SetConstant("v_separation", "PopupMenu", 8);

        theme.SetIcon("checked", "CheckButton", SwitchTexture(true, accent, new Color(text, 0.18f)));
        theme.SetIcon("unchecked", "CheckButton", SwitchTexture(false, accent, new Color(text, 0.18f)));
        theme.SetIcon("checked_disabled", "CheckButton", SwitchTexture(true, accent, new Color(text, 0.18f)));
        theme.SetIcon("unchecked_disabled", "CheckButton", SwitchTexture(false, accent, new Color(text, 0.18f)));
        var empty = new StyleBoxEmpty();
        foreach (string style in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
            theme.SetStylebox(style, "CheckButton", empty);
        theme.SetStylebox("focus", "CheckButton", FocusRing(accent, smallRadius));
        theme.SetColor("font_color", "CheckButton", muted);
        theme.SetColor("font_pressed_color", "CheckButton", text);
        theme.SetColor("font_hover_color", "CheckButton", text);
        theme.SetColor("font_hover_pressed_color", "CheckButton", text);
        theme.SetColor("font_focus_color", "CheckButton", text);
        theme.SetConstant("h_separation", "CheckButton", 12);

        theme.SetStylebox("slider", "HSlider", Box(new Color(text, 0.13f), 4, 0, 3));
        theme.SetStylebox("grabber_area", "HSlider", Box(accent, 4, 0, 3));
        theme.SetStylebox("grabber_area_highlight", "HSlider", Box(Shift(accent, light, 0.12f), 4, 0, 3));
        theme.SetIcon("grabber", "HSlider", KnobTexture(20, Colors.White, accent));
        theme.SetIcon("grabber_highlight", "HSlider", KnobTexture(22, Colors.White, Shift(accent, light, 0.15f)));
        theme.SetStylebox("focus", "HSlider", FocusRing(accent, 6));

        var scrollBackground = Box(new Color(0, 0, 0, 0), 4, 3, 3);
        foreach (string bar in new[] { "VScrollBar", "HScrollBar" })
        {
            theme.SetStylebox("scroll", bar, scrollBackground);
            theme.SetStylebox("grabber", bar, Box(new Color(text, 0.18f), 4, 3, 3));
            theme.SetStylebox("grabber_highlight", bar, Box(new Color(text, 0.3f), 4, 3, 3));
            theme.SetStylebox("grabber_pressed", bar, Box(accent, 4, 3, 3));
        }

        var window = Box(panel, radius, 0, 0);
        window.BorderColor = border;
        window.SetBorderWidthAll(1);
        window.ExpandMarginLeft = 10;
        window.ExpandMarginRight = 10;
        window.ExpandMarginBottom = 10;
        window.ExpandMarginTop = 42;
        window.ShadowColor = shadow;
        window.ShadowSize = 24;
        theme.SetStylebox("embedded_border", "Window", window);
        theme.SetStylebox("embedded_unfocused_border", "Window", window);
        theme.SetConstant("title_height", "Window", 40);
        theme.SetFont("title_font", "Window", bold);
        theme.SetColor("title_color", "Window", text);
        theme.SetStylebox("panel", "AcceptDialog", Box(panel, radius, 16, 12));
        theme.SetColor("font_color", "LinkButton", accentText);
        theme.SetColor("font_hover_color", "LinkButton", Shift(accentText, light, 0.2f));
        theme.SetFont("font", "LinkButton", bold);
        theme.SetStylebox("panel", "TooltipPanel", Box(Shift(surface, light, 0.1f), 6, 10, 6));
        theme.SetColor("font_color", "TooltipLabel", text);
        return theme;
    }

    private static StyleBoxFlat Box(Color color, int radius, float marginH, float marginV)
    {
        var box = new StyleBoxFlat
        {
            BgColor = color,
            ContentMarginLeft = marginH,
            ContentMarginRight = marginH,
            ContentMarginTop = marginV,
            ContentMarginBottom = marginV,
            AntiAliasing = true
        };
        box.SetCornerRadiusAll(radius);
        return box;
    }

    private static StyleBoxFlat FocusRing(Color accent, int radius)
    {
        var ring = Box(new Color(0, 0, 0, 0), radius + 2, 0, 0);
        ring.DrawCenter = false;
        ring.BorderColor = new Color(accent, 0.9f);
        ring.SetBorderWidthAll(2);
        ring.SetExpandMarginAll(3);
        return ring;
    }

    private static void ButtonStyles(Theme theme, string type, Color baseColor, Color border, int radius, Color accent, bool light)
    {
        var normal = Box(baseColor, radius, 20, 10);
        normal.BorderColor = border;
        normal.SetBorderWidthAll(1);
        var hover = (StyleBoxFlat)normal.Duplicate();
        hover.BgColor = Shift(baseColor, light, 0.1f);
        var pressed = (StyleBoxFlat)normal.Duplicate();
        pressed.BgColor = baseColor.Darkened(0.15f);
        var disabled = (StyleBoxFlat)normal.Duplicate();
        disabled.BgColor = new Color(baseColor, baseColor.A * 0.45f);
        theme.SetStylebox("normal", type, normal);
        theme.SetStylebox("hover", type, hover);
        theme.SetStylebox("pressed", type, pressed);
        theme.SetStylebox("hover_pressed", type, pressed);
        theme.SetStylebox("disabled", type, disabled);
        theme.SetStylebox("focus", type, FocusRing(accent, radius));
    }

    private static Color Shift(Color color, bool light, float amount) =>
        light ? color.Darkened(amount * 0.6f) : color.Lightened(amount);

    private static float Luminance(Color color) =>
        0.2126f * color.R + 0.7152f * color.G + 0.0722f * color.B;

    private static void LabelVariation(Theme theme, string type, Color color, int size, Font font)
    {
        theme.SetTypeVariation(type, "Label");
        theme.SetColor("font_color", type, color);
        theme.SetFontSize("font_size", type, size);
        if (font != null)
            theme.SetFont("font", type, font);
    }

    private static ImageTexture SwitchTexture(bool on, Color trackOn, Color trackOff)
    {
        const int width = 46, height = 26;
        var image = Image.Create(width, height, false, Image.Format.Rgba8);
        float radius = height / 2.0f;
        var knobCenter = new Vector2(on ? width - radius : radius, radius);
        Color trackColor = on ? trackOn : trackOff;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            var point = new Vector2(x + 0.5f, y + 0.5f);
            var axisPoint = new Vector2(Mathf.Clamp(point.X, radius, width - radius), radius);
            float trackAlpha = Mathf.Clamp(radius + 0.5f - point.DistanceTo(axisPoint), 0, 1);
            float knobAlpha = Mathf.Clamp(radius - 3 + 0.5f - point.DistanceTo(knobCenter), 0, 1);
            Color color = new(trackColor, trackColor.A * trackAlpha);
            image.SetPixel(x, y, color.Blend(new Color(1, 1, 1, knobAlpha)));
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture KnobTexture(int size, Color fill, Color ring)
    {
        var image = Image.Create(size, size, false, Image.Format.Rgba8);
        var center = new Vector2(size / 2.0f, size / 2.0f);
        float outer = size / 2.0f - 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float distance = new Vector2(x + 0.5f, y + 0.5f).DistanceTo(center);
            float ringAlpha = Mathf.Clamp(outer + 0.5f - distance, 0, 1);
            float fillAlpha = Mathf.Clamp(outer - 3 + 0.5f - distance, 0, 1);
            image.SetPixel(x, y, new Color(ring, ringAlpha).Blend(new Color(fill, fillAlpha)));
        }
        return ImageTexture.CreateFromImage(image);
    }
}
