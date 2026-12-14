using System.Collections.ObjectModel;
using DeskScope.Core.Diagnostics;
using DeskScope.Core.Formatting;
using DeskScope.Windows;
using Microsoft.UI.Xaml;

namespace DeskScope.App;

public sealed partial class MainWindow : Window
{
    private readonly SystemSnapshotProvider _provider = new();
    private readonly ObservableCollection<VolumeViewModel> _volumes = [];
    private readonly ObservableCollection<GraphicsAdapterViewModel> _graphics = [];
    private readonly ObservableCollection<DiagnosticViewModel> _diagnostics = [];

    public MainWindow()
    {
        InitializeComponent();
        StorageItems.ItemsSource = _volumes;
        GraphicsItems.ItemsSource = _graphics;
        DiagnosticsItems.ItemsSource = _diagnostics;
        _ = RefreshAsync();
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await RefreshAsync();

    private async Task RefreshAsync()
    {
        RefreshButton.IsEnabled = false;
        StatusText.Text = "Reading system information…";
        try
        {
            var snapshot = await _provider.CaptureAsync();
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
                    volume.UsedPercent));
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

            var findings = DiagnosticAnalyzer.Analyze(snapshot);
            _diagnostics.Clear();
            foreach (var finding in findings)
            {
                _diagnostics.Add(new DiagnosticViewModel(
                    finding.Title,
                    finding.Description,
                    finding.Severity.ToString()));
            }

            DiagnosticsSummaryText.Text = findings.Count == 0
                ? "No warnings"
                : $"{findings.Count} finding(s)";
            DiagnosticsEmptyText.Visibility = findings.Count == 0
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
        }
    }

    private sealed record VolumeViewModel(string Name, string CapacityText, string FreeText, double UsedPercent);

    private sealed record GraphicsAdapterViewModel(
        string Name,
        string DriverText,
        string VideoProcessorText,
        string StatusText);

    private sealed record DiagnosticViewModel(string Title, string Description, string Severity);
}
