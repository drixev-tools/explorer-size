namespace ExplorerSize.Core.Drives;

public sealed class DriveItem
{
    public required string RootPath { get; init; }
    public required string Label { get; init; }
    public required string DriveType { get; init; }
    public long TotalCapacity { get; init; }
    public long FreeSpace { get; init; }
    public bool IsReady { get; init; }

    public long UsedSpace => Math.Max(0, TotalCapacity - FreeSpace);
}
