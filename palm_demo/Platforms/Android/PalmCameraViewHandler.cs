using Android.Content;
using Android.Widget;
using AndroidX.Camera.Core;
using AndroidX.Camera.Lifecycle;
using AndroidX.Camera.View;
using AndroidX.Core.Content;
using AndroidX.Lifecycle;
using AI.Qazsmartvision.Palmsdk;
using Java.Nio;
using Java.Util.Concurrent;
using Microsoft.Maui.Handlers;
using PalmDemo.Controls;
using PalmDemo.Services;

namespace PalmDemo.Platform;

/// <summary>Hosts the native CameraX preview for a <see cref="PalmCameraView"/>.</summary>
public sealed class PalmCameraViewHandler : ViewHandler<PalmCameraView, PalmCameraController>
{
    public static readonly IPropertyMapper<PalmCameraView, PalmCameraViewHandler> PropertyMapper =
        new PropertyMapper<PalmCameraView, PalmCameraViewHandler>(ViewMapper)
        {
            [nameof(PalmCameraView.Front)] = (handler, view) => handler.PlatformView?.SetFront(view.Front),
        };

    public PalmCameraViewHandler() : base(PropertyMapper) { }

    protected override PalmCameraController CreatePlatformView() => new(Context!);

    protected override void ConnectHandler(PalmCameraController platformView)
    {
        base.ConnectHandler(platformView);
        platformView.Frames += OnFrames;
        platformView.Failed += OnFailed;
        platformView.Start(VirtualView?.Front ?? false);
    }

    protected override void DisconnectHandler(PalmCameraController platformView)
    {
        platformView.Frames -= OnFrames;
        platformView.Failed -= OnFailed;
        platformView.Release();
        base.DisconnectHandler(platformView);
    }

    private void OnFrames(object? sender, Frame frame) =>
        MainThread.BeginInvokeOnMainThread(() => Current?.OnFrame(frame));

    private void OnFailed(object? sender, string message) =>
        MainThread.BeginInvokeOnMainThread(() => Current?.OnError(message));

    // Null once the handler is disconnected, when the VirtualView property would throw instead.
    private PalmCameraView? Current => ((IElementHandler)this).VirtualView as PalmCameraView;
}

/// <summary>CameraX preview and one YUV frame at a time to the SDK.</summary>
public sealed class PalmCameraController : FrameLayout, ImageAnalysis.IAnalyzer
{
    private readonly PreviewView _previewView;
    private readonly IExecutorService _analysisExecutor;
    private ProcessCameraProvider? _provider;
    private bool _front;

    public event EventHandler<Frame>? Frames;
    public event EventHandler<string>? Failed;

    public PalmCameraController(Context context) : base(context)
    {
        _previewView = new PreviewView(context)
        {
            LayoutParameters = new LayoutParams(LayoutParams.MatchParent, LayoutParams.MatchParent),
        };
        _previewView.SetScaleType(PreviewView.ScaleType.FillCenter!);
        _previewView.SetImplementationMode(PreviewView.ImplementationMode.Compatible!);
        AddView(_previewView);
        _analysisExecutor = Executors.NewSingleThreadExecutor()!;
    }

    public void SetFront(bool front)
    {
        if (_front == front) return;
        _front = front;
        PalmService.ReleaseFrame();
        if (_provider != null) Bind();
    }

    public void Start(bool front)
    {
        _front = front;
        PalmService.ReleaseFrame();
        var future = ProcessCameraProvider.GetInstance(Context!)!;
        future.AddListener(new Java.Lang.Runnable(() =>
        {
            try
            {
                if (_analysisExecutor.IsShutdown) return;
                _provider = (ProcessCameraProvider)future.Get()!;
                Bind();
            }
            catch (Java.Lang.Exception e)
            {
                Failed?.Invoke(this, e.Message ?? "The camera is not available.");
            }
        }), ContextCompat.GetMainExecutor(Context!)!);
    }

    public void Release()
    {
        _provider?.UnbindAll();
        _provider = null;
        if (!_analysisExecutor.IsShutdown) _analysisExecutor.Shutdown();
        PalmService.ReleaseFrame();
    }

    private void Bind()
    {
        var provider = _provider;
        if (provider is null) return;
        provider.UnbindAll();
        var selector = _front ? CameraSelector.DefaultFrontCamera : CameraSelector.DefaultBackCamera;
        // Preview and analysis share 16:9 so that boxes line up with the preview.
#pragma warning disable CS0618
        var size = new Android.Util.Size(720, 1280);
        var preview = new Preview.Builder().SetTargetResolution(size).Build();
        var analysis = new ImageAnalysis.Builder()
            .SetTargetResolution(size)
            .SetBackpressureStrategy(ImageAnalysis.StrategyKeepOnlyLatest)
            .SetOutputImageFormat(ImageAnalysis.OutputImageFormatYuv420888)
            .Build();
#pragma warning restore CS0618
        preview!.SetSurfaceProvider(ContextCompat.GetMainExecutor(Context!)!, _previewView.SurfaceProvider);
        analysis!.SetAnalyzer(_analysisExecutor, this);
        try
        {
            // The activity's lifecycle: the camera closes in the background and reopens on return.
            var activity = (ILifecycleOwner)Microsoft.Maui.ApplicationModel.Platform.CurrentActivity!;
            provider.BindToLifecycle(activity, selector!, new UseCase[] { preview, analysis });
        }
        catch (Java.Lang.Exception e)
        {
            Failed?.Invoke(this, e.Message ?? "The camera could not be started.");
        }
    }

    public void Analyze(IImageProxy? image)
    {
        if (image is null) return;
        try
        {
            var frame = PalmService.Offer(() => ToYuvFrame(image), image.ImageInfo!.RotationDegrees, _front);
            if (frame != null) Frames?.Invoke(this, frame);
        }
        catch (Java.Lang.Exception e)
        {
            Failed?.Invoke(this, e.Message ?? "The frame could not be read.");
        }
        finally
        {
            image.Close();
        }
    }

    /// <summary>The Y, U and V planes of a CameraX frame, with their strides, as the SDK reads them.</summary>
    private static YuvFrame ToYuvFrame(IImageProxy image)
    {
        var planes = image.GetPlanes()!;
        var y = planes[0];
        var u = planes[1];
        var v = planes[2];
        return new YuvFrame(
            image.Width, image.Height,
            Bytes(y.Buffer!), y.RowStride, Bytes(u.Buffer!), u.RowStride, u.PixelStride,
            Bytes(v.Buffer!), v.RowStride, v.PixelStride);
    }

    private static byte[] Bytes(ByteBuffer buffer)
    {
        buffer.Rewind();
        var bytes = new byte[buffer.Remaining()];
        buffer.Get(bytes);
        return bytes;
    }
}
