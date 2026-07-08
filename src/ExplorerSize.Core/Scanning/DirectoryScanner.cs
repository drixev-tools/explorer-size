namespace ExplorerSize.Core.Scanning;

/// <summary>
/// Reads only filesystem metadata (never opens file contents), so scanned files are not locked.
/// </summary>
public sealed class DirectoryScanner : IDirectoryScanner
{
    public IEnumerable<string> EnumerateChildDirectories(string path)
    {
        IEnumerator<string> enumerator;
        try
        {
            enumerator = Directory
                .EnumerateDirectories(path)
                .GetEnumerator();
        }
        catch (Exception ex) when (IsIoException(ex))
        {
            yield break;
        }

        using (enumerator)
        {
            while (true)
            {
                string current;
                try
                {
                    if (!enumerator.MoveNext())
                    {
                        yield break;
                    }

                    current = enumerator.Current;
                }
                catch (Exception ex) when (IsIoException(ex))
                {
                    yield break;
                }

                if (IsReparsePoint(current))
                {
                    continue;
                }

                yield return current;
            }
        }
    }

    public SizeResult ComputeDirectorySize(string path, CancellationToken cancellationToken = default)
    {
        long total = 0;
        bool fullyAccessible = true;

        // Stack-based traversal avoids deep recursion on large trees.
        var stack = new Stack<string>();
        stack.Push(path);

        while (stack.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var dir = stack.Pop();

            // Skip symlinks/junctions to avoid cycles and inflated sizes.
            if (dir != path && IsReparsePoint(dir))
            {
                continue;
            }

            DirectoryInfo info;
            try
            {
                info = new DirectoryInfo(dir);
            }
            catch (Exception ex) when (IsIoException(ex))
            {
                fullyAccessible = false;
                continue;
            }

            try
            {
                foreach (var file in info.EnumerateFiles())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        if ((file.Attributes & FileAttributes.ReparsePoint) != 0)
                        {
                            continue;
                        }

                        total += file.Length;
                    }
                    catch (Exception ex) when (IsIoException(ex))
                    {
                        fullyAccessible = false;
                    }
                }
            }
            catch (Exception ex) when (IsIoException(ex))
            {
                fullyAccessible = false;
            }

            try
            {
                foreach (var sub in info.EnumerateDirectories())
                {
                    stack.Push(sub.FullName);
                }
            }
            catch (Exception ex) when (IsIoException(ex))
            {
                fullyAccessible = false;
            }
        }

        return new SizeResult(total, fullyAccessible);
    }

    private static bool IsReparsePoint(string path)
    {
        try
        {
            var attributes = File.GetAttributes(path);
            return (attributes & FileAttributes.ReparsePoint) != 0;
        }
        catch (Exception ex) when (IsIoException(ex))
        {
            return true;
        }
    }

    private static bool IsIoException(Exception ex) =>
        ex is IOException
            or UnauthorizedAccessException
            or System.Security.SecurityException;
}
