namespace musicHelper.Converters;

public interface IFileConverter
{
    public void ConvertFile(FileInfo inputPath, FileInfo outputPath);
}