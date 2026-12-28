namespace PalmDemo.Services;

/// <summary>Settings shared by the screens.</summary>
public static class Config
{
    // Palm SDK development licenses for this app (ai.qazsmartvision.palmdemo), valid through
    // 2027-12-31. A license is tied to one platform and app ID.
#if ANDROID
    public const string License =
        "QSVL1.bGljZW5zZWU9UWF6U21hcnRWaXNpb24gUGFsbSBEZW1vCnByb2R1Y3Q9cGFsbQpwbGF0Zm9ybT1hbmRyb2lkCmFwcD1haS5xYXpzbWFydHZpc2lvbi5wYWxtZGVtbwpleHBpcmVzPTIwMjctMTItMzEK.YWEEPK7xSbmdjr3FUkGfXWb3MCJXFbao5f8G/YaEpcM+dGNYGTZ29UBArTZgDXmWit0eTgLweLxQ+uOTYPk5BQ==";
#else
    public const string License =
        "QSVL1.bGljZW5zZWU9UWF6U21hcnRWaXNpb24gUGFsbSBEZW1vCnByb2R1Y3Q9cGFsbQpwbGF0Zm9ybT1pb3MKYXBwPWFpLnFhenNtYXJ0dmlzaW9uLnBhbG1kZW1vCmV4cGlyZXM9MjAyNy0xMi0zMQo=.Oga+opI2jXA/6Ljy1U8XwWbrOugVrr/Hko/Uv9wojTMDc5gu5SC8yZTYnzFbojDr1cEmaXHHvwjNsw5fxFMDCw==";
#endif

    /// <summary>Number of candidates shown on the identify screen.</summary>
    public const int TopMatches = 3;
    /// <summary>Photos are downscaled to this longest edge before analysis.</summary>
    public const int MaxImageEdge = 1600;
    /// <summary>Scores above this are the same palm.</summary>
    public const double MatchThreshold = 0.71;
    /// <summary>Enrollment rejects palms blurrier than this.</summary>
    public const double MinSharpness = 0.4;
}
