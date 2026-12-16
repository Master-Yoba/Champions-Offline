using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace MarvelChampions.Offline.Launcher;

internal sealed class MainWindow : Window
{
    private const string DefaultAssetsUrl = "https://github.com/Master-Yoba/Champions-Offline/releases/download/assets-v1/champions-offline-card-assets-v1.zip";

    private readonly string _packageRoot;
    private readonly string _saveDir;
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(2) };
    private readonly HttpClient _downloadHttp = new() { Timeout = Timeout.InfiniteTimeSpan };

    private readonly TextBlock _statusText;
    private readonly TextBlock _urlText;
    private readonly TextBlock _assetStatusText;
    private readonly ProgressBar _assetProgress;
    private readonly TextBox _portBox;
    private readonly CheckBox _lanCheck;
    private readonly CheckBox _autoOpenCheck;
    private readonly Button _startStopBtn;
    private readonly Button _openBrowserBtn;
    private readonly Button _copyUrlBtn;
    private readonly Button _verifyBtn;
    private readonly Button _downloadBtn;
    private readonly Button _importZipBtn;
    private readonly Button _openSavesBtn;
    private readonly TextBlock _headerTitle;
    private readonly TextBlock _headerSubtitle;
    private readonly TextBlock _statusLabel;
    private readonly TextBlock _portLabel;
    private readonly TextBlock _langLabel;
    private readonly ComboBox _langCombo;
    private readonly TextBox _logBox;

    private string _uiLang = "en";
    private Dictionary<string, string> _i18n = new(StringComparer.Ordinal);
    private Process? _hostProcess;
    private CancellationTokenSource? _startCts;
    private CancellationTokenSource? _downloadCts;
    private bool _assetBusy;

    public MainWindow()
    {
        _packageRoot = ResolvePackageRoot();
        _saveDir = ResolveSaveDir();

        Title = "Marvel Champions: Offline Edition";
        try
        {
            using var iconStream = typeof(MainWindow).Assembly.GetManifestResourceStream("MarvelChampions.Offline.Launcher.Assets.app-icon.png");
            if (iconStream is not null)
                Icon = new WindowIcon(iconStream);
        }
        catch { }
        Width = 640;
        Height = 600;
        MinWidth = 540;
        MinHeight = 520;
        CanResize = true;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        _statusText = new TextBlock
        {
            Text = "Stopped",
            FontWeight = FontWeight.SemiBold,
            Foreground = Brushes.LightGray,
            VerticalAlignment = VerticalAlignment.Center
        };

        _urlText = new TextBlock
        {
            Text = "",
            FontFamily = new FontFamily("monospace"),
            Foreground = Brushes.DeepSkyBlue,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        _portBox = new TextBox
        {
            Text = Environment.GetEnvironmentVariable("PORT") ?? "4174",
            Width = 90,
            VerticalAlignment = VerticalAlignment.Center
        };
        _portBox.TextChanged += (_, _) => UpdateUrlPreview();

        _lanCheck = new CheckBox
        {
            Content = "Allow LAN access (serve on 0.0.0.0)",
            IsChecked = false,
            VerticalAlignment = VerticalAlignment.Center
        };
        _lanCheck.IsCheckedChanged += (_, _) => UpdateUrlPreview();

        _autoOpenCheck = new CheckBox
        {
            Content = "Open browser automatically when started",
            IsChecked = true,
            VerticalAlignment = VerticalAlignment.Center
        };

        _startStopBtn = new Button
        {
            Content = "Start Game",
            MinWidth = 130,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            FontWeight = FontWeight.SemiBold
        };
        _startStopBtn.Click += async (_, _) => await ToggleServerAsync();

        _openBrowserBtn = new Button
        {
            Content = "Open in Browser",
            IsEnabled = false
        };
        _openBrowserBtn.Click += (_, _) => OpenUrl(GetLocalUrl());

        _copyUrlBtn = new Button
        {
            Content = "Copy URL"
        };
        _copyUrlBtn.Click += async (_, _) => await CopyUrlAsync();

        _openSavesBtn = new Button { Content = "Open Saves Folder" };
        _openSavesBtn.Click += (_, _) =>
        {
            Directory.CreateDirectory(_saveDir);
            OpenPath(_saveDir);
        };

        _assetStatusText = new TextBlock
        {
            Text = "Checking card assets...",
            TextWrapping = TextWrapping.Wrap
        };

        _assetProgress = new ProgressBar
        {
            Minimum = 0,
            Maximum = 100,
            Value = 0,
            Height = 8,
            IsVisible = false
        };

        _verifyBtn = new Button { Content = "Verify Card Assets" };
        _verifyBtn.Click += async (_, _) => await VerifyAssetsAsync();

        _downloadBtn = new Button { Content = "Download Card Assets" };
        _downloadBtn.Click += async (_, _) => await DownloadAssetsAsync();

        _importZipBtn = new Button { Content = "Import Assets Zip..." };
        _importZipBtn.Click += async (_, _) => await ImportAssetsZipAsync();

        _logBox = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("monospace"),
            FontSize = 12,
            Height = 160
        };

        _headerTitle = new TextBlock
        {
            Text = "Marvel Champions: Offline Edition",
            FontSize = 20,
            FontWeight = FontWeight.Bold
        };
        _headerSubtitle = new TextBlock
        {
            Text = "Local server launcher, card asset verifier, and LAN sharing",
            Opacity = 0.72,
            FontSize = 12
        };
        _langLabel = new TextBlock
        {
            Text = "Language:",
            Opacity = 0.72,
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center
        };
        _langCombo = new ComboBox
        {
            ItemsSource = new[] { "English", "Русский" },
            SelectedIndex = 0,
            MinWidth = 105,
            VerticalAlignment = VerticalAlignment.Center
        };
        _langCombo.SelectionChanged += (_, _) =>
        {
            var next = _langCombo.SelectedIndex == 1 ? "ru" : "en";
            if (next != _uiLang) ApplyLanguage(next, persist: true);
        };
        _statusLabel = new TextBlock { Text = "Status:", Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center };
        _portLabel = new TextBlock { Text = "Port:", VerticalAlignment = VerticalAlignment.Center };

        var header = new DockPanel
        {
            LastChildFill = true,
            Children =
            {
                DockRight(new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 6,
                    VerticalAlignment = VerticalAlignment.Center,
                    Children = { _langLabel, _langCombo }
                }),
                new StackPanel
                {
                    Spacing = 2,
                    Children = { _headerTitle, _headerSubtitle }
                }
            }
        };

        var serverCard = MakeSection("Game Server", new StackPanel
        {
            Spacing = 10,
            Children =
            {
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 10,
                    Children = { _startStopBtn, _openBrowserBtn, _statusLabel, _statusText }
                },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 12,
                    Children =
                    {
                        _portLabel,
                        _portBox,
                        _lanCheck
                    }
                },
                _autoOpenCheck,
                new DockPanel
                {
                    LastChildFill = true,
                    Children =
                    {
                        DockRight(new StackPanel
                        {
                            Orientation = Orientation.Horizontal,
                            Spacing = 8,
                            Children = { _copyUrlBtn, _openSavesBtn }
                        }),
                        _urlText
                    }
                }
            }
        });

        var assetsCard = MakeSection("Card Assets", new StackPanel
        {
            Spacing = 8,
            Children =
            {
                _assetStatusText,
                _assetProgress,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 10,
                    Children = { _verifyBtn, _downloadBtn, _importZipBtn }
                }
            }
        });

        var logCard = MakeSection("Server Output", _logBox);

        Content = new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(18),
                Spacing = 14,
                Children = { header, serverCard, assetsCard, logCard }
            }
        };

        Closing += (_, _) =>
        {
            _downloadCts?.Cancel();
            StopHostProcess();
        };
        Opened += (_, _) =>
        {
            LoadSavedLanguage();
            UpdateUrlPreview();
            QuickCheckAssets();
        };
    }

    private string Tr(string key, string fallback) => _i18n.TryGetValue(key, out var val) && !string.IsNullOrEmpty(val) ? val : fallback;

    private void LoadSavedLanguage()
    {
        try
        {
            var langFile = Path.Combine(_saveDir, "launcher-lang.txt");
            var saved = File.Exists(langFile) ? File.ReadAllText(langFile).Trim().ToLowerInvariant() : "en";
            if (saved != "ru") saved = "en";
            _langCombo.SelectedIndex = saved == "ru" ? 1 : 0;
            ApplyLanguage(saved, persist: false);
        }
        catch { }
    }

    private void ApplyLanguage(string lang, bool persist)
    {
        _uiLang = lang == "ru" ? "ru" : "en";
        _i18n = new Dictionary<string, string>(StringComparer.Ordinal);
        if (_uiLang != "en")
        {
            try
            {
                var path = Path.Combine(_packageRoot, "content", "i18n", _uiLang, "ui.json");
                if (File.Exists(path))
                {
                    using var doc = JsonDocument.Parse(File.ReadAllBytes(path));
                    if (doc.RootElement.TryGetProperty("launcher", out var section) && section.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var prop in section.EnumerateObject())
                        {
                            if (prop.Value.ValueKind == JsonValueKind.String)
                                _i18n[prop.Name] = prop.Value.GetString()!;
                        }
                    }
                }
            }
            catch { }
        }
        if (persist)
        {
            try
            {
                Directory.CreateDirectory(_saveDir);
                File.WriteAllText(Path.Combine(_saveDir, "launcher-lang.txt"), _uiLang);
            }
            catch { }
        }

        Title = Tr("title", "Marvel Champions: Offline Edition");
        _headerTitle.Text = Tr("title", "Marvel Champions: Offline Edition");
        _headerSubtitle.Text = Tr("subtitle", "Local server launcher, card asset verifier, and LAN sharing");
        _langLabel.Text = Tr("language", "Language:");
        _statusLabel.Text = Tr("status", "Status:");
        _portLabel.Text = Tr("port", "Port:");
        _lanCheck.Content = Tr("lanAccess", "Allow LAN access (serve on 0.0.0.0)");
        _autoOpenCheck.Content = Tr("autoOpen", "Open browser automatically when started");
        if (_hostProcess is null)
        {
            _statusText.Text = Tr("stopped", "Stopped");
            _startStopBtn.Content = Tr("startServer", "Start Game");
        }
        else
        {
            _startStopBtn.Content = Tr("stopServer", "Stop Server");
        }
        _openBrowserBtn.Content = Tr("openBrowser", "Open in Browser");
        _copyUrlBtn.Content = Tr("copyUrl", "Copy URL");
        _openSavesBtn.Content = Tr("openSaves", "Open Saves Folder");
        _verifyBtn.Content = Tr("verifyAssets", "Verify Card Assets");
        _downloadBtn.Content = Tr("downloadAssets", "Download Card Assets");
        _importZipBtn.Content = Tr("importZip", "Import Assets Zip...");
    }

    private static Control DockRight(Control c)
    {
        DockPanel.SetDock(c, Dock.Right);
        return c;
    }

    private static Border MakeSection(string title, Control body)
    {
        return new Border
        {
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14),
            Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            Child = new StackPanel
            {
                Spacing = 10,
                Children =
                {
                    new TextBlock { Text = title, FontWeight = FontWeight.SemiBold, FontSize = 14 },
                    body
                }
            }
        };
    }

    private static string ResolvePackageRoot()
    {
        var baseDir = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        // If launcher sits in app/ or launcher/, walk up to find content/supported.json
        var dir = new DirectoryInfo(baseDir);
        for (var i = 0; i < 4 && dir is not null; i++)
        {
            if (File.Exists(Path.Combine(dir.FullName, "content", "supported.json")))
                return dir.FullName;
            dir = dir.Parent;
        }
        return baseDir;
    }

    private static string ResolveSaveDir()
    {
        var env = Environment.GetEnvironmentVariable("MC_DATA_DIR");
        if (!string.IsNullOrWhiteSpace(env)) return env;
        if (OperatingSystem.IsWindows())
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "champions-offline");
        if (OperatingSystem.IsMacOS())
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support", "champions-offline");
        var xdg = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (!string.IsNullOrWhiteSpace(xdg))
            return Path.Combine(xdg, "champions-offline");
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "state", "champions-offline");
    }

    private int GetPort()
    {
        return int.TryParse(_portBox.Text?.Trim(), out var p) && p is >= 1024 and <= 65535 ? p : 4174;
    }

    private string GetLocalUrl() => $"http://127.0.0.1:{GetPort()}/?ui=v2";

    private string GetDisplayUrl()
    {
        var port = GetPort();
        if (_lanCheck.IsChecked == true)
        {
            var lanIp = GetLanIpAddress();
            if (!string.IsNullOrEmpty(lanIp))
                return $"http://{lanIp}:{port}/?ui=v2";
        }
        return $"http://127.0.0.1:{port}/?ui=v2";
    }

    private void UpdateUrlPreview()
    {
        var url = GetDisplayUrl();
        _urlText.Text = _lanCheck.IsChecked == true ? $"LAN URL: {url}" : $"Local URL: {url}";
    }

    private static string? GetLanIpAddress()
    {
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                foreach (var addr in ni.GetIPProperties().UnicastAddresses)
                {
                    if (addr.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(addr.Address))
                        return addr.Address.ToString();
                }
            }
        }
        catch { }
        return null;
    }

    private async Task CopyUrlAsync()
    {
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is not null)
        {
            await clipboard.SetTextAsync(GetDisplayUrl());
            AppendLog($"Copied URL to clipboard: {GetDisplayUrl()}");
        }
    }

    private void QuickCheckAssets()
    {
        var mapPath = Path.Combine(_packageRoot, "assets", "mvp", "asset-map.json");
        if (!File.Exists(mapPath))
        {
            _assetStatusText.Text = "asset-map.json not found in package root.";
            _assetStatusText.Foreground = Brushes.OrangeRed;
            return;
        }
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(mapPath));
            var resources = doc.RootElement.GetProperty("resources");
            int total = 0, present = 0;
            foreach (var row in resources.EnumerateArray())
            {
                total++;
                var rel = row.GetProperty("path").GetString()!;
                if (File.Exists(Path.Combine(_packageRoot, rel))) present++;
            }
            if (present == total)
            {
                _assetStatusText.Text = $"All {total:N0} card assets are present. Click 'Verify Card Assets' to check SHA-256 hashes.";
                _assetStatusText.Foreground = Brushes.LightGreen;
            }
            else
            {
                _assetStatusText.Text = $"Card assets incomplete: {present:N0} / {total:N0} present. Click 'Download Card Assets' or 'Import Assets Zip...' to install.";
                _assetStatusText.Foreground = Brushes.Gold;
            }
        }
        catch (Exception ex)
        {
            _assetStatusText.Text = $"Failed to read asset-map.json: {ex.Message}";
            _assetStatusText.Foreground = Brushes.OrangeRed;
        }
    }

    private void SetAssetControlsBusy(bool busy, bool downloading = false)
    {
        _assetBusy = busy;
        _verifyBtn.IsEnabled = !busy;
        _importZipBtn.IsEnabled = !busy;
        _downloadBtn.IsEnabled = !busy || downloading;
        _downloadBtn.Content = downloading ? "Cancel Download" : "Download Card Assets";
        _assetProgress.IsVisible = busy;
        if (!busy) _assetProgress.Value = 0;
    }

    private async Task VerifyAssetsAsync()
    {
        if (_assetBusy) return;
        SetAssetControlsBusy(true);

        try
        {
            var mapPath = Path.Combine(_packageRoot, "assets", "mvp", "asset-map.json");
            if (!File.Exists(mapPath))
            {
                _assetStatusText.Text = "asset-map.json not found.";
                _assetStatusText.Foreground = Brushes.OrangeRed;
                return;
            }

            var rows = await Task.Run(() =>
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(mapPath));
                return doc.RootElement.GetProperty("resources").EnumerateArray()
                    .Select(r => (
                        Path: r.GetProperty("path").GetString()!,
                        Bytes: r.GetProperty("bytes").GetInt64(),
                        Sha256: r.GetProperty("sha256").GetString()!))
                    .ToList();
            });

            int total = rows.Count;
            int missing = 0;
            int corrupt = 0;
            int checkedCount = 0;

            await Task.Run(() =>
            {
                foreach (var row in rows)
                {
                    var full = Path.Combine(_packageRoot, row.Path);
                    if (!File.Exists(full))
                    {
                        missing++;
                    }
                    else
                    {
                        var info = new FileInfo(full);
                        if (info.Length != row.Bytes)
                        {
                            corrupt++;
                        }
                        else
                        {
                            using var s = File.OpenRead(full);
                            var hash = Convert.ToHexStringLower(SHA256.HashData(s));
                            if (!hash.Equals(row.Sha256, StringComparison.Ordinal))
                                corrupt++;
                        }
                    }

                    checkedCount++;
                    if (checkedCount % 40 == 0 || checkedCount == total)
                    {
                        var pct = total > 0 ? (double)checkedCount / total * 100.0 : 100.0;
                        var current = checkedCount;
                        Dispatcher.UIThread.Post(() =>
                        {
                            _assetProgress.Value = pct;
                            _assetStatusText.Text = $"Verifying card assets... {current:N0} / {total:N0}";
                            _assetStatusText.Foreground = Brushes.LightGray;
                        });
                    }
                }
            });

            if (missing == 0 && corrupt == 0)
            {
                _assetStatusText.Text = $"Verified {total:N0} / {total:N0} card assets (all SHA-256 hashes match).";
                _assetStatusText.Foreground = Brushes.LightGreen;
                AppendLog($"Card assets verified: {total:N0} files OK.");
            }
            else
            {
                _assetStatusText.Text = $"Verification failed: {missing:N0} missing, {corrupt:N0} corrupt (out of {total:N0}).";
                _assetStatusText.Foreground = Brushes.OrangeRed;
                AppendLog($"Card asset check found {missing} missing and {corrupt} corrupt files.");
            }
        }
        catch (Exception ex)
        {
            _assetStatusText.Text = $"Verification error: {ex.Message}";
            _assetStatusText.Foreground = Brushes.OrangeRed;
        }
        finally
        {
            SetAssetControlsBusy(false);
        }
    }

    private async Task DownloadAssetsAsync()
    {
        if (_downloadCts is not null)
        {
            _downloadCts.Cancel();
            return;
        }
        if (_assetBusy) return;

        var url = Environment.GetEnvironmentVariable("MC_ASSETS_URL") ?? DefaultAssetsUrl;
        var tmpDir = Path.Combine(_packageRoot, ".local");
        Directory.CreateDirectory(tmpDir);
        var tmpZip = Path.Combine(tmpDir, "card-assets-download.zip.tmp");

        _downloadCts = new CancellationTokenSource();
        var ct = _downloadCts.Token;
        SetAssetControlsBusy(true, downloading: true);
        _assetStatusText.Text = "Connecting to GitHub Releases...";
        _assetStatusText.Foreground = Brushes.LightGray;
        AppendLog($"Downloading card assets from {url}");

        try
        {
            using (var response = await _downloadHttp.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct))
            {
                response.EnsureSuccessStatusCode();
                var totalBytes = response.Content.Headers.ContentLength ?? -1L;
                await using var input = await response.Content.ReadAsStreamAsync(ct);
                await using var output = new FileStream(tmpZip, FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 128, useAsync: true);

                var buffer = new byte[1024 * 128];
                long received = 0;
                var lastUi = Stopwatch.StartNew();
                int read;
                while ((read = await input.ReadAsync(buffer, ct)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, read), ct);
                    received += read;
                    if (lastUi.ElapsedMilliseconds >= 150)
                    {
                        lastUi.Restart();
                        var mb = received / (1024.0 * 1024.0);
                        if (totalBytes > 0)
                        {
                            var totalMb = totalBytes / (1024.0 * 1024.0);
                            var pct = Math.Clamp(received * 100.0 / totalBytes, 0, 100);
                            _assetProgress.Value = pct;
                            _assetStatusText.Text = $"Downloading card assets... {mb:F1} / {totalMb:F1} MB ({pct:F0}%)";
                        }
                        else
                        {
                            _assetStatusText.Text = $"Downloading card assets... {mb:F1} MB";
                        }
                    }
                }
            }

            _downloadCts.Dispose();
            _downloadCts = null;
            _downloadBtn.IsEnabled = false;
            _downloadBtn.Content = "Download Card Assets";
            _assetProgress.Value = 0;
            _assetStatusText.Text = "Download complete. Extracting card assets...";
            AppendLog("Download complete. Extracting card assets...");

            await ExtractAssetsZipCoreAsync(tmpZip);
            AppendLog("Extraction complete. Running SHA-256 verification...");
        }
        catch (OperationCanceledException)
        {
            _assetStatusText.Text = "Card asset download cancelled.";
            _assetStatusText.Foreground = Brushes.Gold;
            AppendLog("Card asset download cancelled.");
            return;
        }
        catch (Exception ex)
        {
            _assetStatusText.Text = $"Download failed: {ex.Message}";
            _assetStatusText.Foreground = Brushes.OrangeRed;
            AppendLog($"Card asset download failed: {ex.Message}");
            return;
        }
        finally
        {
            _downloadCts?.Dispose();
            _downloadCts = null;
            try { if (File.Exists(tmpZip)) File.Delete(tmpZip); } catch { }
            SetAssetControlsBusy(false);
        }

        await VerifyAssetsAsync();
    }

    private Task ExtractAssetsZipCoreAsync(string zipPath)
    {
        return Task.Run(() =>
        {
            AssetArchive.Extract(zipPath, _packageRoot, (cur, total) =>
            {
                var pct = total > 0 ? (double)cur / total * 100.0 : 100.0;
                Dispatcher.UIThread.Post(() =>
                {
                    _assetProgress.Value = pct;
                    _assetStatusText.Text = $"Extracting card assets... {cur:N0} / {total:N0}";
                });
            });
        });
    }

    private async Task ImportAssetsZipAsync()
    {
        if (_assetBusy) return;
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select champions-offline-card-assets-*.zip",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Zip Archives") { Patterns = new[] { "*.zip" } }
            }
        });
        if (files.Count == 0) return;

        var zipPath = files[0].TryGetLocalPath();
        if (string.IsNullOrEmpty(zipPath)) return;

        SetAssetControlsBusy(true);
        _assetStatusText.Text = $"Extracting {Path.GetFileName(zipPath)}...";
        _assetStatusText.Foreground = Brushes.LightGray;

        try
        {
            await ExtractAssetsZipCoreAsync(zipPath);
            AppendLog($"Extracted {Path.GetFileName(zipPath)}. Running SHA-256 verification...");
        }
        catch (Exception ex)
        {
            _assetStatusText.Text = $"Import failed: {ex.Message}";
            _assetStatusText.Foreground = Brushes.OrangeRed;
            AppendLog($"Asset import failed: {ex.Message}");
            SetAssetControlsBusy(false);
            return;
        }

        SetAssetControlsBusy(false);
        await VerifyAssetsAsync();
    }

    private async Task ToggleServerAsync()
    {
        if (_hostProcess is not null && !_hostProcess.HasExited)
        {
            StopHostProcess();
            return;
        }

        var hostExe = Path.Combine(_packageRoot, "app", OperatingSystem.IsWindows() ? "Host.exe" : "Host");
        if (!File.Exists(hostExe))
        {
            AppendLog($"Host binary not found at: {hostExe}");
            _statusText.Text = "Host missing";
            _statusText.Foreground = Brushes.OrangeRed;
            return;
        }

        var port = GetPort();
        var bind = _lanCheck.IsChecked == true ? "0.0.0.0" : "127.0.0.1";
        Directory.CreateDirectory(_saveDir);

        var psi = new ProcessStartInfo
        {
            FileName = hostExe,
            WorkingDirectory = _packageRoot,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        psi.ArgumentList.Add("--root");
        psi.ArgumentList.Add(_packageRoot);
        psi.ArgumentList.Add("--play");
        psi.ArgumentList.Add("--port");
        psi.ArgumentList.Add(port.ToString());
        psi.ArgumentList.Add("--bind");
        psi.ArgumentList.Add(bind);
        psi.ArgumentList.Add("--data-dir");
        psi.ArgumentList.Add(_saveDir);
        if (File.Exists(Path.Combine(_packageRoot, ".local", "rebuilt-client", "build.json")))
            psi.ArgumentList.Add("--rebuilt-client");

        psi.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        psi.Environment["DOTNET_EnableDiagnostics"] = "0";

        _startCts?.Cancel();
        _startCts = new CancellationTokenSource();
        var ct = _startCts.Token;

        var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
        proc.OutputDataReceived += (_, e) => { if (e.Data is not null) Dispatcher.UIThread.Post(() => AppendLog(e.Data)); };
        proc.ErrorDataReceived += (_, e) => { if (e.Data is not null) Dispatcher.UIThread.Post(() => AppendLog("[err] " + e.Data)); };
        proc.Exited += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            if (_hostProcess == proc)
            {
                _hostProcess = null;
                SetServerUiState(running: false, starting: false);
                AppendLog($"Host exited with code {proc.ExitCode}.");
            }
        });

        try
        {
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            _hostProcess = proc;
            SetServerUiState(running: false, starting: true);
            AppendLog($"Starting server on {bind}:{port} (saves: {_saveDir})...");
        }
        catch (Exception ex)
        {
            AppendLog($"Failed to start host: {ex.Message}");
            SetServerUiState(running: false, starting: false);
            return;
        }

        // Poll /__local/status until ready
        var statusUrl = $"http://127.0.0.1:{port}/__local/status";
        var ready = false;
        for (var i = 0; i < 60 && !ct.IsCancellationRequested; i++)
        {
            if (proc.HasExited) break;
            try
            {
                using var resp = await _http.GetAsync(statusUrl, ct);
                if (resp.IsSuccessStatusCode)
                {
                    ready = true;
                    break;
                }
            }
            catch { }
            await Task.Delay(250, ct).ContinueWith(_ => { });
        }

        if (ready && !proc.HasExited)
        {
            SetServerUiState(running: true, starting: false);
            AppendLog($"Server ready at {GetDisplayUrl()}");
            if (_autoOpenCheck.IsChecked == true)
                OpenUrl(GetLocalUrl());
        }
        else if (!ct.IsCancellationRequested && !proc.HasExited)
        {
            AppendLog("Server did not respond on /__local/status within 15s; check output above.");
            SetServerUiState(running: true, starting: false);
        }
    }

    private void StopHostProcess()
    {
        _startCts?.Cancel();
        var proc = _hostProcess;
        _hostProcess = null;
        if (proc is not null && !proc.HasExited)
        {
            try
            {
                proc.Kill(entireProcessTree: true);
                proc.WaitForExit(3000);
                AppendLog("Server stopped.");
            }
            catch (Exception ex)
            {
                AppendLog($"Error stopping server: {ex.Message}");
            }
        }
        SetServerUiState(running: false, starting: false);
    }

    private void SetServerUiState(bool running, bool starting)
    {
        _portBox.IsEnabled = !running && !starting;
        _lanCheck.IsEnabled = !running && !starting;
        _openBrowserBtn.IsEnabled = running;
        if (starting)
        {
            _startStopBtn.Content = "Stop Server";
            _statusText.Text = "Starting...";
            _statusText.Foreground = Brushes.Gold;
        }
        else if (running)
        {
            _startStopBtn.Content = "Stop Server";
            _statusText.Text = _lanCheck.IsChecked == true ? "Running (LAN)" : "Running (Local)";
            _statusText.Foreground = Brushes.LightGreen;
        }
        else
        {
            _startStopBtn.Content = "Start Game";
            _statusText.Text = "Stopped";
            _statusText.Foreground = Brushes.LightGray;
        }
        UpdateUrlPreview();
    }

    private void AppendLog(string line)
    {
        if (_logBox.Text is { Length: > 16000 })
            _logBox.Text = _logBox.Text[^8000..];
        _logBox.Text = string.IsNullOrEmpty(_logBox.Text) ? line : _logBox.Text + Environment.NewLine + line;
        _logBox.CaretIndex = _logBox.Text.Length;
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch { }
    }

    private static void OpenPath(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
        }
        catch { }
    }
}
