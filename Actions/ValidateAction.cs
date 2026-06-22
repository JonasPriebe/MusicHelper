using System.CommandLine;
using musicHelper.Mirroring;

namespace musicHelper.Actions;

internal sealed class ValidateAction : BaseCommand
{

    
    public override Command Command { get; }
    
    public ValidateAction()
    {
        Command = new Command("validate", "Validate a source directory and its mirror for consistency.")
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
            throw new DirectoryNotFoundException(dst.FullName);
        var fh = new LibraryMirror(src, dst, mapping,ignoreExtension, null);
        
        fh.Validate();
    }
}
