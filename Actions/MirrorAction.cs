using System.CommandLine;
using musicHelper.Converters;
using musicHelper.Mirroring;

namespace musicHelper.Actions;

internal sealed class MirrorAction : BaseCommand
{
    public MirrorAction()
    {
        Command = new Command("mirror",
            "Mirror a directory recursively, while converting lossless formats on the way. Only supports flac -> m4a at the moment")
        {
            Srcdir,
            DstDir,
            MapOption,
            IgnoreExtension
        };

        Command.SetAction(parseResult => Execute(
            parseResult.GetValue(Srcdir)!,
            parseResult.GetValue(DstDir)!,
            ParseMaps(parseResult.GetValue(MapOption) ?? []),
            parseResult.GetValue(IgnoreExtension) ?? []
        ));
    }

    public override Command Command { get; }

    private static void Execute(DirectoryInfo src, DirectoryInfo dst, Dictionary<string, string> mapping,
        string[] ignoreExtension)
    {
        var start = DateTime.Now;
        ArgumentNullException.ThrowIfNull(src);
        src.Refresh();
        if (!src.Exists)
            throw new DirectoryNotFoundException(src.FullName);
        ArgumentNullException.ThrowIfNull(dst);
        dst.Refresh();
        if (!dst.Exists)
            new DirectoryInfo(dst.FullName).Create();

        mapping = SanitizeMapping(mapping);
        AssertMapping(mapping);

        var fh = new LibraryMirror(src, dst, mapping, ignoreExtension, new FfMpegConverterAac());

        using var cancel = new CancelOnCtrlC();

        try
        {
            fh.Mirror(cancel.Token).GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Mirroring cancelled.");
            return;
        }

        var end = DateTime.Now;
        Console.WriteLine("Mirroring took: " + (end - start));
    }

    private static Dictionary<string, string> SanitizeMapping(Dictionary<string, string> mapping)
    {
        return mapping.Select(x =>
                new KeyValuePair<string, string>(Util.NormalizeExtension(x.Key), Util.NormalizeExtension(x.Value)))
            .ToDictionary();
    }

    private static void AssertMapping(Dictionary<string, string> mapping)
    {
        if (mapping.Count > 0 &&
            !mapping.All(x =>
                string.Equals(x.Key, ".flac", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.Value, ".m4a", StringComparison.OrdinalIgnoreCase)))
            throw new NotSupportedException(
                "Only flac:aac mapping is currently supported.");
    }
}