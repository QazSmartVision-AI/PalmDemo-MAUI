using Microsoft.Maui.Controls.Shapes;
using PalmDemo.Services;

namespace PalmDemo.Pages;

/// <summary>
/// Identifies from the live camera (1:N). "Real-time" keeps analyzing and updating the result; "Stop on match" stops
/// once a palm is identified as an enrolled person and shows the result.
/// </summary>
public sealed class LiveIdentifyPage : CameraPage
{
    private const string StopOnMatchKey = "stopOnMatch";

    private readonly PalmGate _gate = new(Zone.Identification);
    private readonly Label _hint = Hint(PalmGate.NoPalm);
    private readonly ContentView _result = new() { IsVisible = false };
    private readonly Button _realTime, _stop;
    private bool _stopOnMatch = Preferences.Default.Get(StopOnMatchKey, true);

    public LiveIdentifyPage() : base("Identify palm", null)
    {
        _realTime = Ui.Button("Real-time", () => SetMode(false));
        _stop = Ui.Button("Stop on match", () => SetMode(true));
        var modes = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)], ColumnSpacing = 8 };
        modes.Add(_realTime, 0);
        modes.Add(_stop, 1);
        Bottom.Add(_result);
        Bottom.Add(_hint);
        Bottom.Add(modes);
        SetMode(_stopOnMatch);
    }

    private void SetMode(bool stop)
    {
        _stopOnMatch = stop;
        Preferences.Default.Set(StopOnMatchKey, stop);
        foreach (var (button, on) in new[] { (_realTime, !stop), (_stop, stop) })
        {
            button.BackgroundColor = on ? Colors.White : Ui.Panel;
            button.TextColor = on ? Ui.BrandPrimary : Colors.White;
        }
    }

    private void ShowResult(View? content)
    {
        _result.Content = content;
        _result.IsVisible = content != null;
        _hint.IsVisible = content is null;
    }

    protected override async Task<bool> OnFrameAsync(Frame frame)
    {
        var message = _gate.Check(frame.Palm, frame.Width, frame.Height);
        if (message != null)
        {
            ShowTiming(frame);
            DrawBox(frame, Ui.BrandAccent);
            // While the palm settles, keep the last result on screen.
            if (message != PalmGate.Still)
            {
                _hint.Text = message;
                ShowResult(null);
            }
            return false;
        }
        var got = await PalmService.ExtractFrameAsync();
        var store = PalmStore.Shared;
        var best = (await store.SearchAsync(got.Template!, 1)).FirstOrDefault();
        var name = best is { Score: > Config.MatchThreshold } ? best.Person.Name : null;
        var score = best?.Score ?? 0;
        ShowTiming(frame, got.ExtractMs);
        DrawBox(frame, name != null ? Ui.Live : Ui.Unknown, name ?? "Unknown person");

        var row = new HorizontalStackLayout
        {
            Spacing = 16,
            Children =
            {
                Ui.Avatar(name, 64),
                new VerticalStackLayout
                {
                    VerticalOptions = LayoutOptions.Center,
                    Children =
                    {
                        Ui.Text(name ?? (store.People.Count == 0 ? "No one is enrolled yet" : "Unknown person"), 18, true,
                            name != null ? Ui.CameraLive : Colors.White),
                        Ui.Text(name != null ? $"Match score {score:0.00} (threshold {Config.MatchThreshold:0.00})"
                            : store.People.Count == 0 ? "Enroll a palm first, then identify."
                            : $"Closest score {score:0.00} (threshold {Config.MatchThreshold:0.00})", 13, color: Colors.White),
                    },
                },
            },
        };
        ShowResult(new Border
        {
            Content = row, Padding = 16, StrokeThickness = 0, BackgroundColor = Ui.Panel,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
        });
        if (!_stopOnMatch || name is null) return false;
        ShowMatch(name, score);
        return true;
    }

    private void ShowMatch(string name, double score)
    {
        var sheet = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Padding = 24, Spacing = 16 };
        var cover = new Grid();
        cover.SetAppThemeColor(VisualElement.BackgroundColorProperty, Color.FromArgb("#F6F8FE"), Color.FromArgb("#121212"));
        sheet.Add(Ui.Centered("Person identified", 18, color: Ui.Neutral));
        sheet.Add(Ui.Avatar(name, 160));
        sheet.Add(Ui.Centered(name, 28, true, Ui.Live));
        sheet.Add(Ui.Centered($"Match score {score:0.00} (threshold {Config.MatchThreshold:0.00})"));
        sheet.Add(Ui.Button("Done", () => Navigation.PopAsync()));
        sheet.Add(Ui.Button("Scan again", () =>
        {
            Root.Remove(cover);
            _hint.Text = PalmGate.NoPalm;
            ShowResult(null);
            DrawBox(null, Colors.White);
            _gate.Reset();
            Resume();
        }, true));
        cover.Add(sheet);
        Root.Add(cover);
    }

    protected override void Restart()
    {
        _gate.Reset();
        ShowResult(null);
    }
}
