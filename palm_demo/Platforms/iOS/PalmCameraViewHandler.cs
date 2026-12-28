using System.Text.Json;
using Microsoft.Maui.Handlers;
using ObjCRuntime;
using PalmDemo.Controls;
using PalmDemo.Services;
using UIKit;

namespace PalmDemo.Platform;

/// <summary>Hosts the bridge's camera view; reads the latest frame from it on a timer.</summary>
public sealed class PalmCameraViewHandler : ViewHandler<PalmCameraView, UIView>
{
    public static readonly IPropertyMapper<PalmCameraView, PalmCameraViewHandler> PropertyMapper =
        new PropertyMapper<PalmCameraView, PalmCameraViewHandler>(ViewMapper)
        {
            [nameof(PalmCameraView.Front)] = (handler, view) => handler.Start(view.Front),
        };

    private IntPtr _camera;
    private IDispatcherTimer? _timer;

    public PalmCameraViewHandler() : base(PropertyMapper) { }

    protected override UIView CreatePlatformView()
    {
        _camera = IosNative.CreateCamera();
        return Runtime.GetNSObject<UIView>(_camera)!;
    }

    protected override void ConnectHandler(UIView platformView)
    {
        base.ConnectHandler(platformView);
        Start(VirtualView?.Front ?? false);
        _timer = Application.Current!.Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(40);
        _timer.Tick += ReadFrame;
        _timer.Start();
    }

    protected override void DisconnectHandler(UIView platformView)
    {
        _timer?.Stop();
        _timer = null;
        if (_camera != IntPtr.Zero)
        {
            IosNative.CloseCamera(_camera);
            _camera = IntPtr.Zero;
        }
        base.DisconnectHandler(platformView);
    }

    private void Start(bool front)
    {
        if (_camera != IntPtr.Zero) IosNative.StartCamera(_camera, 1, front ? 1 : 0);
    }

    private void ReadFrame(object? sender, EventArgs e)
    {
        if (_camera == IntPtr.Zero || VirtualView is null) return;
        var json = IosNative.Read(IosNative.CameraFrame(_camera));
        if (json is null) return;
        var root = JsonDocument.Parse(json).RootElement;
        if (root.TryGetProperty("error", out var error)) VirtualView.OnError(error.GetString()!);
        else VirtualView.OnFrame(PalmService.ReadFrame(root));
    }
}
