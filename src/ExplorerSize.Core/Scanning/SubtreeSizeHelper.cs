namespace ExplorerSize.Core.Scanning;

public static class SubtreeSizeHelper
{
    public static long ComputeSizeDelta(long previousSize, long newSize) => newSize - previousSize;
}
