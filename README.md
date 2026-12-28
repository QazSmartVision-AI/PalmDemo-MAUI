<div align="center">

<img src="https://github.com/user-attachments/assets/68c41b0f-2298-420b-b847-31165faaa502" alt="QazSmartVision.AI" width="480">

# Palm SDK — .NET MAUI samples

**Palm detection and palm recognition for .NET MAUI, on Android and iOS.**<br>
Everything runs on the device, with no network connection.

![Android 7.0+](https://img.shields.io/badge/Android-7.0%2B-3DDC84?logo=android&logoColor=white)
![iOS 16+](https://img.shields.io/badge/iOS-16%2B-000000?logo=apple&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![On-device](https://img.shields.io/badge/runs-100%25%20on--device-success)

[Screenshots and video](#sample-app-screenshots-and-video) · [Sample app](#sample-app) · [.NET MAUI binding](#net-maui-binding) · [Requirements](#requirements) · [Build and run](#build-and-run) · [Licenses](#licenses)

</div>

## Sample app screenshots and video

<p align="center">
  <a href="https://pub-61ba5c5d7d794c4bbe52260a9e3aec89.r2.dev/palm-sdk/phone-demo.mp4"><img src="https://github.com/user-attachments/assets/fe3457bd-76e6-4989-a06f-10ed3e4cf421" width="280" alt="Palm Demo enrolling a palm and identifying it with the live camera"></a><br>
  <em>Recorded on an iPhone with the iOS sample app. <a href="https://pub-61ba5c5d7d794c4bbe52260a9e3aec89.r2.dev/palm-sdk/phone-demo.mp4">Watch the full video</a>.</em>
</p>

<p align="center">
  <a href="https://github.com/user-attachments/assets/79f4c765-9e09-49e2-beef-a8818319edcb"><img src="https://github.com/user-attachments/assets/79f4c765-9e09-49e2-beef-a8818319edcb" width="24%" alt="Palm Demo home screen with enroll, identify, enrolled palms and Quickstart options"></a>
  <a href="https://github.com/user-attachments/assets/74a17a93-7dfc-4c7c-bde0-12e4554f7174"><img src="https://github.com/user-attachments/assets/74a17a93-7dfc-4c7c-bde0-12e4554f7174" width="24%" alt="Enrolling a palm from the live camera, with the palm outlined in the frame"></a>
  <a href="https://github.com/user-attachments/assets/37bf2b6a-9cd1-47a5-9a75-0536285664dc"><img src="https://github.com/user-attachments/assets/37bf2b6a-9cd1-47a5-9a75-0536285664dc" width="24%" alt="Live camera identifying an enrolled palm with a match score of 0.86"></a>
  <a href="https://github.com/user-attachments/assets/7c96e9cc-be2a-4f9b-b5bc-7a8fc932465b"><img src="https://github.com/user-attachments/assets/7c96e9cc-be2a-4f9b-b5bc-7a8fc932465b" width="24%" alt="Photo identified as an enrolled person with a match score of 0.92"></a><br>
  <em>Home, live enrollment, live identification, and identification from a photo.</em>
</p>

## Sample app

This repository contains the Palm SDK binding (`Qsvpalm.Binding/`) and the sample app (`palm_demo/`).

```text
PalmDemo-MAUI/
├── palm_demo/                        Palm Demo sample, with the in-app Quickstart (C#)
├── Qsvpalm.Binding/                  Android AAR binding, and Swift bridge to the iOS XCFramework
└── Qsv.props                         shared build settings
```

- **Palm Demo:** enroll palms from the photo library or the live camera, identify from a photo or
  the live camera, and browse or delete enrolled palms.

The live camera has two modes. **Stop on match** (the default) stops as soon as an enrolled person
is recognized. **Real-time** keeps identifying. When enrolling, the app asks for the whole palm in
the center of the frame and rejects cut-off or blurred scans.

## .NET MAUI binding

`Qsvpalm.Binding` is the same Palm SDK as the native Android and iOS libraries, packaged for .NET MAUI. It uses the same models, the same license and the same templates. Only the calls are different: C# instead of Kotlin or Swift. For the SDK itself, see the [SDK README](https://github.com/QazSmartVision-AI/PalmSDK-Android-iOS#readme).

### Add the package

Copy into your solution:

- `Qsvpalm.Binding/` and `Qsv.props`
- from `palm_demo/`: `GlobalUsings.cs`, `Services/PalmService.cs`, `Services/Models.cs`, `Services/Config.cs` and `Platforms/*/PalmService.*.cs`
- for the live camera, also `Controls/PalmCameraView.cs` and `Platforms/*/PalmCameraViewHandler.cs`

Reference the binding for Android, and import `Qsvpalm.Binding/Ios.targets` for iOS, as [palm_demo.csproj](palm_demo/palm_demo.csproj) does.

### Platform setup

In your `.csproj`, set `SupportedOSPlatformVersion` to at least 24.0 for Android and 16.0 for iOS. New MAUI projects start lower.

- **Android:** set `AndroidStripNativeLibraries` to `false`.
- **iOS:** add the usage descriptions to `Info.plist`, for the live camera and for picking photos:

  ```xml
  <key>NSCameraUsageDescription</key>
  <string>The camera reads palms in live view.</string>
  <key>NSPhotoLibraryUsageDescription</key>
  <string>Pick palm photos to enroll or identify.</string>
  ```

### Use it

Load the SDK once. Loading it checks the license and loads the models.

```csharp
await PalmService.LoadAsync();                        // throws if the license can't be used

var photo = await PalmService.AnalyzeAsync(path);
if (photo.Palm?.Usable == true)
{
    var template = photo.Template!;                   // 512 bytes
    var score = await PalmService.VerifyAsync(template, enrolledTemplate);
    var samePalm = score > 0.71;
}
```

To compare one template with many, use `PalmService.ScoresAsync(template, enrolledTemplates)`.

On Android, make every model call on one dedicated thread, as `Platforms/Android/PalmService.Android.cs` does. Without this, the app could abort while the camera was running.

### Live camera

`PalmCameraView` shows the camera on Android and iOS and raises one frame at a time. Register its handler in `MauiProgram.cs`:

```csharp
builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<PalmCameraView, PalmCameraViewHandler>());
```

Then add the view to a page. Call `ExtractFrameAsync` for the frame's template, and `ReleaseFrame` for the next one:

```csharp
var camera = new PalmCameraView { Front = false };
camera.FrameReceived += async (_, frame) =>
{
    if (frame.Palm?.Usable == true)
    {
        var extraction = await PalmService.ExtractFrameAsync();
        // compare extraction.Template
    }
    PalmService.ReleaseFrame();
};
camera.Failed += (_, message) => Console.WriteLine(message);
Content = camera;
```

The sample app's [camera page](palm_demo/Pages/CameraPage.cs) does this.

### Errors

If the license check fails, `PalmService.LoadAsync` throws, and the exception's message tells you why: the license is missing or malformed, is for another platform, doesn't include Palm, doesn't cover this app's ID, or has expired.

## Requirements

- .NET 10 SDK with the `maui-android` and `maui-ios` workloads
- For iOS, a Mac with Xcode
- A device with Android 7.0 (API 24) or later, or iOS 16 or later

The SDK runs on Android (arm64-v8a, armeabi-v7a, x86, x86_64), iOS devices (arm64) and the iOS Simulator (arm64).
The x86 and x86_64 libraries have not been tested yet. The live camera needs a real device.

## Build and run

1. Clone the repository.
2. For Android, connect a device and run:

   ```sh
   cd palm_demo
   dotnet build -f net10.0-android -p:QsvPlatform=android -t:Run
   ```

3. For the iOS Simulator:

   ```sh
   cd palm_demo
   dotnet build -f net10.0-ios -p:QsvPlatform=ios -p:RuntimeIdentifier=iossimulator-arm64 -t:Run
   ```

For an iPhone, use `-p:RuntimeIdentifier=ios-arm64` with your signing identity.

The included licenses cover the application ID and bundle identifier
`ai.qazsmartvision.palmdemo`. For your own, [request a license](#licenses). A bundle identifier can
belong to only one Apple team, so if Xcode cannot register it for yours, use your own.

## Licenses

The SDK needs a license to run. Pass it as a string that starts with `QSVL1.`. A license is for one
platform and covers the application IDs or bundle identifiers it names, so Android and iOS each need
their own. The sample app includes development licenses (`palm_demo/Services/Config.cs`), valid through
December 31, 2027, which do not unlock your own app.

### Get a license

**Free 30-day trial (self-service).** Sign up at the [License Portal](https://lic.qazsmartvision.com/)
with your company name and work email. The sign-in code arrives by email. Then:

1. Choose **Palm SDK** and **Android** or **iOS**.
2. Enter your application ID or bundle identifier, for example `com.yourcompany.yourapp`. You can
   enter several, one per line or separated by commas, or a prefix ending in `.*` to cover every
   identifier under it.
3. Click **Generate trial license**. The key appears in a dialog. Copy it, and it stays under
   **License history**. Download the `.txt` file if you prefer.

iOS bundle identifiers use letters, digits, hyphens and dots, and must not contain underscores.

**Perpetual license (paid).** For a license with no expiry date, or for longer terms, email
[info@qazsmartvision.com](mailto:info@qazsmartvision.com) with your company, the platforms you need,
and your application IDs. Our team issues the license after payment.

The SDK includes ncnn (BSD-3-Clause), and OpenMP on iOS.

## Support

Questions about the SDK, licenses or the sample: [info@qazsmartvision.com](mailto:info@qazsmartvision.com).
