namespace PalmDemo.Pages;

/// <summary>How to add the SDK and read a first result.</summary>
public sealed class QuickstartPage : ContentPage
{
    private static readonly (string Title, string Note, string Code)[] Steps =
    [
        ("Add the SDK", "Android: the binding project. iOS: the bridge targets",
            """
            <ProjectReference Include="..\Qsvpalm.Binding\Qsvpalm.Binding.csproj" />
            <Import Project="..\Qsvpalm.Binding\Ios.targets" />
            """),
        ("Create the SDK", "Once, with the license for your app ID", "await PalmService.LoadAsync();"),
        ("Read a photo", "A file path",
            """
            var photo = await PalmService.AnalyzeAsync(path);
            if (photo.Palm?.Usable == true)
                Use(photo.Template!);
            """),
        ("Camera frames", "One frame at a time, until released",
            """
            camera.FrameReceived += async (_, frame) =>
            {
                if (frame.Palm?.Usable == true)
                    await PalmService.ExtractFrameAsync();
                PalmService.ReleaseFrame();
            };
            """),
        ("Compare", "Scores above 0.71 are the same palm",
            """
            var score = await PalmService.VerifyAsync(first, second);
            var samePalm = score > 0.71;
            """),
    ];

    public QuickstartPage()
    {
        Title = "Quickstart";
        var body = new VerticalStackLayout
        {
            Padding = 16, Spacing = 8,
            Children = { Ui.Text("Detect and compare palms on the device, in a photo or a camera frame.") },
        };
        for (var i = 0; i < Steps.Length; i++)
        {
            body.Add(Ui.Text($"{i + 1}. {Steps[i].Title}", 16, true));
            body.Add(Ui.Text(Steps[i].Note, 12, color: Ui.Neutral));
            var code = new Editor
            {
                Text = Steps[i].Code, IsReadOnly = true, FontSize = 12, AutoSize = EditorAutoSizeOption.TextChanges,
                FontFamily = DeviceInfo.Platform == DevicePlatform.iOS ? "Menlo" : "monospace",
            };
            body.Add(Ui.Card(code));
        }
        Content = new ScrollView { Content = body };
    }
}
