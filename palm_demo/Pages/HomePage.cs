using Microsoft.Maui.Controls.Shapes;
using PalmDemo.Services;

namespace PalmDemo.Pages;

/// <summary>Home: Enroll, Identify, the list of enrolled palms, the quickstart and the license status.</summary>
public sealed class HomePage : ContentPage
{
    private readonly Label _enrolled;
    private readonly Label _license;
    private string _licenseText = "Checking…";

    public HomePage()
    {
        NavigationPage.SetHasNavigationBar(this, false);
        this.SetAppThemeColor(BackgroundColorProperty, Color.FromArgb("#F6F8FE"), Color.FromArgb("#121212"));
        Title = "Home";

        var brand = new HorizontalStackLayout
        {
            Spacing = 10,
            Children =
            {
                new Image { Source = "qazsmartvision_logo.png", WidthRequest = 40, HeightRequest = 40 },
                Ui.Text("QazSmartVision.AI", 18, true, Colors.White),
            },
        };
        var header = new VerticalStackLayout
        {
            Padding = new Thickness(24, 14, 24, 18), Spacing = 8,
            Background = new LinearGradientBrush(
                [new GradientStop(Ui.BrandPrimary, 0), new GradientStop(Ui.BrandBright, 1)], new Point(0, 0), new Point(1, 1)),
            SafeAreaEdges = SafeAreaEdges.Default,
            Children =
            {
                brand,
                Ui.Text("Palm Demo", 36, true, Colors.White),
                Ui.Text("On-device palm recognition", 16, color: Ui.BrandAccent),
            },
        };

        var enrolled = Card("Enrolled palms", "", () => Navigation.PushAsync(new EnrolledPage()), out _enrolled, "☰");
        var license = Card("License", _licenseText, ShowLicense, out _license, "✓");
        var cards = new VerticalStackLayout
        {
            Padding = 20, Spacing = 10,
            Children =
            {
                Card("Enroll palm", "From a photo or the camera", () => ChooseSource(false), out _, "＋"),
                Card("Identify palm", "Live camera or a photo", () => ChooseSource(true), out _, "✋"),
                enrolled,
                Card("Quickstart", "Add the SDK, read a first result", () => Navigation.PushAsync(new QuickstartPage()), out _, "▤"),
                license,
            },
        };
        Content = new ScrollView { Content = new VerticalStackLayout { Children = { header, cards } } };
    }

    private static Border Card(string title, string subtitle, Action open, out Label note, string icon)
    {
        note = Ui.Text(subtitle, 14, color: Ui.Neutral);
        var grid = new Grid
        {
            ColumnDefinitions = [new(52), new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = 16,
        };
        var symbol = Ui.Centered(icon, 22, color: Ui.Primary);
        symbol.VerticalTextAlignment = TextAlignment.Center;
        grid.Add(new Border
        {
            Content = symbol, HeightRequest = 52, StrokeThickness = 0,
            BackgroundColor = Ui.Primary.WithAlpha(0.14f), StrokeShape = new RoundRectangle { CornerRadius = 14 },
        }, 0);
        grid.Add(new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Children = { Ui.Text(title, 16, true), note },
        }, 1);
        var arrow = Ui.Text("›", 22, color: Ui.Neutral);
        arrow.VerticalOptions = LayoutOptions.Center;
        grid.Add(arrow, 2);
        return Ui.Card(grid, open);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // After MAUI has styled the window for this page.
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(300),
            () => DarkStatusIcons(Application.Current?.RequestedTheme != AppTheme.Dark));
        _enrolled.Text = Ui.People(PalmStore.Shared.People.Count);
        try
        {
            await PalmService.LoadAsync();
            _license.Text = _licenseText = "Activated";
            _license.TextColor = Ui.Live;
        }
        catch (Exception e)
        {
            _license.Text = _licenseText = $"Not activated · {e.Message}";
            _license.TextColor = Ui.Spoof;
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        DarkStatusIcons(false);
    }

    // The status bar sits on this page's background, so its icons must be dark on the light theme.
    private static void DarkStatusIcons(bool dark)
    {
#if ANDROID
        if (Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window is { } window)
            AndroidX.Core.View.WindowCompat.GetInsetsController(window, window.DecorView)!.AppearanceLightStatusBars = dark;
#endif
    }

    private async void ShowLicense() =>
        await DisplayAlertAsync("Palm SDK license", $"Status: {_licenseText}\nThis app: {AppInfo.PackageName}", "OK");

    private async void ChooseSource(bool identify)
    {
        const string live = "Live camera", gallery = "Choose from gallery";
        var choice = await DisplayActionSheetAsync(identify ? "Identify palm" : "Enroll palm", "Cancel", null, live, gallery);
        if (choice == live)
        {
            if (await Permissions.RequestAsync<Permissions.Camera>() != PermissionStatus.Granted)
            {
                await DisplayAlertAsync("Camera", "Camera permission is needed.", "OK");
                return;
            }
            await Navigation.PushAsync(identify ? new LiveIdentifyPage() : new LiveEnrollPage());
        }
        else if (choice == gallery)
        {
            var photo = await MediaPicker.Default.PickPhotoAsync();
            if (photo is null) return;
            // A copy with a path the native side can open.
            var path = System.IO.Path.Combine(FileSystem.CacheDirectory, "picked" + System.IO.Path.GetExtension(photo.FileName));
            await using (var source = await photo.OpenReadAsync())
            await using (var target = File.Create(path))
                await source.CopyToAsync(target);
            await Navigation.PushAsync(identify ? new IdentifyPage(path) : new EnrollPage(path));
        }
    }
}
