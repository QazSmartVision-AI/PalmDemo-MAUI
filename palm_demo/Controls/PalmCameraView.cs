using PalmDemo.Services;

namespace PalmDemo.Controls;

/// <summary>
/// The live camera. The native preview fills the view. It raises one frame at a time; the next waits for
/// <see cref="PalmService.ReleaseFrame"/>.
/// </summary>
public sealed class PalmCameraView : View
{
    public static readonly BindableProperty FrontProperty =
        BindableProperty.Create(nameof(Front), typeof(bool), typeof(PalmCameraView), false);

    public bool Front
    {
        get => (bool)GetValue(FrontProperty);
        set => SetValue(FrontProperty, value);
    }

    public event EventHandler<Frame>? FrameReceived;
    public event EventHandler<string>? Failed;

    internal void OnFrame(Frame frame) => FrameReceived?.Invoke(this, frame);

    internal void OnError(string message) => Failed?.Invoke(this, message);
}
