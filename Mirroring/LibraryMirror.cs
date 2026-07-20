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
    public async Task Mirror()
    {
        var exceptions = new ConcurrentQueue<Exception>();

        if (converter == null)
            throw new InvalidOperationException("Cannot mirror a library without a converter.");
        
        foreach (var dir in sourceDir.EnumerateDirectories("*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(ToDestDir(dir).FullName);
        }

        await Parallel.ForEachAsync(
            sourceDir.EnumerateFiles("*", SearchOption.AllDirectories),
            new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
            async (file, ct) =>
            {
                try
                {
                    if (ignoreExtension.Contains(file.Extension))
                        return;

                    var shouldConvert = mapping.ContainsKey(file.Extension);
                    var dest = ToDestPath(file, destinationDir);

                    if (dest.Exists)
                        return;

                    if (shouldConvert)
                        await ConvertFile(file, dest, ct);
                    else
                        file.CopyTo(dest.FullName);
                }
                catch (Exception e)
                {
                    exceptions.Enqueue(new Exception(
                        $"Failed processing {file.FullName}", e));
                    Console.WriteLine("Exception caught!");
                }
            });
        if (!exceptions.IsEmpty) throw new AggregateException(exceptions);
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