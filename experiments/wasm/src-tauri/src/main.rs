#![cfg_attr(not(debug_assertions), windows_subsystem = "windows")]

use std::{net::TcpListener, sync::Arc, thread};
use tauri::{webview::NewWindowResponse, WebviewUrl, WebviewWindowBuilder};
use tiny_http::{Header, Method, Response, Server, StatusCode};

// IndexedDB and Cache Storage are origin-scoped. Never silently change the port
// or open a window against another process if the normal port is occupied.
const BOARD_PORT: u16 = 43871;
const ART_RELEASE: &str = "https://github.com/Master-Yoba/Champions-Offline/releases/tag/assets-v2";

fn serve(app: tauri::AppHandle, server: Arc<Server>, host: String, testing: bool) {
    let assets = app.asset_resolver();
    for request in server.incoming_requests() {
        let local = request.headers().iter().any(|header| {
            header.field.equiv("Host") && header.value.as_str() == host
        });
        if !local || request.method() != &Method::Get {
            let _ = request.respond(Response::empty(StatusCode(403)));
            continue;
        }
        let path = request.url().split('?').next().unwrap_or("/");
        if testing && (path == "/" || path.ends_with(".js") || path.ends_with("Board.wasm")) {
            eprintln!("Serving {path}");
        }
        if testing && path.starts_with("/__smoke/") {
            let result = path.trim_start_matches("/__smoke/");
            eprintln!("Self-test: {result}");
            let ok = result == "passed";
            let written = std::fs::write("desktop-smoke.txt", result).is_ok();
            let _ = request.respond(Response::empty(StatusCode(204)));
            app.exit(if ok && written { 0 } else { 1 });
            break;
        }
        if path.starts_with("/api/") || path.starts_with("/gamehub") || path.starts_with("/__") {
            let _ = request.respond(Response::empty(StatusCode(404)));
            continue;
        }
        let Some(asset) = assets.get(path.to_string()) else {
            let _ = request.respond(Response::empty(StatusCode(404)));
            continue;
        };
        let mime = match path.rsplit('.').next() {
            Some("wasm") => "application/wasm",
            Some("js" | "mjs") => "text/javascript",
            Some("dll" | "dat" | "pdb") => "application/octet-stream",
            _ => &asset.mime_type,
        };
        let content_type = Header::from_bytes("Content-Type", mime).unwrap();
        let response = Response::from_data(asset.bytes)
            .with_header(content_type)
            .with_header(Header::from_bytes("Cache-Control", "no-store").unwrap())
            .with_header(Header::from_bytes("X-Frame-Options", "DENY").unwrap());
        let _ = request.respond(response);
    }
}

fn main() {
    let testing = std::env::args().any(|arg| arg == "--self-test");
    tauri::Builder::default()
        .setup(move |app| {
            let listener = TcpListener::bind(("127.0.0.1", if testing { 0 } else { BOARD_PORT }))?;
            let host = listener.local_addr()?.to_string();
            let url: tauri::Url = format!("http://{host}/").parse()?;
            let origin = url.origin();
            let server = Server::from_listener(listener, None)
                .map_err(|error| std::io::Error::other(error.to_string()))?;
            // Blazor and the worker request large assets concurrently. A slow
            // socket must not stall every other request during startup.
            let server = Arc::new(server);
            for _ in 0..4 {
                let handle = app.handle().clone();
                let server = Arc::clone(&server);
                let host = host.clone();
                thread::spawn(move || serve(handle, server, host, testing));
            }
            if testing {
                eprintln!("Opening desktop self-test window at {url}");
            }
            let mut window = WebviewWindowBuilder::new(app, "main", WebviewUrl::External(url))
                .title("Champions Offline")
                .inner_size(1360.0, 900.0)
                .min_inner_size(800.0, 560.0)
                .on_navigation(move |next| next.origin() == origin)
                .on_new_window(|target, _| {
                    if target.as_str() == ART_RELEASE {
                        let _ = open::that(ART_RELEASE);
                    }
                    NewWindowResponse::Deny
                });
            if testing {
                let smoke = if cfg!(all(target_os = "macos", target_arch = "x86_64")) {
                    concat!("window.__boardTestTimeoutMs = 300000;", include_str!("smoke.js"))
                } else {
                    include_str!("smoke.js")
                };
                window = window
                    .on_document_title_changed(|_, title| eprintln!("WebView: {title}"))
                    .initialization_script(smoke);
            }
            let main = window.build()?;
            if testing {
                main.set_focus()?;
                eprintln!("Window ready");
            }
            Ok(())
        })
        .run(tauri::generate_context!())
        .expect("Could not start Champions Offline. Close other instances and retry.");
}
