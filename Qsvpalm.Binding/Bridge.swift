import Foundation
import UIKit

// C entry points for the .NET MAUI app (IosNative.cs). The work is in QsvpalmBackend and
// QsvpalmCameraController; results cross the boundary as JSON. A failure is {"error": message}.
// Free every returned string with qsvpalm_free.

private let backend = QsvpalmBackend()

private func json(_ object: Any) -> UnsafeMutablePointer<CChar>? {
    guard let data = try? JSONSerialization.data(withJSONObject: object, options: [.fragmentsAllowed]),
          let text = String(data: data, encoding: .utf8) else { return nil }
    return strdup(text)
}

/// Runs a backend call and waits for it. Call from a background thread.
private func wait(_ call: (@escaping QsvpalmBackend.Resolve, @escaping QsvpalmBackend.Reject) -> Void)
    -> UnsafeMutablePointer<CChar>? {
    let done = DispatchSemaphore(value: 0)
    var result: Any = [String: Any]()
    call({ value in
        if let value { result = value }
        done.signal()
    }, { _, message in
        result = ["error": message]
        done.signal()
    })
    done.wait()
    return json(result)
}

@_cdecl("qsvpalm_free")
public func qsvpalm_free(_ value: UnsafeMutableRawPointer?) {
    free(value)
}

@_cdecl("qsvpalm_create")
public func qsvpalm_create(_ license: UnsafePointer<CChar>) -> UnsafeMutablePointer<CChar>? {
    let text = String(cString: license)
    return wait { backend.create(license: text, resolve: $0, reject: $1) }
}

@_cdecl("qsvpalm_analyze")
public func qsvpalm_analyze(_ path: UnsafePointer<CChar>, _ maxEdge: Int32) -> UnsafeMutablePointer<CChar>? {
    let file = String(cString: path)
    return wait { backend.analyzePhoto(path: file, maxEdge: Int(maxEdge), resolve: $0, reject: $1) }
}

@_cdecl("qsvpalm_extract")
public func qsvpalm_extract(_ wantSharpness: Int32, _ minSharpness: Double) -> UnsafeMutablePointer<CChar>? {
    wait { backend.extractFrame(wantSharpness: wantSharpness != 0, minSharpness: minSharpness, resolve: $0, reject: $1) }
}

@_cdecl("qsvpalm_release_frame")
public func qsvpalm_release_frame() {
    backend.releaseFrame()
}

/// templates: a JSON array of base64 templates. Returns a JSON array of scores.
@_cdecl("qsvpalm_scores")
public func qsvpalm_scores(_ probe: UnsafePointer<CChar>, _ templates: UnsafePointer<CChar>) -> UnsafeMutablePointer<CChar>? {
    let first = String(cString: probe)
    let data = Data(String(cString: templates).utf8)
    let list = (try? JSONSerialization.jsonObject(with: data)) as? [String] ?? []
    return wait { backend.scores(probe: first, templates: list, resolve: $0, reject: $1) }
}

// MARK: - Live camera

/// The preview view. The latest frame is kept until C# reads it.
private final class LiveCamera: UIView {
    let controller = QsvpalmCameraController()
    private var latest: NSDictionary?

    override init(frame: CGRect) {
        super.init(frame: frame)
        clipsToBounds = true
        controller.attach(to: self)
        // Both arrive on the main queue.
        controller.onFrame = { [weak self] in self?.latest = $0 }
        controller.onError = { [weak self] in self?.latest = ["error": $0["message"] ?? "The camera failed."] }
    }

    required init?(coder: NSCoder) { fatalError("not used") }

    override func layoutSubviews() {
        super.layoutSubviews()
        controller.layout(bounds: bounds)
    }

    func take() -> NSDictionary? {
        defer { latest = nil }
        return latest
    }
}

private func camera(_ handle: UnsafeMutableRawPointer) -> LiveCamera {
    Unmanaged<LiveCamera>.fromOpaque(handle).takeUnretainedValue()
}

// The camera calls below are made on the main thread.

@_cdecl("qsvpalm_camera_create")
public func qsvpalm_camera_create() -> UnsafeMutableRawPointer {
    let pointer = MainActor.assumeIsolated { Unmanaged.passRetained(LiveCamera(frame: .zero)).toOpaque() }
    return pointer
}

@_cdecl("qsvpalm_camera_start")
public func qsvpalm_camera_start(_ handle: UnsafeMutableRawPointer, _ running: Int32, _ front: Int32) {
    camera(handle).controller.setRunning(running != 0, front: front != 0)
}

@_cdecl("qsvpalm_camera_frame")
public func qsvpalm_camera_frame(_ handle: UnsafeMutableRawPointer) -> UnsafeMutablePointer<CChar>? {
    MainActor.assumeIsolated { camera(handle).take() }.flatMap { json($0) }
}

@_cdecl("qsvpalm_camera_close")
public func qsvpalm_camera_close(_ handle: UnsafeMutableRawPointer) {
    let live = Unmanaged<LiveCamera>.fromOpaque(handle).takeRetainedValue()
    live.controller.onFrame = nil
    live.controller.onError = nil
    live.controller.setRunning(false, front: false)
}
