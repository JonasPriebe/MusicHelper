using System.CommandLine;

namespace musicHelper.Actions;

abstract class BaseCommand
{
    /// <summary>
    /// The fully configured <see cref="Command"/> instance, ready to be registered
    /// on the <see cref="RootCommand"/>.
    /// </summary>
    public abstract Command Command { get; }
    
    internal readonly Option<DirectoryInfo> Srcdir = new ("--source-dir")
    {
        Description = "The source directory which we validate against."
    };
    
    internal readonly Option<DirectoryInfo> DstDir = new ("--destination-dir")
    {
        Description = "The destination directory to be validated."
    };
    
    internal readonly Option<string[]> MapOption = new("--map")
    {
        Description = "Extension mapping e.g. --map .flac:.aac. Repeat for multiple.",
        AllowMultipleArgumentsPerToken = false,
    };
    
    internal readonly Option<string[]> IgnoreExtension = new("--ignore-extension")
    {
        Description = "Extensions which should be ignored.",
    };

    protected static Dictionary<string,string> ParseMaps(string[] raw)
    {
        if (raw.Length == 0)
            return new Dictionary<string, string>();
        
        var mapping = new Dictionary<string, string>();
        foreach (var entry in raw)
        {
            var parts = entry.Split(':', 2);
            if (parts.Length != 2)
                throw new ArgumentException($"'{entry}' is not a valid mapping — expected .src:.dst");

            mapping.Add(parts[0].ToLowerInvariant(), parts[1].ToLowerInvariant());
        }
        return mapping;
    }
}