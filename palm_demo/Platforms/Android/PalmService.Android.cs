using Android.Graphics;
using AI.Qazsmartvision.Palmsdk;
using Matrix = Android.Graphics.Matrix;
using Path = System.IO.Path;

namespace PalmDemo.Services;

public static partial class PalmService
{
    private static QsvPalm? _sdk;
    private static (Bitmap Bitmap, AI.Qazsmartvision.Palmsdk.Palm Palm)? _held;
    private static volatile bool _busy;

    private static QsvPalm Sdk => _sdk ?? throw new InvalidOperationException("The Palm SDK was not created.");

    // Every model call runs on this one thread: under .NET, the SDK's OpenMP runtime can abort (kmp_affinity
    // assertion) when other threads call it while the camera runs.
    private static readonly System.Collections.Concurrent.BlockingCollection<Action> Work = StartWorker();

    private static System.Collections.Concurrent.BlockingCollection<Action> StartWorker()
    {
        var queue = new System.Collections.Concurrent.BlockingCollection<Action>();
        new System.Threading.Thread(() => { foreach (var action in queue.GetConsumingEnumerable()) action(); })
            { IsBackground = true, Name = "palm-sdk" }.Start();
        return queue;
    }

    /// <summary>Runs work on the SDK thread and waits for it.</summary>
    private static T OnSdk<T>(Func<T> work)
    {
        var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Work.Add(() =>
        {
            try { done.SetResult(work()); }
            catch (Exception e) { done.SetException(e); }
        });
        return done.Task.GetAwaiter().GetResult();
    }

    private static void Create(string license) =>
        OnSdk(() => _sdk ??= QsvPalm.Create(Android.App.Application.Context, license));

    private static Palm? Map(AI.Qazsmartvision.Palmsdk.Palm? palm)
    {
        if (palm is null) return null;
        var box = palm.Bounds()!;
        return new Palm(box.Left, box.Top, box.Right, box.Bottom, palm.IsUsable);
    }

    private static Photo Analyze(string path, int maxEdge) => OnSdk(() =>
    {
        using var image = Decode(path, maxEdge);
        try
        {
            var palm = Sdk.Detect(image);
            if (palm is null || !palm.IsUsable) return new Photo(image.Width, image.Height, Map(palm), 0, null, null);
            return new Photo(image.Width, image.Height, Map(palm), Sdk.Sharpness(image, palm),
                Sdk.ExtractTemplate(image, palm).ToByteArray(), Preview(image));
        }
        finally
        {
            image.Recycle();
        }
    });

    /// <summary>
    /// Detects the palm in a camera frame and holds it until <see cref="ReleaseFrame"/>. Null while the previous frame
    /// is still held.
    /// </summary>
    internal static Frame? Offer(Func<YuvFrame> read, int rotation, bool mirrored)
    {
        if (_busy || _sdk is null) return null;
        var bitmap = read().ToBitmap(rotation)!;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var palm = OnSdk(() => _sdk.Detect(bitmap));
        var detectMs = (int)watch.ElapsedMilliseconds;
        _busy = true;
        _held = palm is null ? null : (bitmap, palm);
        return new Frame(bitmap.Width, bitmap.Height, Map(palm), detectMs, mirrored);
    }

    public static void ReleaseFrame()
    {
        _held = null;
        _busy = false;
    }

    private static Extraction ExtractFrame(bool wantSharpness, double minSharpness) => OnSdk(() =>
    {
        var (bitmap, palm) = _held ?? throw new InvalidOperationException("No camera frame.");
        if (wantSharpness && Sdk.Sharpness(bitmap, palm) < minSharpness) return new Extraction(null, null);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var template = Sdk.ExtractTemplate(bitmap, palm).ToByteArray();
        return new Extraction(template, (int)watch.ElapsedMilliseconds);
    });

    private static double[] Scores(byte[] probe, IReadOnlyList<byte[]> templates)
    {
        var first = PalmTemplate.FromByteArray(probe);
        return templates.Select(t => (double)PalmTemplate.Verify(first, PalmTemplate.FromByteArray(t))).ToArray();
    }

    /// <summary>Decodes an upright ARGB bitmap no larger than maxEdge on its longest side.</summary>
    private static Bitmap Decode(string path, int maxEdge)
    {
        var bounds = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeFile(path, bounds);
        var options = new BitmapFactory.Options { InPreferredConfig = Bitmap.Config.Argb8888, InSampleSize = 1 };
        while (Math.Max(bounds.OutWidth, bounds.OutHeight) / (options.InSampleSize * 2) >= maxEdge) options.InSampleSize *= 2;
        var image = BitmapFactory.DecodeFile(path, options)
            ?? throw new InvalidOperationException("The image could not be read.");

        var transform = new Matrix();
        using var exif = new Android.Media.ExifInterface(path);
        switch (exif.GetAttributeInt(Android.Media.ExifInterface.TagOrientation, 1))
        {
            case 2: transform.SetScale(-1, 1); break;
            case 3: transform.SetRotate(180); break;
            case 4: transform.SetScale(1, -1); break;
            case 5: transform.SetRotate(90); transform.PostScale(-1, 1); break;
            case 6: transform.SetRotate(90); break;
            case 7: transform.SetRotate(-90); transform.PostScale(-1, 1); break;
            case 8: transform.SetRotate(-90); break;
        }
        var edge = Math.Max(image.Width, image.Height);
        if (edge > maxEdge) transform.PostScale(maxEdge / (float)edge, maxEdge / (float)edge);
        if (transform.IsIdentity) return image;
        var result = Bitmap.CreateBitmap(image, 0, 0, image.Width, image.Height, transform, true)!;
        if (result != image) image.Recycle();
        return result;
    }

    private static byte[] Preview(Bitmap image)
    {
        var scale = Math.Min(1f, 512f / Math.Max(image.Width, image.Height));
        var small = Bitmap.CreateScaledBitmap(image, Math.Max(1, (int)(image.Width * scale)),
            Math.Max(1, (int)(image.Height * scale)), true)!;
        using var stream = new MemoryStream();
        small.Compress(Bitmap.CompressFormat.Jpeg!, 90, stream);
        if (small != image) small.Recycle();
        return stream.ToArray();
    }
}
