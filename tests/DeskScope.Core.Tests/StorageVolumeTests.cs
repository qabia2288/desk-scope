using DeskScope.Core.Models;
using Xunit;

namespace DeskScope.Core.Tests;

public sealed class StorageVolumeTests
{
    [Theory]
    [InlineData(100UL, 25UL, 75.0)]
    [InlineData(100UL, 0UL, 100.0)]
    [InlineData(100UL, 100UL, 0.0)]
    public void UsedPercent_CalculatesValidCapacity(ulong total, ulong available, double expected)
    {
        var volume = new StorageVolume("C:", "System", total, available);
        Assert.Equal(expected, volume.UsedPercent, 3);
    }

    [Fact]
    public void UsedPercent_ReturnsZeroWhenCapacityIsUnavailable()
    {
        var empty = new StorageVolume("C:", "System", 0, 0);
        var inconsistent = new StorageVolume("C:", "System", 100, 101);

        Assert.Equal(0, empty.UsedPercent);
        Assert.Equal(0, inconsistent.UsedPercent);
    }
}
