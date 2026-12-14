using DeskScope.Core.Models;

namespace DeskScope.Core.Abstractions;

public interface ISystemSnapshotProvider
{
    Task<SystemSnapshot> CaptureAsync(CancellationToken cancellationToken = default);
}
