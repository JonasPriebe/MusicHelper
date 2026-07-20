namespace musicHelper;

public static class Util
{
    public static string NormalizeExtension(string extension)
    {
        return "." + extension.Replace(".", "");
    }
}