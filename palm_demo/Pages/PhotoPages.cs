using PalmDemo.Services;

namespace PalmDemo.Pages;

/// <summary>A page that analyzes one photo, then shows what <see cref="ShowAsync"/> builds.</summary>
public abstract class PhotoPage : ContentPage
{
    private readonly string _path;
    private bool _started;

    protected PhotoPage(string title, string path)
    {
        Title = title;
        _path = path;
        Content = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center, Spacing = 16,
            Children = { new ActivityIndicator { IsRunning = true }, Ui.Centered("Analyzing palm…") },
        };
    }

    protected virtual bool Enrolling => false;

    protected abstract Task ShowAsync(byte[] template, ImageSource preview);

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_started) return;
        _started = true;
        try
        {
            await PalmService.LoadAsync();
            var photo = await PalmService.AnalyzeAsync(_path);
            var palm = photo.Palm ?? throw new InvalidOperationException("No palm was found in this photo.");
            if (!palm.Usable) throw new InvalidOperationException("Show the inner side of the hand, flat and facing the camera.");
            if (Enrolling && PalmGate.IsCut(palm, photo.Width, photo.Height))
                throw new InvalidOperationException("Part of the palm is cut off. Use a photo with the whole palm inside it.");
            if (Enrolling && photo.Sharpness < Config.MinSharpness)
                throw new InvalidOperationException("This photo is too blurry to enroll. Use a sharper one.");
            await ShowAsync(photo.Template!, ImageSource.FromStream(() => new MemoryStream(photo.Preview!)));
        }
        catch (Exception e)
        {
            Content = new VerticalStackLayout
            {
                VerticalOptions = LayoutOptions.Center, Padding = 32, Spacing = 24,
                Children = { Ui.Centered(e.Message, 16), Ui.Button("Choose another photo", () => Navigation.PopAsync(), true) },
            };
        }
        finally
        {
            File.Delete(_path);
        }
    }

    protected static Image Picture(ImageSource source, double size) =>
        new() { Source = source, WidthRequest = size, HeightRequest = size, Aspect = Aspect.AspectFill };
}

/// <summary>Analyzes a photo and enrolls its palm under a name.</summary>
public sealed class EnrollPage(string path) : PhotoPage("Enroll palm", path)
{
    protected override bool Enrolling => true;

    protected override async Task ShowAsync(byte[] template, ImageSource preview)
    {
        var store = PalmStore.Shared;
        var best = (await store.SearchAsync(template, 1)).FirstOrDefault();
        // Probably someone already enrolled: suggest adding this photo to them.
        var similar = best is { Score: > Config.MatchThreshold } ? best : null;
        var name = new Entry { Text = similar?.Person.Name ?? store.RandomName(), Placeholder = "Name" };
        var body = new VerticalStackLayout { Padding = 24, Spacing = 16, Children = { Picture(preview, 220) } };
        if (similar != null)
            body.Add(Ui.Centered($"This looks like {similar.Person.Name} (score {similar.Score:0.00}). " +
                "Saving under the same name adds this photo to them."));
        body.Add(name);
        body.Add(Ui.Button("Enroll", async () =>
        {
            var value = name.Text?.Trim();
            if (string.IsNullOrEmpty(value)) return;
            try
            {
                var existing = store.Find(value) != null;
                var person = store.Enroll(value, [template]);
                await DisplayAlertAsync("Enrolled", existing
                    ? $"Added photo {person.Templates.Count} for {person.Name}" : $"{person.Name} enrolled", "OK");
            }
            catch (Exception e)
            {
                await DisplayAlertAsync("Error", e.Message, "OK");
                return;
            }
            await Navigation.PopAsync();
        }));
        Content = new ScrollView { Content = body };
    }
}

/// <summary>Analyzes a photo and identifies its palm against the enrolled people (1:N).</summary>
public sealed class IdentifyPage(string path) : PhotoPage("Identify palm", path)
{
    protected override async Task ShowAsync(byte[] template, ImageSource preview)
    {
        var store = PalmStore.Shared;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var candidates = await store.SearchAsync(template, Config.TopMatches);
        var millis = watch.Elapsed.TotalMilliseconds;
        var match = candidates.FirstOrDefault() is { Score: > Config.MatchThreshold } best ? best : null;
        var enrolled = store.People.Count;

        var pair = new HorizontalStackLayout
        {
            HorizontalOptions = LayoutOptions.Center, Spacing = 40,
            Children =
            {
                new VerticalStackLayout { Spacing = 8, Children = { Picture(preview, 140), Ui.Centered("Photo") } },
                new VerticalStackLayout { Spacing = 8, Children = { Ui.Avatar(match?.Person.Name, 140), Ui.Centered("Best match") } },
            },
        };
        var body = new VerticalStackLayout
        {
            Padding = 20, Spacing = 10,
            Children =
            {
                pair,
                Ui.Centered(enrolled == 0 ? "No one is enrolled yet" : match?.Person.Name ?? "Unknown person", 24, true,
                    match != null ? Ui.Live : null),
                Ui.Centered(enrolled == 0 ? "Enroll a palm first, then identify."
                    : match != null ? $"Match score {match.Score:0.00} (threshold {Config.MatchThreshold:0.00})"
                    : $"No enrolled person scored above {Config.MatchThreshold:0.00}."),
            },
        };
        if (enrolled > 0)
        {
            var list = new VerticalStackLayout
            {
                Spacing = 12,
                Children = { Ui.Text($"Top matches · {Ui.People(enrolled)} searched in {millis:0} ms", 14, true) },
            };
            foreach (var c in candidates)
            {
                var row = new Grid
                {
                    ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
                    ColumnSpacing = 12,
                };
                row.Add(Ui.Avatar(c.Person.Name, 40), 0);
                row.Add(new VerticalStackLayout
                {
                    Children =
                    {
                        Ui.Text(c.Person.Name),
                        new ProgressBar { Progress = Math.Clamp(c.Score, 0, 1),
                            ProgressColor = c.Score > Config.MatchThreshold ? Ui.Live : Ui.Neutral },
                    },
                }, 1);
                row.Add(Ui.Text($"{c.Score:0.00}"), 2);
                list.Add(row);
            }
            body.Add(Ui.Card(list));
        }
        body.Add(Ui.Button("Done", () => Navigation.PopAsync()));
        Content = new ScrollView { Content = body };
    }
}
