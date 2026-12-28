using System.Text.Json;
using PalmDemo.Platform;

namespace PalmDemo.Services;

public static partial class PalmService
{
    /// <summary>A bridge result, or its {"error": message} as an exception.</summary>
    private static JsonElement Result(IntPtr value)
    {
        var root = JsonDocument.Parse(IosNative.Read(value) ?? "{}").RootElement.Clone();
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("error", out var error))
            throw new InvalidOperationException(error.GetString());
        return root;
    }

    private static void Create(string license) => Result(IosNative.Create(license));

    private static Palm? Map(JsonElement palm) => palm.ValueKind != JsonValueKind.Object ? null : new Palm(
        palm.GetProperty("left").GetDouble(), palm.GetProperty("top").GetDouble(),
        palm.GetProperty("right").GetDouble(), palm.GetProperty("bottom").GetDouble(),
        palm.GetProperty("usable").GetBoolean());

    private static byte[]? Bytes(JsonElement map, string key) =>
        map.TryGetProperty(key, out var text) ? Convert.FromBase64String(text.GetString()!) : null;

    private static Photo Analyze(string path, int maxEdge)
    {
        var r = Result(IosNative.Analyze(path, maxEdge));
        return new Photo(r.GetProperty("width").GetInt32(), r.GetProperty("height").GetInt32(),
            Map(r.GetProperty("palm")), r.TryGetProperty("sharpness", out var s) ? s.GetDouble() : 0,
            Bytes(r, "template"), Bytes(r, "preview"));
    }

    /// <summary>A frame as the bridge's camera reports it.</summary>
    internal static Frame ReadFrame(JsonElement r) => new(
        r.GetProperty("width").GetInt32(), r.GetProperty("height").GetInt32(), Map(r.GetProperty("palm")),
        r.GetProperty("detectMs").GetInt32(), r.GetProperty("mirrored").GetBoolean());

    public static void ReleaseFrame() => IosNative.ReleaseFrame();

    private static Extraction ExtractFrame(bool wantSharpness, double minSharpness)
    {
        var r = Result(IosNative.Extract(wantSharpness ? 1 : 0, minSharpness));
        return new Extraction(Bytes(r, "template"),
            r.TryGetProperty("extractMs", out var ms) ? ms.GetInt32() : null);
    }

    private static double[] Scores(byte[] probe, IReadOnlyList<byte[]> templates) =>
        Result(IosNative.Scores(Convert.ToBase64String(probe),
                JsonSerializer.Serialize(templates.Select(Convert.ToBase64String).ToArray())))
            .EnumerateArray().Select(e => e.GetDouble()).ToArray();
}
