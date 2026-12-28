using Microsoft.Maui.Controls.Shapes;

namespace PalmDemo.Pages;

/// <summary>Colors and small views shared by the pages.</summary>
internal static class Ui
{
    public static readonly Color Primary = Color.FromArgb("#1F5FC9");
    public static readonly Color BrandPrimary = Color.FromArgb("#0A2A5C");
    public static readonly Color BrandBright = Color.FromArgb("#2F74E0");
    public static readonly Color BrandAccent = Color.FromArgb("#A9D0F5");
    public static readonly Color Live = Color.FromArgb("#1B7F3B");
    public static readonly Color CameraLive = Color.FromArgb("#6DD58C");
    public static readonly Color Spoof = Color.FromArgb("#BA1A1A");
    public static readonly Color Unknown = Color.FromArgb("#E39B00");
    public static readonly Color Neutral = Color.FromArgb("#8A9397");
    public static readonly Color Panel = Color.FromRgba(16, 20, 24, 217);

    private static readonly string[] AvatarColors =
        ["#1F5FC9", "#00796B", "#2E7D32", "#8E24AA", "#C2185B", "#D84315", "#5D4037", "#455A64"];

    public static Label Text(string text, double size = 15, bool bold = false, Color? color = null,
        TextAlignment align = TextAlignment.Start)
    {
        var label = new Label
        {
            Text = text, FontSize = size, HorizontalTextAlignment = align,
            FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
        };
        if (color != null) label.TextColor = color;
        return label;
    }

    public static Label Centered(string text, double size = 15, bool bold = false, Color? color = null) =>
        Text(text, size, bold, color, TextAlignment.Center);

    public static Button Button(string text, Action onClick, bool outline = false)
    {
        var button = new Button
        {
            Text = text, CornerRadius = 12,
            BackgroundColor = outline ? Colors.Transparent : Primary,
            TextColor = outline ? Primary : Colors.White,
            BorderColor = Primary, BorderWidth = outline ? 1 : 0,
        };
        button.Clicked += (_, _) => onClick();
        return button;
    }

    public static Border Card(View content, Action? onClick = null)
    {
        var card = new Border
        {
            Content = content, Padding = 16, StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
        };
        card.SetAppThemeColor(VisualElement.BackgroundColorProperty, Colors.White, Color.FromArgb("#1D2024"));
        card.Shadow = new Shadow { Opacity = 0.18f, Radius = 6, Offset = new Point(0, 2) };
        if (onClick != null)
        {
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => onClick();
            card.GestureRecognizers.Add(tap);
        }
        return card;
    }

    /// <summary>
    /// The round pictures that stand for people: the name's initial on a color, or a hand on gray for a palm that
    /// matches nobody. A palm crop is biometric data, so none is shown or stored.
    /// </summary>
    public static Border Avatar(string? name, double size)
    {
        var clean = name?.Trim();
        // The same string hash as the Android demo, so a name gets the same color there.
        var hash = 0;
        foreach (var c in (clean ?? "").ToLowerInvariant()) hash = unchecked(hash * 31 + c);
        var color = clean is null
            ? Neutral
            : Color.FromArgb(AvatarColors[((hash % AvatarColors.Length) + AvatarColors.Length) % AvatarColors.Length]);
        var letter = clean is null ? "✋" : clean.Length == 0 ? "?" : clean[..1].ToUpperInvariant();
        var label = Centered(letter, size * 0.46, true, Colors.White);
        label.VerticalTextAlignment = TextAlignment.Center;
        return new Border
        {
            WidthRequest = size, HeightRequest = size, StrokeThickness = 0, BackgroundColor = color,
            StrokeShape = new RoundRectangle { CornerRadius = size / 2 }, Content = label,
            HorizontalOptions = LayoutOptions.Center,
        };
    }

    public static string People(int count) => $"{count} {(count == 1 ? "person" : "people")}";
}
