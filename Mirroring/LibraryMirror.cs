using System.Collections.Concurrent;
using musicHelper.Converters;

namespace musicHelper.Mirroring;

public class LibraryMirror(
    DirectoryInfo sourceDir,
    DirectoryInfo destinationDir,
    Dictionary<string, string> mapping,
    string[] ignoreExtension,
    IFileConverter? converter)
    : ILibraryMirror
{
    private sealed record ConversionInfo
    {
        public required FileInfo Src { get; init; }
        public required FileInfo Dest { get; init; }
    }

    public async Task Mirror(CancellationToken cancellationToken)
    {
        var exceptions = new ConcurrentQueue<Exception>();

        if (converter == null)
            throw new InvalidOperationException("Cannot mirror a library without a converter.");
        var directories = sourceDir.EnumerateDirectories("*", SearchOption.AllDirectories).Prepend(sourceDir);

        List<ConversionInfo> convertFiles = [];
        List<ConversionInfo> moveFiles = [];

        foreach (var dir in directories)
        {
            var destDir = ToDestDir(dir);
            Directory.CreateDirectory(destDir.FullName);

            var files = dir.EnumerateFiles("*", SearchOption.TopDirectoryOnly);
            foreach (var file in files)
            {
                var destFile = ToDestPath(file, destinationDir);
                if (destFile.Exists || ignoreExtension.Contains(file.Extension.ToLowerInvariant()))
                    continue;

                if (mapping.ContainsKey(file.Extension.ToLowerInvariant()))
                    convertFiles.Add(new ConversionInfo
                    {
                        Src = file,
                        Dest = destFile
                    });
                else
                    moveFiles.Add(new ConversionInfo
                    {
                        Src = file,
                        Dest = destFile
                    });
            }
        }

        await MoveFiles(moveFiles, exceptions, cancellationToken);

        await ConvertAndMove(convertFiles, exceptions, cancellationToken);

        if (!exceptions.IsEmpty) throw new AggregateException(exceptions);
    }

    private async Task ConvertAndMove(List<ConversionInfo> filesToConvert, ConcurrentQueue<Exception> exceptions,
        CancellationToken cancellationToken)
    {
        await Parallel.ForEachAsync(
            filesToConvert,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
                CancellationToken = cancellationToken
            },
            async (file, ct) =>
            {
                var succeeded = false;
                try
                {
                    await ConvertFile(file.Src, file.Dest, ct);
                    succeeded = true;
                }
                catch (Exception e)
                {
                    if (ct.IsCancellationRequested)
                        return;

                    exceptions.Enqueue(new Exception($"Failed processing {file.Src.FullName}", e));
                    Console.WriteLine("Exception caught, while converting files!");
                }
                finally
                {
                    if (succeeded == false)
                        CleanUpPartial(file.Dest, file.Src);
                }
            });
    }

    private async Task MoveFiles(List<ConversionInfo> moveFiles, ConcurrentQueue<Exception> exceptions,
        CancellationToken cancellationToken)
    {
        await Parallel.ForEachAsync(
            moveFiles,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount * 2,
                CancellationToken = cancellationToken
            },
            async (file, ct) =>
            {
                var succeeded = false;
                try
                {
                    await using var sourceStream = file.Src.OpenRead();
                    await using var destStream = file.Dest.Create();
                    await sourceStream.CopyToAsync(destStream, ct);
                    succeeded = true;
                }
                catch (Exception e)
                {
                    if (ct.IsCancellationRequested)
                        return;

                    exceptions.Enqueue(new Exception($"Failed copying {file.Src.FullName}", e));
                    Console.WriteLine("Exception caught while copying files!");
                }
                finally
                {
                    if (succeeded == false)
                        CleanUpPartial(file.Dest, file.Src);
                }
            });
    }

    private static void CleanUpPartial(FileInfo dest, FileInfo file)
    {
        try
        {
            File.Delete(dest.FullName);
            Console.WriteLine($"Deleted partial for {file.FullName}");
        }
        catch
        {
            /* best effort */
        }
    }

    public void Validate()
    {
        var missed = sourceDir.EnumerateFiles("*", SearchOption.AllDirectories)
            .AsParallel()
            .Where(x => !ignoreExtension.Contains(x.Extension))
            .Where(f => !IsInMirror(f, destinationDir))
            .ToList();

        if (missed.Count == 0)
        {
            Console.WriteLine("All files validated, none were missed!");
            return;
        }

        missed.ForEach(x => Console.WriteLine($"{x.FullName} -> {ToDestPath(x, destinationDir)}"));
        Console.WriteLine("We missed " + missed.Count + " files!");
    }


    private async ValueTask ConvertFile(FileInfo source, FileInfo dest, CancellationToken ct)
    {
        await Task.Run(() => { converter!.ConvertFile(source, dest); }, ct);
    }

    private bool IsInMirror(FileInfo file, DirectoryInfo dst)
    {
        var fileInMirror = ToDestPath(file, dst);
        fileInMirror.Refresh();
        return fileInMirror.Exists;
    }

    private FileInfo ToDestPath(FileInfo file, DirectoryInfo dst)
    {
        var relativePath = Path.GetRelativePath(sourceDir.FullName, file.FullName);

        if (mapping.TryGetValue(file.Extension, out var targetExtension))
            relativePath = Path.ChangeExtension(relativePath, targetExtension);

        return new FileInfo(
            Path.GetFullPath(relativePath, dst.FullName));
    }

    private DirectoryInfo ToDestDir(DirectoryInfo dir)
    {
        return new DirectoryInfo(Path.GetFullPath(Path.GetRelativePath(sourceDir.FullName, dir.FullName),
            destinationDir.FullName));
    }
}