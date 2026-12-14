using System.Collections.ObjectModel;
using DeskScope.Core.Formatting;
using DeskScope.Windows;
using Microsoft.UI.Xaml;

namespace DeskScope.App;

public sealed partial class MainWindow : Window
{
    private readonly SystemSnapshotProvider _provider = new();
    private readonly ObservableCollection<VolumeViewModel> _volumes = [];

    public MainWindow()
    {
        InitializeComponent();
        StorageItems.ItemsSource = _volumes;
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
            CpuSampleValueText.Text = $"{snapshot.CpuUsagePercent:0}%";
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
            StatusText.Text = "Information is read locally. CPU sample represents DeskScope's own process, not total system utilization.";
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
}
