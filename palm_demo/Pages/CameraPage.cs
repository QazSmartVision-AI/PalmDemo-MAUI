using Microsoft.Maui.Controls.Shapes;
using PalmDemo.Controls;
using PalmDemo.Services;

namespace PalmDemo.Pages;

/// <summary>
/// The live camera screens. <see cref="OnFrameAsync"/> gets one frame at a time; the next waits until it returns, or,
/// if it returns true, until <see cref="Resume"/>.
/// </summary>
public abstract class CameraPage : ContentPage
{
    private readonly PalmCameraView _camera = new();
    private readonly Overlay _overlay;
    private readonly GraphicsView _canvas;
    private readonly Label _timing = Ui.Centered("", 12, color: Color.FromRgba(255, 255, 255, 190));
    private bool _holding, _visible;

    /// <summary>Controls under the preview, and whatever covers it when the page holds the camera.</summary>
    protected readonly VerticalStackLayout Bottom = new() { Spacing = 12, VerticalOptions = LayoutOptions.End, Padding = 12 };
    protected readonly Grid Root = new() { BackgroundColor = Colors.Black };

    protected CameraPage(string title, RectF? guide)
    {
        NavigationPage.SetHasNavigationBar(this, false);
        Title = title;
        _overlay = new Overlay(guide);
        _canvas = new GraphicsView { Drawable = _overlay, InputTransparent = true };

        var top = new Grid { ColumnDefinitions = [new(44), new(GridLength.Star), new(44)] };
        top.Add(Glass("✕", "Close", () => Navigation.PopAsync()), 0);
        var heading = Ui.Centered(title, 18, true, Colors.White);
        heading.VerticalTextAlignment = TextAlignment.Center;
        top.Add(heading, 1);
        top.Add(Glass("⟲", "Switch camera", () =>
        {
            _camera.Front = !_camera.Front;
            _overlay.Frame = null;
            _canvas.Invalidate();
            Restart();
        }), 2);

        Root.Add(_camera);
        Root.Add(_canvas);
        Root.Add(new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Start, Padding = 12, Spacing = 8,
            BackgroundColor = Color.FromRgba(0, 0, 0, 115), Children = { top, _timing },
        });
        Root.Add(Bottom);
        Content = Root;
        _camera.FrameReceived += OnFrame;
        _camera.Failed += (_, message) => _timing.Text = message;
    }

    private static Button Glass(string text, string name, Action onClick)
    {
        var button = new Button
        {
            Text = text, FontSize = 18, Padding = 0, WidthRequest = 44, HeightRequest = 44, CornerRadius = 22,
            BackgroundColor = Color.FromRgba(0, 0, 0, 102), TextColor = Colors.White,
        };
        SemanticProperties.SetDescription(button, name);
        button.Clicked += (_, _) => onClick();
        return button;
    }

    protected static Label Hint(string text) => new()
    {
        Text = text, FontSize = 15, TextColor = Colors.White, BackgroundColor = Color.FromRgba(0, 0, 0, 140),
        Padding = new Thickness(16, 8), HorizontalOptions = LayoutOptions.Center,
    };

    protected abstract Task<bool> OnFrameAsync(Frame frame);

    /// <summary>The camera was switched.</summary>
    protected abstract void Restart();

    protected void DrawBox(Frame? frame, Color color, string? label = null)
    {
        _overlay.Frame = frame;
        _overlay.Color = color;
        _overlay.Label = label;
        _canvas.Invalidate();
    }

    protected void ShowTiming(Frame frame, int? extractMs = null) =>
        _timing.Text = $"Detect {frame.DetectMs} ms · Extract {(extractMs is null ? "-" : $"{extractMs} ms")}";

    protected void Resume()
    {
        _holding = false;
        PalmService.ReleaseFrame();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _visible = true;
    }

    protected override void OnDisappearing()
    {
        _visible = false;
        base.OnDisappearing();
    }

    protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
        base.OnNavigatedFrom(args);
        // Closes the camera: the page is not shown again.
        _camera.Handler?.DisconnectHandler();
    }

    private async void OnFrame(object? sender, Frame frame)
    {
        if (_holding) return;
        if (!_visible)
        {
            PalmService.ReleaseFrame(); // unused, but released or no other frame would follow
            return;
        }
        var hold = false;
        try
        {
            hold = await OnFrameAsync(frame);
        }
        catch (Exception e)
        {
            System.Diagnostics.Debug.WriteLine(e); // a frame released under us (camera switch)
        }
        _holding = hold;
        if (!hold) PalmService.ReleaseFrame();
    }

    /// <summary>The guide and the palm box, over a preview that fills the view (the frame is cropped to cover it).</summary>
    private sealed class Overlay(RectF? guide) : IDrawable
    {
        public Frame? Frame;
        public Color Color = Colors.White;
        public string? Label;

        public void Draw(ICanvas canvas, RectF view)
        {
            var width = Frame?.Width ?? 720f;
            var height = Frame?.Height ?? 1280f;
            var k = Math.Max(view.Width / width, view.Height / height);
            var dx = (view.Width - width * k) / 2;
            var dy = (view.Height - height * k) / 2;
            if (guide is { } g)
            {
                canvas.StrokeColor = Color.FromRgba(255, 255, 255, 180);
                canvas.StrokeSize = 2;
                canvas.StrokeDashPattern = [5, 4];
                canvas.DrawRoundedRectangle(g.X * width * k + dx, g.Y * height * k + dy, g.Width * width * k, g.Height * height * k, 24);
                canvas.StrokeDashPattern = null;
            }
            if (Frame?.Palm is not { } palm) return;
            var left = (float)palm.Left * k + dx;
            var right = (float)palm.Right * k + dx;
            if (Frame.Mirrored) (left, right) = (view.Width - right, view.Width - left);
            var top = (float)palm.Top * k + dy;
            canvas.StrokeColor = Color;
            canvas.StrokeSize = 3;
            canvas.DrawRoundedRectangle(left, top, right - left, (float)(palm.Bottom - palm.Top) * k, 12);
            if (Label is null) return;
            var tag = new RectF(left, top - 32, Math.Max(120, Label.Length * 9 + 20), 26);
            canvas.FillColor = Color;
            canvas.FillRoundedRectangle(tag, 13);
            canvas.FontColor = Colors.White;
            canvas.FontSize = 14;
            canvas.DrawString(Label, tag, HorizontalAlignment.Center, VerticalAlignment.Center);
        }
    }
}
