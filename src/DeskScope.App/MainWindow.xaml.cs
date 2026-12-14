using System.Collections.ObjectModel;
using System.Reflection;
using DeskScope.Core.Diagnostics;
using DeskScope.Core.Formatting;
using DeskScope.Core.Models;
using DeskScope.Core.Metrics;
using DeskScope.Core.Reports;
using Windows.Storage;
using Windows.Storage.Pickers;
using DeskScope.Windows;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace DeskScope.App;

public sealed partial class MainWindow : Window
{
    private readonly SystemSnapshotProvider _provider = new();
    private readonly ProcessMonitor _processMonitor = new();
    private readonly ObservableCollection<VolumeViewModel> _volumes = [];
    private readonly ObservableCollection<GraphicsAdapterViewModel> _graphics = [];
    private readonly ObservableCollection<DiagnosticViewModel> _diagnostics = [];
    private readonly ObservableCollection<WindowsEventViewModel> _windowsEvents = [];
    private readonly ObservableCollection<HistoryBarViewModel> _historyBars = [];
    private readonly ObservableCollection<NetworkHistoryBarViewModel> _networkHistoryBars = [];
    private readonly NetworkRateHistory _networkHistory = new();
    private readonly ObservableCollection<ProcessViewModel> _processes = [];
    private readonly ObservableCollection<HardwareItemViewModel> _hardwareItems = [];
    private readonly ObservableCollection<PhysicalDiskViewModel> _physicalDisks = [];
    private bool _hardwareLoaded;
    private bool _storageInventoryLoaded;
    private readonly SnapshotHistory _history = new();
    private readonly Microsoft.UI.Dispatching.DispatcherQueueTimer _refreshTimer;
    private bool _isRefreshing;
    private NetworkTrafficSnapshot? _previousNetworkSample;
    private DateTimeOffset? _previousNetworkCapturedAt;
    private SystemSnapshot? _latestSnapshot;
    private IReadOnlyList<DiagnosticFinding> _latestFindings = [];

    public MainWindow()
    {
        InitializeComponent();
        var informationalVersion = typeof(MainWindow).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        var displayVersion = informationalVersion?.Split('+', 2)[0];
        AppVersionText.Text = string.IsNullOrWhiteSpace(displayVersion)
            ? "Version unavailable"
            : $"Version {displayVersion}";
        StorageItems.ItemsSource = _volumes;
        GraphicsItems.ItemsSource = _graphics;
        DiagnosticsItems.ItemsSource = _diagnostics;
        WindowsEventItems.ItemsSource = _windowsEvents;
        HistoryItems.ItemsSource = _historyBars;
        NetworkHistoryItems.ItemsSource = _networkHistoryBars;
        ProcessItems.ItemsSource = _processes;
        HardwareItems.ItemsSource = _hardwareItems;
        PhysicalDiskItems.ItemsSource = _physicalDisks;
        ProcessSortSelector.Items.Add("Memory usage");
        ProcessSortSelector.Items.Add("CPU usage");
        ProcessSortSelector.SelectedIndex = 0;
        ProcessSortSelector.SelectionChanged += ProcessSortSelector_SelectionChanged;
        _ = RefreshAsync();
        _refreshTimer = DispatcherQueue.CreateTimer();
        _refreshTimer.Interval = TimeSpan.FromSeconds(5);
        _refreshTimer.Tick += async (_, _) => await RefreshAsync();
        _refreshTimer.Start();
    }

    private void OverviewNavButton_Click(object sender, RoutedEventArgs e) => NavigateTo(OverviewSection, OverviewNavButton);

    private void HardwareNavButton_Click(object sender, RoutedEventArgs e) => NavigateTo(HardwareSection, HardwareNavButton);

    private void MonitoringNavButton_Click(object sender, RoutedEventArgs e) => NavigateTo(MonitoringSection, MonitoringNavButton);

    private void StorageNavButton_Click(object sender, RoutedEventArgs e) => NavigateTo(StorageSection, StorageNavButton);

    private void DiagnosticsNavButton_Click(object sender, RoutedEventArgs e) => NavigateTo(DiagnosticsSection, DiagnosticsNavButton);

