using PalmDemo.Services;

namespace PalmDemo.Pages;

/// <summary>
/// Enrolls from the live camera without a shutter: takes three templates of the same palm while it is held still, then
/// asks for a name.
/// </summary>
public sealed class LiveEnrollPage : CameraPage
{
    private const int Samples = 3;
    private static readonly TimeSpan SampleGap = TimeSpan.FromMilliseconds(400);

    private readonly PalmGate _gate = new(Zone.Enrollment);
    private readonly List<byte[]> _templates = [];
    private readonly Label _hint = Hint(PalmGate.NoPalm);
    private DateTime _lastSample;

    public LiveEnrollPage() : base("Enroll palm", Zone.Enrollment.Guide) => Bottom.Add(_hint);

    protected override async Task<bool> OnFrameAsync(Frame frame)
    {
        var message = _gate.Check(frame.Palm, frame.Width, frame.Height);
        int? extractMs = null;
        // A short pause between samples so they are not the same instant.
        if (message is null && DateTime.Now - _lastSample >= SampleGap)
        {
            // A blurred scan would be stored and weaken every later match.
            var got = await PalmService.ExtractFrameAsync(wantSharpness: true);
            extractMs = got.ExtractMs;
            if (got.Template is null) message = "Image is blurry. Hold still";
            else if (_templates.Count > 0 && await PalmService.VerifyAsync(_templates[0], got.Template) <= Config.MatchThreshold)
                message = "Keep showing the same palm";
            else
            {
                _templates.Add(got.Template);
                _lastSample = DateTime.Now;
            }
        }
        var count = _templates.Count;
        ShowTiming(frame, extractMs);
        DrawBox(frame, message is null ? Ui.CameraLive : Ui.BrandAccent);
        _hint.Text = message != null && count == 0 ? message : $"{message ?? PalmGate.Still}  {count}/{Samples}";
        if (count < Samples) return false;
        await AskNameAsync();
        return true;
    }

    private async Task AskNameAsync()
    {
        var store = PalmStore.Shared;
        var best = (await store.SearchAsync(_templates[0], 1)).FirstOrDefault();
        var similar = best is { Score: > Config.MatchThreshold } ? best.Person.Name : null;
        var name = new Entry { Text = similar ?? store.RandomName(), Placeholder = "Name" };
        var form = new VerticalStackLayout { Spacing = 8, Children = { Ui.Text("Name", 18, true) } };
        if (similar != null)
            form.Add(Ui.Text($"This palm looks like {similar}. Saving under the same name adds these scans to them.", 14, color: Ui.Neutral));
        var sheet = new Grid { BackgroundColor = Color.FromRgba(0, 0, 0, 128), Padding = 24 };
        form.Add(name);
        form.Add(Ui.Button("Enroll", async () =>
        {
            var value = string.IsNullOrWhiteSpace(name.Text) ? store.RandomName() : name.Text.Trim();
            try
            {
                store.Enroll(value, _templates);
                await DisplayAlertAsync("Enrolled", $"{value} enrolled", "OK");
            }
            catch (Exception e)
            {
                await DisplayAlertAsync("Error", e.Message, "OK");
            }
            await Navigation.PopAsync();
        }));
        form.Add(Ui.Button("Scan again", () =>
        {
            Root.Remove(sheet);
            _templates.Clear();
            _gate.Reset();
            Resume();
        }, true));
        form.Add(Ui.Button("Cancel", () => Navigation.PopAsync(), true));
        var card = Ui.Card(form);
        card.VerticalOptions = LayoutOptions.Center;
        sheet.Add(card);
        Root.Add(sheet);
    }

    protected override void Restart() => _gate.Reset();
}
