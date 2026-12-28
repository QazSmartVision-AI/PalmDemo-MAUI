namespace PalmDemo.Services;

/// <summary>A palm found in an image, in image pixels. Usable: the inner side faces the camera.</summary>
public sealed record Palm(double Left, double Top, double Right, double Bottom, bool Usable);

/// <summary>One analyzed photo. Sharpness, template and preview are present when the palm is usable.</summary>
public sealed record Photo(int Width, int Height, Palm? Palm, double Sharpness, byte[]? Template, byte[]? Preview);

/// <summary>One live camera frame.</summary>
public sealed record Frame(int Width, int Height, Palm? Palm, int DetectMs, bool Mirrored);

/// <summary>A frame's template; absent when the frame was less sharp than asked.</summary>
public sealed record Extraction(byte[]? Template, int? ExtractMs);
