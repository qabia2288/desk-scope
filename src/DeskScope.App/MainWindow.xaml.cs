using System.Collections.ObjectModel;
using DeskScope.Core.Diagnostics;
using DeskScope.Core.Formatting;
using DeskScope.Core.Models;
using DeskScope.Core.Reports;
using Windows.Storage;
using Windows.Storage.Pickers;
using DeskScope.Windows;
using Microsoft.UI.Xaml;

namespace DeskScope.App;

public sealed partial class MainWindow : Window
{
    private readonly SystemSnapshotProvider _provider = new();
    private readonly ObservableCollection<VolumeViewModel> _volumes = [];
    private readonly ObservableCollection<GraphicsAdapterViewModel> _graphics = [];
    private readonly ObservableCollection<DiagnosticViewModel> _diagnostics = [];
    private SystemSnapshot? _latestSnapshot;
    private IReadOnlyList<DiagnosticFinding> _latestFindings = [];

    public MainWindow()
    {
        InitializeComponent();
        StorageItems.ItemsSource = _volumes;
        GraphicsItems.ItemsSource = _graphics;
        DiagnosticsItems.ItemsSource = _diagnostics;
        _ = RefreshAsync();
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await RefreshAsync();

    private async void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        if (_latestSnapshot is null)
        {
            StatusText.Text = "Refresh system information before exporting a report.";
            return;
        }

        try
        {
            var picker = new FileSavePicker
            {
                SuggestedFileName = $"DeskScope-report-{DateTime.Now:yyyyMMdd-HHmmss}"
            };
            picker.FileTypeChoices.Add("JSON report", new List<string> { ".json" });
            picker.FileTypeChoices.Add("HTML report", new List<string> { ".html" });
            WinRT.Interop.InitializeWithWindow.Initialize(
                picker,
                WinRT.Interop.WindowNative.GetWindowHandle(this));

            var file = await picker.PickSaveFileAsync();
            if (file is null)
            {
                StatusText.Text = "Report export cancelled.";
                return;
            }

            var content = string.Equals(file.FileType, ".html", StringComparison.OrdinalIgnoreCase)
                ? DiagnosticReportWriter.CreateHtml(_latestSnapshot, _latestFindings)
                : DiagnosticReportWriter.CreateJson(_latestSnapshot, _latestFindings);

            await FileIO.WriteTextAsync(file, content);
            StatusText.Text = $"Report saved locally: {file.Name}. Review it before sharing.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Could not export the report: {ex.Message}";
        }
    }

    private async Task RefreshAsync()
    {
        RefreshButton.IsEnabled = false;
        StatusText.Text = "Reading system information…";
        try
        {
            var snapshot = await _provider.CaptureAsync();
            _latestSnapshot = snapshot;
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
