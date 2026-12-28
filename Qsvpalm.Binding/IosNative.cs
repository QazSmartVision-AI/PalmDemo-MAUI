using System.Runtime.InteropServices;

namespace PalmDemo.Platform;

/// <summary>
/// P/Invoke into the Palm bridge framework (Bridge.swift, built by build-bridge.sh). Strings are UTF-8; every string
/// the bridge returns is read with <see cref="Read"/>.
/// </summary>
internal static class IosNative
{
    private const string Bridge = "@rpath/QsvpalmMauiBridge.framework/QsvpalmMauiBridge";

    [DllImport(Bridge, EntryPoint = "qsvpalm_create")]
    internal static extern IntPtr Create([MarshalAs(UnmanagedType.LPUTF8Str)] string license);

    [DllImport(Bridge, EntryPoint = "qsvpalm_analyze")]
    internal static extern IntPtr Analyze([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int maxEdge);

    [DllImport(Bridge, EntryPoint = "qsvpalm_extract")]
    internal static extern IntPtr Extract(int wantSharpness, double minSharpness);

    [DllImport(Bridge, EntryPoint = "qsvpalm_release_frame")]
    internal static extern void ReleaseFrame();

    [DllImport(Bridge, EntryPoint = "qsvpalm_scores")]
    internal static extern IntPtr Scores([MarshalAs(UnmanagedType.LPUTF8Str)] string probe,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string templates);

    [DllImport(Bridge, EntryPoint = "qsvpalm_camera_create")]
    internal static extern IntPtr CreateCamera();

    [DllImport(Bridge, EntryPoint = "qsvpalm_camera_start")]
    internal static extern void StartCamera(IntPtr camera, int running, int front);

    [DllImport(Bridge, EntryPoint = "qsvpalm_camera_frame")]
    internal static extern IntPtr CameraFrame(IntPtr camera);

    [DllImport(Bridge, EntryPoint = "qsvpalm_camera_close")]
    internal static extern void CloseCamera(IntPtr camera);

    [DllImport(Bridge, EntryPoint = "qsvpalm_free")]
    private static extern void Free(IntPtr value);

    /// <summary>Reads a bridge string and frees it. Null when the bridge returned nothing.</summary>
    internal static string? Read(IntPtr value)
    {
        if (value == IntPtr.Zero) return null;
        try { return Marshal.PtrToStringUTF8(value); }
        finally { Free(value); }
    }
}
