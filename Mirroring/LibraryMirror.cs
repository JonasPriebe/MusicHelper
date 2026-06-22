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
        if (converter == null)
            throw new InvalidOperationException("Cannot mirror a library without a converter.");
        foreach (var dir in sourceDir.EnumerateDirectories("*", SearchOption.AllDirectories))
            Directory.CreateDirectory(ToDestDir(dir).FullName);
        
        await Parallel.ForEachAsync(
            sourceDir.EnumerateFiles("*", SearchOption.AllDirectories),
            new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
            async (file, ct) =>
            {
                var dest = ToDestPath(file, destinationDir);
                if (dest.Exists) return;
                if(ignoreExtension.Contains(file.Extension)) return;
                if (mapping.ContainsKey(file.Extension))
                    await ConvertFile(file, dest, ct);
                else
                    file.CopyTo(dest.FullName);
            });
    }

    private async ValueTask ConvertFile(FileInfo source, FileInfo dest, CancellationToken ct)
    {
        await Task.Run(() =>
        {
            converter!.ConvertFile(source, dest);
        }, ct);
    }
    
    public void Validate()
    {
        var missed = sourceDir.EnumerateFiles("*", SearchOption.AllDirectories)
            .AsParallel()
            .Where(x=> !ignoreExtension.Contains(x.Extension))
            .Where(f => !IsInMirror(f, destinationDir))
            .ToList();

        if (missed.Count == 0)
        {
            Console.WriteLine("All files validated, none were missed!");
            return;
        }

        missed.ForEach(x => Console.WriteLine($"{x.FullName} -> {ToDestPath(x,destinationDir)}"));
        Console.WriteLine("We missed " + missed.Count + " files!");
    }

    bool IsInMirror(FileInfo file, DirectoryInfo dst)
    {
        var fileInMirror = ToDestPath(file, dst);
        fileInMirror.Refresh();
        return fileInMirror.Exists;
    }

    private FileInfo ToDestPath(FileInfo file, DirectoryInfo dst)
    {
        var relativePath = Path.GetRelativePath(sourceDir.FullName, file.FullName);
        var relativeWithNewExtenstion = mapping .TryGetValue(relativePath, out var value)
            ? Path.ChangeExtension(relativePath, value)
            : relativePath;
        
        return new FileInfo(Path.GetFullPath(relativeWithNewExtenstion,dst.FullName));
    }
    
    private DirectoryInfo ToDestDir(DirectoryInfo dir) =>
        new(Path.GetFullPath(Path.GetRelativePath(sourceDir.FullName, dir.FullName), destinationDir.FullName));
}