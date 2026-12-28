namespace PalmDemo.Services;

/// <summary>
/// The Palm SDK. The platform halves (PalmService.Android.cs, PalmService.iOS.cs) do the work; SDK calls run off the
/// UI thread.
/// </summary>
public static partial class PalmService
{
    private static Task? _loaded;

    /// <summary>Loads the SDK on first use with this app's license; throws if the license can't be used.</summary>
    public static Task LoadAsync()
    {
        if (_loaded is null || _loaded.IsFaulted) _loaded = Task.Run(() => Create(Config.License));
        return _loaded;
    }

    public static Task<Photo> AnalyzeAsync(string path) => Task.Run(() => Analyze(path, Config.MaxImageEdge));

    /// <summary>The template of the camera frame being looked at.</summary>
    public static Task<Extraction> ExtractFrameAsync(bool wantSharpness = false) =>
        Task.Run(() => ExtractFrame(wantSharpness, Config.MinSharpness));

    public static Task<double[]> ScoresAsync(byte[] probe, IReadOnlyList<byte[]> templates) =>
        Task.Run(() => Scores(probe, templates));

    public static async Task<double> VerifyAsync(byte[] first, byte[] second) =>
        (await ScoresAsync(first, [second]))[0];
}
