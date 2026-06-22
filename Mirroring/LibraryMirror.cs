namespace musicHelper.Mirroring;

public class LibraryMirror(DirectoryInfo sourceDir, DirectoryInfo destinationDir, Dictionary<string, string> mapping, string[] ignoreExtension)
    : ILibraryMirror
{
    public async Task Mirror()
    {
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

    private ValueTask ConvertFile(FileInfo source, FileInfo dest, CancellationToken ct)
    {
        source.CopyTo(dest.FullName);
        return ValueTask.CompletedTask;
    }

    public void Validate()
    {
        var missed = sourceDir.EnumerateFiles("*", SearchOption.AllDirectories)
            .AsParallel()
            .Where(x=> !ignoreExtension.Contains(x.Extension))
            .Where(f => !IsInMirror(f, destinationDir))
            .ToList();
        
        if (missed.Count == 0) 
            Console.WriteLine("All files validated, none were missed!");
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
        FileInfo fileWithCorrectExtension;
        if (mapping.TryGetValue(file.Extension, out var value))
            fileWithCorrectExtension = new FileInfo(Path.ChangeExtension(file.FullName, 
                value));
        else
            fileWithCorrectExtension = file;
        
        return new FileInfo(Path.GetFullPath(Path.GetRelativePath(sourceDir.FullName, 
            fileWithCorrectExtension.FullName),dst.FullName));
    }
    
    private DirectoryInfo ToDestDir(DirectoryInfo dir) =>
        new(Path.GetFullPath(Path.GetRelativePath(sourceDir.FullName, dir.FullName), destinationDir.FullName));
}