namespace musicHelper.Mirroring;

public interface ILibraryMirror
{
    Task Mirror(CancellationToken cts);
    void Validate();
}