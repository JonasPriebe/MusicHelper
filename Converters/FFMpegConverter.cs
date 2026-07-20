using FFMpegCore;
using FFMpegCore.Enums;

namespace musicHelper.Converters;

public class FfMpegConverterAac : IFileConverter
{
    public void ConvertFile(FileInfo inputPath, FileInfo outputPath)
    {
        FFMpegArguments
            .FromFileInput(inputPath)
            .OutputToFile(outputPath.FullName, false, options => options
                .ForceFormat("ipod")
                .WithAudioCodec(AudioCodec.Aac)
                .WithAudioBitrate(256)
                .WithCustomArgument("-aac_pns 0")
                .WithAudioSamplingRate(44100)
                .WithCustomArgument("-map 0:a:0")
                .WithCustomArgument("-map 0:v:0?")
                .WithCustomArgument("-c:v copy")
                .WithCustomArgument("-disposition:v attached_pic")
                .WithCustomArgument("-map_metadata 0")
                .WithCustomArgument("-threads 1")
            )
            .ProcessSynchronously(true);
    }
}