    private void NavigateTo(FrameworkElement target, Button activeButton)
    {
        var transform = target.TransformToVisual(ContentPanel);
        var position = transform.TransformPoint(new global::Windows.Foundation.Point(0, 0));
        MainScrollViewer.ChangeView(null, Math.Max(0, position.Y - 18), null);

        foreach (var button in new[] { OverviewNavButton, HardwareNavButton, MonitoringNavButton, StorageNavButton, DiagnosticsNavButton })
        {
            button.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            button.ClearValue(Control.ForegroundProperty);
        }

        activeButton.Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 38, 52, 81));
        activeButton.Foreground = new SolidColorBrush(Microsoft.UI.Colors.White);
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await RefreshAsync();

    private async void HardwareRefreshButton_Click(object sender, RoutedEventArgs e) => await LoadHardwareInventoryAsync();

    private async void StorageRefreshButton_Click(object sender, RoutedEventArgs e) => await LoadStorageInventoryAsync();

    private async Task LoadHardwareInventoryAsync()
    {
        HardwareRefreshButton.IsEnabled = false;
        HardwareStatusText.Text = "Reading hardware inventory from Windows…";
        try
        {
            var inventory = await Task.Run(HardwareInventoryReader.Read);
            _hardwareItems.Clear();
            foreach (var item in inventory)
                _hardwareItems.Add(new HardwareItemViewModel(item.Category, item.Name, item.Value));
            HardwareStatusText.Text = inventory.Count == 0
                ? "Windows did not report hardware inventory details."
                : $"Loaded {inventory.Count} hardware details locally. Serial numbers are not collected.";
        }
        catch (Exception)
        {
            HardwareStatusText.Text = "Hardware inventory could not be read. Other system information remains available.";
        }
        finally
        {
            _hardwareLoaded = true;
            HardwareRefreshButton.IsEnabled = true;
        }
    }

    private async Task LoadStorageInventoryAsync()
    {
        StorageRefreshButton.IsEnabled = false;
        PhysicalDiskStatusText.Text = "Reading physical disks and Windows volume associations…";
        try
        {
            var inventory = await Task.Run(() => (
                Devices: PhysicalStorageDeviceReader.Read(),
                Mapping: PhysicalStorageMappingReader.Read()));
            var devices = inventory.Devices;
            var mapping = inventory.Mapping;
            var volumesByDisk = mapping.Mappings
                .GroupBy(item => item.DiskIndex)
                .ToDictionary(
                    group => group.Key,
                    group => string.Join(", ", group
                        .GroupBy(item => item.DriveLetter, StringComparer.OrdinalIgnoreCase)
                        .Select(items => FormatStorageMapping(items.First()))
                        .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)));

            _physicalDisks.Clear();
            foreach (var device in devices)
            {
                var capacity = device.CapacityBytes is ulong bytes ? ByteFormatter.Format(bytes) : "Capacity not reported";
                var volumeText = mapping.IsAvailable
                    ? volumesByDisk.TryGetValue(device.Index, out var letters) ? $"Volumes: {letters}" : "No mounted drive letters mapped"
                    : "Volume mapping unavailable";
                var details = string.Join(" · ", new[]
                {
                    device.Manufacturer, device.InterfaceType, device.MediaType, capacity, volumeText
                }.Where(value => !string.IsNullOrWhiteSpace(value) && value != "Not reported"));
                _physicalDisks.Add(new PhysicalDiskViewModel(
                    $"Disk {device.Index}", device.Model,
                    details.Length == 0 ? "Windows did not report additional details" : details));
            }

            var mappingStatus = mapping.IsAvailable
                ? $"{mapping.Mappings.Count} volume-to-disk association(s) found."
                : "Windows did not expose volume-to-disk association data.";
            PhysicalDiskStatusText.Text = devices.Count == 0
                ? $"Windows did not report physical disk metadata through WMI. {mappingStatus} Volume information above remains available."
                : $"Windows reported {devices.Count} physical disk(s). {mappingStatus} Disk serial numbers and SMART health are not collected.";
        }
        catch (Exception)
        {
            PhysicalDiskStatusText.Text = "Physical disk metadata is unavailable. Volume information above remains available.";
        }
        finally
        {
            _storageInventoryLoaded = true;
            StorageRefreshButton.IsEnabled = true;
        }
    }

    private static string FormatStorageMapping(PhysicalStorageVolumeMapping mapping)
    {
        var details = new List<string>();
        if (mapping.PartitionIndex is int index) details.Add($"partition {index}");
        if (mapping.PartitionSizeBytes is ulong size) details.Add(ByteFormatter.Format(size));
        if (mapping.IsPrimaryPartition == true) details.Add("primary");
        if (mapping.IsBootPartition == true) details.Add("boot");
        if (!string.IsNullOrWhiteSpace(mapping.PartitionType) && mapping.PartitionType != "Not reported")
            details.Add(mapping.PartitionType);
        return details.Count == 0 ? mapping.DriveLetter : $"{mapping.DriveLetter} ({string.Join(", ", details)})";
    }

    private async void ProcessSortSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isRefreshing && ProcessSortSelector.SelectedIndex >= 0)
        {
            await RefreshAsync();
        }
    }

    private async void WindowsEventsRefreshButton_Click(object sender, RoutedEventArgs e)
    {
        WindowsEventsRefreshButton.IsEnabled = false;
        WindowsEventsStatusText.Text = "Reading recent Warning, Error and Critical event metadata…";
        try
        {
            var result = await Task.Run(() => WindowsEventSummaryReader.ReadRecent());
            _windowsEvents.Clear();
            foreach (var item in result.Events)
            {
                _windowsEvents.Add(new WindowsEventViewModel(
                    item.TimeCreated?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "Time unavailable",
                    item.Level,
                    item.ProviderName,
                    item.LogName,
                    $"ID {item.EventId}"));
            }

            var eventText = result.Events.Count == 0
                ? "No matching recent events were returned."
                : $"Loaded {result.Events.Count} recent event summary(s).";
            var unavailableText = result.UnavailableLogs.Count == 0
                ? string.Empty
                : $" Unavailable logs: {string.Join(", ", result.UnavailableLogs)}.";
            WindowsEventsStatusText.Text = eventText + unavailableText + " Event message contents were not read.";
        }
        catch (Exception)
        {
            WindowsEventsStatusText.Text = "Windows event summaries are unavailable. Other diagnostics remain available.";
        }
        finally
        {
            WindowsEventsRefreshButton.IsEnabled = true;
        }
    }

    private async void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        if (_latestSnapshot is null)
        {
            StatusText.Text = "Refresh system information before exporting a report.";
            return;
        }

        try
        {
            var formatSelector = new ComboBox
            {
                MinWidth = 220,
                SelectedIndex = 0
            };
            formatSelector.Items.Add("JSON (.json)");
            formatSelector.Items.Add("HTML (.html)");

            var previewText = new TextBox
            {
                IsReadOnly = true,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                MinWidth = 500,
                MaxHeight = 320,
                Text = DiagnosticReportWriter.CreateJson(_latestSnapshot, _latestFindings)
            };

            formatSelector.SelectionChanged += (_, _) =>
            {
                previewText.Text = formatSelector.SelectedIndex == 1
                    ? DiagnosticReportWriter.CreateHtml(_latestSnapshot, _latestFindings)
                    : DiagnosticReportWriter.CreateJson(_latestSnapshot, _latestFindings);
            };

            var previewContent = new StackPanel { Spacing = 10 };
            previewContent.Children.Add(new TextBlock
            {
                Text = "Review the complete report before saving. Machine name and volume labels are excluded by default.",
                TextWrapping = TextWrapping.Wrap
            });
            previewContent.Children.Add(formatSelector);
            previewContent.Children.Add(previewText);

            var previewDialog = new ContentDialog
            {
                Title = "Review diagnostic report",
                Content = previewContent,
                PrimaryButtonText = "Continue to save",
                CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = ExportButton.XamlRoot
            };

            var previewResult = await previewDialog.ShowAsync();
            if (previewResult != ContentDialogResult.Primary)
            {
                StatusText.Text = "Report export cancelled.";
                return;
            }

            var isHtml = formatSelector.SelectedIndex == 1;
            var extension = isHtml ? ".html" : ".json";
            var reportContent = previewText.Text;
            var picker = new FileSavePicker
            {
                SuggestedFileName = $"DeskScope-report-{DateTime.Now:yyyyMMdd-HHmmss}"
            };
            picker.FileTypeChoices.Add(
                isHtml ? "HTML report" : "JSON report",
                new List<string> { extension });
            WinRT.Interop.InitializeWithWindow.Initialize(
                picker,
                WinRT.Interop.WindowNative.GetWindowHandle(this));

            var file = await picker.PickSaveFileAsync();
            if (file is null)
            {
                StatusText.Text = "Report export cancelled.";
                return;
            }

            await FileIO.WriteTextAsync(file, reportContent);
            StatusText.Text = $"Report saved locally: {file.Name}. Review it before sharing.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Could not export the report: {ex.Message}";
        }
    }

    private async Task RefreshAsync()
    {
        if (_isRefreshing)
        {
            return;
        }

        _isRefreshing = true;
        RefreshButton.IsEnabled = false;
        StatusText.Text = "Reading system information…";
        try
        {
            var snapshot = await _provider.CaptureAsync();
            if (!_hardwareLoaded) await LoadHardwareInventoryAsync();
            if (!_storageInventoryLoaded) await LoadStorageInventoryAsync();
            var sortByCpu = ProcessSortSelector.SelectedIndex == 1;
            var topProcesses = await Task.Run(() => _processMonitor.ReadTop(10, sortByCpu));
            var networkSample = await Task.Run(NetworkTrafficReader.Read);
            var networkCapturedAt = DateTimeOffset.UtcNow;
            NetworkRate? networkRate = null;
            if (_previousNetworkSample is not null && _previousNetworkCapturedAt is DateTimeOffset previousAt)
            {
                networkRate = NetworkRateCalculator.Calculate(
                    _previousNetworkSample.BytesReceived,
                    _previousNetworkSample.BytesSent,
                    networkSample.BytesReceived,
                    networkSample.BytesSent,
                    networkCapturedAt - previousAt);
                NetworkDownloadValueText.Text = FormatNetworkRate(networkRate.BytesReceivedPerSecond);
                NetworkUploadValueText.Text = FormatNetworkRate(networkRate.BytesSentPerSecond);
                UpdateNetworkHistory(networkRate, networkCapturedAt);
            }
            else
            {
                NetworkDownloadValueText.Text = "Measuring…";
                NetworkUploadValueText.Text = "Measuring…";
            }
            NetworkAdapterSummaryText.Text = networkSample.ActiveAdapterCount == 0
                ? "No active Ethernet or Wi-Fi adapter counters available"
                : $"Aggregated across {networkSample.ActiveAdapterCount} active Ethernet/Wi-Fi adapter(s) · rates are session-only";
            _previousNetworkSample = networkSample;
            _previousNetworkCapturedAt = networkCapturedAt;
            _latestSnapshot = snapshot;
            var sample = _history.Add(snapshot);
            _historyBars.Add(new HistoryBarViewModel(
                sample.CapturedAt.ToLocalTime().ToString("HH:mm:ss"),
                Math.Max(2, sample.CpuUsagePercent),
                Math.Max(2, sample.MemoryUsedPercent ?? 0),
                sample.CpuUsagePercent,
                sample.MemoryUsedPercent));
            while (_historyBars.Count > 60)
            {
                _historyBars.RemoveAt(0);
            }
            HistorySummaryText.Text = $"Last {_historyBars.Count} samples · refreshed every 5 seconds";
            _processes.Clear();
            foreach (var process in topProcesses)
            {
                _processes.Add(new ProcessViewModel(
                    process.Name,
                    process.ProcessId.ToString(),
                    ByteFormatter.Format((ulong)process.WorkingSetBytes),
                    process.CpuUsagePercent is double cpu ? $"{cpu:0.0}%" : "—"));
            }
            ProcessSummaryText.Text = topProcesses.Count == 0
                ? "No process details available"
                : sortByCpu
                    ? $"Top {topProcesses.Count} by CPU usage"
                    : $"Top {topProcesses.Count} by working-set memory";
            DeviceNameText.Text = snapshot.MachineName;
            OsText.Text = snapshot.OperatingSystem;
            ProcessorText.Text = $"Processor: {snapshot.ProcessorName}";
            CpuValueText.Text = snapshot.LogicalProcessorCount.ToString();
            MemoryValueText.Text = snapshot.TotalMemoryBytes == 0 ? "Unavailable" : ByteFormatter.Format(snapshot.TotalMemoryBytes);
            MemoryDetailText.Text = snapshot.AvailableMemoryBytes == 0
                ? "Available memory not reported"
                : $"{ByteFormatter.Format(snapshot.AvailableMemoryBytes)} available";
            SystemCpuValueText.Text = $"{snapshot.SystemCpuUsagePercent:0}%";
            UpdatedText.Text = $"Updated {snapshot.CapturedAt.ToLocalTime():HH:mm:ss}";

            _volumes.Clear();
            foreach (var volume in snapshot.Volumes)
            {
                _volumes.Add(new VolumeViewModel(
                    $"{volume.Name}  {volume.Label}",
                    $"{ByteFormatter.Format(volume.TotalBytes)} total",
                    $"{ByteFormatter.Format(volume.AvailableBytes)} free",
                    volume.UsedPercent,
                    $"{volume.DriveType} · {volume.FileSystem}"));
            }

            _graphics.Clear();
            foreach (var adapter in snapshot.GraphicsAdapters)
            {
                _graphics.Add(new GraphicsAdapterViewModel(
                    adapter.Name,
                    $"Driver: {adapter.DriverVersion}",
                    $"Video processor: {adapter.VideoProcessor}",
                    $"Device status: {adapter.Status}"));
            }

            GraphicsStatusText.Text = snapshot.GraphicsAdapterNote;

            var findings = DiagnosticAnalyzer.Analyze(snapshot)
                .Concat(ResourceTrendAnalyzer.Analyze(_history.Samples))
                .OrderByDescending(finding => finding.Severity)
                .ThenBy(finding => finding.Title, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            _latestFindings = findings;
            ExportButton.IsEnabled = true;
            _diagnostics.Clear();
            foreach (var finding in findings)
            {
                _diagnostics.Add(new DiagnosticViewModel(
                    finding.Title,
                    finding.Description,
                    finding.Severity.ToString()));
            }

            DiagnosticsSummaryText.Text = findings.Length == 0
                ? "No warnings"
                : $"{findings.Length} finding(s)";
            DiagnosticsEmptyText.Visibility = findings.Length == 0
                ? Visibility.Visible
                : Visibility.Collapsed;

            StatusText.Text = "Information is read locally. CPU sample represents total system utilization.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Could not read all system information: {ex.Message}";
        }
        finally
        {
            RefreshButton.IsEnabled = true;
            _isRefreshing = false;
        }
    }

    private sealed record VolumeViewModel(string Name, string CapacityText, string FreeText, double UsedPercent, string DetailsText);

    private sealed record PhysicalDiskViewModel(string Name, string Model, string DetailsText);

    private sealed record GraphicsAdapterViewModel(
        string Name,
        string DriverText,
        string VideoProcessorText,
        string StatusText);

    private sealed record DiagnosticViewModel(string Title, string Description, string Severity);

    private sealed record WindowsEventViewModel(
        string TimeText,
        string LevelText,
        string ProviderName,
        string LogName,
        string EventIdText);

    private sealed record ProcessViewModel(string Name, string ProcessId, string MemoryText, string CpuText);

    private sealed record HardwareItemViewModel(string Category, string Name, string Value);

    private void UpdateNetworkHistory(NetworkRate rate, DateTimeOffset capturedAt)
    {
        _networkHistory.Add(capturedAt, rate);
        var samples = _networkHistory.Samples;
        var peakRate = samples
            .SelectMany(sample => new[] { sample.BytesReceivedPerSecond, sample.BytesSentPerSecond })
            .DefaultIfEmpty(0)
            .Max();

        _networkHistoryBars.Clear();
        foreach (var sample in samples)
        {
            var downloadHeight = peakRate > 0
                ? Math.Max(2, sample.BytesReceivedPerSecond / peakRate * 68)
                : 2;
            var uploadHeight = peakRate > 0
                ? Math.Max(2, sample.BytesSentPerSecond / peakRate * 68)
                : 2;
            _networkHistoryBars.Add(new NetworkHistoryBarViewModel(
                downloadHeight,
                uploadHeight,
                $"{sample.CapturedAt.ToLocalTime():HH:mm:ss} · ↓ {FormatNetworkRate(sample.BytesReceivedPerSecond)} · ↑ {FormatNetworkRate(sample.BytesSentPerSecond)}"));
        }

        NetworkHistorySummaryText.Text = $"{samples.Count} samples · peak {FormatNetworkRate(peakRate)}";
    }

    private static string FormatNetworkRate(double bytesPerSecond) =>
        double.IsFinite(bytesPerSecond) && bytesPerSecond >= 0
            ? $"{ByteFormatter.Format((ulong)Math.Min(bytesPerSecond, ulong.MaxValue))}/s"
            : "Unavailable";

    private sealed record NetworkHistoryBarViewModel(
        double DownloadBarHeight,
        double UploadBarHeight,
        string Tooltip);

    private sealed record HistoryBarViewModel(
        string Time,
        double CpuBarHeight,
        double MemoryBarHeight,
        double CpuPercent,
        double? MemoryPercent)
    {
        public string Tooltip => MemoryPercent is null
            ? $"{Time} · CPU {CpuPercent:0}% · memory unavailable"
            : $"{Time} · CPU {CpuPercent:0}% · memory used {MemoryPercent:0}%";
    }
}
