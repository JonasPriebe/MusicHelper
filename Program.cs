using System.CommandLine;
using musicHelper.Actions;

namespace musicHelper;

internal static class Program
{
    private static int Main(string[] args)
    {
        RootCommand rootCommand = new("CommandLine utility for managing music library");

        IEnumerable<BaseCommand> commands =
        [
            new MirrorAction(),
            new ValidateAction()
        ];

        foreach (var cmd in commands)
            rootCommand.Subcommands.Add(cmd.Command);

        return rootCommand.Parse(args).Invoke();
    }
}