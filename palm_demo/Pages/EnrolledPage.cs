using PalmDemo.Services;

namespace PalmDemo.Pages;

/// <summary>Grid of enrolled people with their initials.</summary>
public sealed class EnrolledPage : ContentPage
{
    public EnrolledPage() => Title = "Enrolled palms";

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Show();
    }

    private void Show()
    {
        var people = PalmStore.Shared.People;
        if (people.Count == 0)
        {
            Content = new VerticalStackLayout
            {
                VerticalOptions = LayoutOptions.Center, Padding = 32, Spacing = 12,
                Children = { Ui.Centered("No palms enrolled"), Ui.Centered("Use Enroll palm on the home screen to add people.") },
            };
            return;
        }
        var grid = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)], ColumnSpacing = 12, RowSpacing = 12 };
        for (var i = 0; i < people.Count; i++)
        {
            var person = people[i];
            if (i % 2 == 0) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var count = person.Templates.Count;
            grid.Add(Ui.Card(new VerticalStackLayout
            {
                Spacing = 6,
                Children =
                {
                    Ui.Avatar(person.Name, 80),
                    Ui.Centered(person.Name, 16, true),
                    Ui.Centered($"{count} {(count == 1 ? "photo" : "photos")}\n{person.EnrolledAt:d}", 12, color: Ui.Neutral),
                    Ui.Button("Delete", () => Confirm($"Delete {person.Name}?", "Their palm data will be removed from this device.",
                        "Delete", () => PalmStore.Shared.Delete(person.Id)), true),
                },
            }), i % 2, i / 2);
        }
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 12, Spacing = 12,
                Children =
                {
                    Ui.Centered(Ui.People(people.Count)),
                    grid,
                    Ui.Button("Delete all", () => Confirm("Delete all enrolled palms?",
                        "Everyone's palm data will be removed from this device.", "Delete all", PalmStore.Shared.Clear), true),
                },
            },
        };
    }

    private async void Confirm(string title, string message, string action, Action run)
    {
        if (!await DisplayAlertAsync(title, message, action, "Cancel")) return;
        try { run(); }
        catch (Exception e) { await DisplayAlertAsync("Error", e.Message, "OK"); }
        Show();
    }
}
