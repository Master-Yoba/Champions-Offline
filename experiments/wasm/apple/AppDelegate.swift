import UIKit
import Capacitor
import WebKit
import Network

// A stable, loopback-only origin keeps IndexedDB and Cache Storage across launches
// and lets WKWebView load the two WASM runtimes and their module worker over HTTP.
private final class BoardServer {
    private let listener: NWListener
    private let queue = DispatchQueue(label: "org.championsoffline.assets", attributes: .concurrent)
    private let root: URL
    private let types = [
        "js": "text/javascript", "mjs": "text/javascript", "wasm": "application/wasm",
        "css": "text/css", "html": "text/html", "json": "application/json",
        "svg": "image/svg+xml", "png": "image/png", "webp": "image/webp", "jpg": "image/jpeg",
        "woff2": "font/woff2", "woff": "font/woff", "webmanifest": "application/manifest+json"
    ]

    init() throws {
        root = Bundle.main.bundleURL.appendingPathComponent("public", isDirectory: true)
        let parameters = NWParameters.tcp
        parameters.requiredInterfaceType = .loopback
        parameters.allowLocalEndpointReuse = true
        listener = try NWListener(using: parameters, on: 43872)
    }

    func start(completion: @escaping (String?) -> Void) {
        listener.stateUpdateHandler = { state in
            switch state {
            case .ready: DispatchQueue.main.async { completion(nil) }
            case .failed(let error): DispatchQueue.main.async { completion(error.localizedDescription) }
            default: break
            }
        }
        listener.newConnectionHandler = { [weak self] connection in
            guard let self else { connection.cancel(); return }
            connection.start(queue: self.queue)
            self.receive(connection, Data())
        }
        listener.start(queue: queue)
    }

    private func receive(_ connection: NWConnection, _ partial: Data) {
        connection.receive(minimumIncompleteLength: 1, maximumLength: 16384) { [weak self] data, _, done, error in
            guard let self, let data, error == nil, !data.isEmpty, partial.count + data.count <= 32768
                else { connection.cancel(); return }
            let bytes = partial + data
            let headers = String(decoding: bytes, as: UTF8.self)
            guard headers.contains("\r\n\r\n") else {
                if done { connection.cancel() } else { self.receive(connection, bytes) }
                return
            }
            let words = headers.components(separatedBy: "\r\n")[0].split(separator: " ")
            guard words.count == 3, words[0] == "GET",
                  headers.lowercased().contains("\r\nhost: 127.0.0.1:43872\r\n"),
                  let path = words[1].split(separator: "?").first?.removingPercentEncoding,
                  path.hasPrefix("/"), !path.contains(".."), !path.contains("\0")
                else { connection.cancel(); return }
            let file = self.root.appendingPathComponent(path == "/" ? "index.html" : String(path.dropFirst()))
            let body = try? Data(contentsOf: file, options: .mappedIfSafe)
            let status = body == nil ? "404 Not Found" : "200 OK"
            let mime = self.types[file.pathExtension.lowercased()] ?? "application/octet-stream"
            var response = Data("HTTP/1.1 \(status)\r\nContent-Type: \(mime)\r\nContent-Length: \(body?.count ?? 0)\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n".utf8)
            if let body { response.append(body) }
            connection.send(content: response, contentContext: .finalMessage, isComplete: true,
                            completion: .contentProcessed { _ in connection.cancel() })
        }
    }
}

#if targetEnvironment(simulator)
private final class TestBoard: CAPBridgeViewController, WKScriptMessageHandler {
    override func webView(with frame: CGRect, configuration: WKWebViewConfiguration) -> WKWebView {
        let controller = configuration.userContentController
        controller.add(self, name: "boardTest")
        let script = String(decoding: Data(base64Encoded: "SIMULATOR_SCRIPT")!, as: UTF8.self)
        controller.addUserScript(WKUserScript(source: script, injectionTime: .atDocumentStart, forMainFrameOnly: true))
        return super.webView(with: frame, configuration: configuration)
    }

    func userContentController(_ userContentController: WKUserContentController, didReceive message: WKScriptMessage) {
        guard let result = message.body as? String else { return }
        let url = FileManager.default.urls(for: .documentDirectory, in: .userDomainMask)[0]
            .appendingPathComponent("board-test.txt")
        try? result.write(to: url, atomically: true, encoding: .utf8)
    }
}
#endif

@main
class AppDelegate: UIResponder, UIApplicationDelegate {
    var window: UIWindow?
    private var server: BoardServer?

    func application(_ application: UIApplication, didFinishLaunchingWithOptions options: [UIApplication.LaunchOptionsKey: Any]?) -> Bool {
        let window = UIWindow(frame: UIScreen.main.bounds)
        self.window = window
        let container = UIViewController()
        container.view.backgroundColor = UIColor(red: 0.08, green: 0.13, blue: 0.21, alpha: 1)
        window.rootViewController = container
        window.makeKeyAndVisible()
        do {
            let server = try BoardServer()
            self.server = server
            server.start { error in
                if let error { self.showFailure(error); return }
                guard container.children.isEmpty else { return }
                let board: CAPBridgeViewController
                #if targetEnvironment(simulator)
                board = CommandLine.arguments.contains("--self-test") ? TestBoard() : CAPBridgeViewController()
                #else
                board = CAPBridgeViewController()
                #endif
                container.addChild(board)
                let view = board.view!
                container.view.addSubview(view)
                view.translatesAutoresizingMaskIntoConstraints = false
                let area = container.view.safeAreaLayoutGuide
                NSLayoutConstraint.activate([
                    view.leadingAnchor.constraint(equalTo: area.leadingAnchor),
                    view.trailingAnchor.constraint(equalTo: area.trailingAnchor),
                    view.topAnchor.constraint(equalTo: area.topAnchor),
                    view.bottomAnchor.constraint(equalTo: area.bottomAnchor)
                ])
                board.didMove(toParent: container)
            }
        } catch { showFailure(error.localizedDescription) }
        return true
    }

    private func showFailure(_ reason: String) {
        let alert = UIAlertController(title: "Could not start the offline board", message: reason, preferredStyle: .alert)
        alert.addAction(UIAlertAction(title: "Close", style: .default))
        window?.rootViewController?.present(alert, animated: true)
    }
}
