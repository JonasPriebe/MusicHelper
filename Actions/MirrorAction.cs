using System.CommandLine;
using musicHelper.Converters;
using musicHelper.Mirroring;

namespace musicHelper.Actions;

internal sealed class MirrorAction : BaseCommand
{
    
    public override Command Command { get; }

    public MirrorAction()
    {
        Command = new Command("mirror", "Mirror a directory recursively, while converting lossless formats on the way.")
        {
            Srcdir,
            DstDir,
            MapOption,
            IgnoreExtension,
        };
        
        Command.SetAction(parseResult => Execute(
            parseResult.GetValue(Srcdir)!,
            parseResult.GetValue(DstDir)!,
            ParseMaps(parseResult.GetValue(MapOption) ?? []),
            parseResult.GetValue(IgnoreExtension)?? []
        ));
    }

    private static void Execute(DirectoryInfo src, DirectoryInfo dst, Dictionary<string, string> mapping,string[] ignoreExtension)
    {
        ArgumentNullException.ThrowIfNull(src);
        src.Refresh();
        if (!src.Exists)
            throw new DirectoryNotFoundException(src.FullName);
        ArgumentNullException.ThrowIfNull(dst);
        dst.Refresh();
        if (!dst.Exists)
            new DirectoryInfo(dst.FullName).Create();
        var fh = new LibraryMirror(src, dst, mapping, ignoreExtension, new FfMpegConverterAac());
        fh.Mirror().GetAwaiter().GetResult();
    }
}