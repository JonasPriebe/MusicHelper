using System.Diagnostics;

namespace musicHelper.Monitoring;

public static class ThroughPutMetrics
{
    public static async Task ReportThrouput(Func<long> getBytes, Func<long> getCount, long totalBytes, Stopwatch stopwatch, TimeSpan interval, 
        CancellationToken ct)
    {
        long lastBytes = 0;
        var lastElapsed = TimeSpan.Zero;

        try
        {
            using var timer = new PeriodicTimer(interval);
            while (await timer.WaitForNextTickAsync(ct))
            {
                var currentBytes = getBytes();
                var currentElapsed = stopwatch.Elapsed;

                var deltaSeconds = (currentElapsed - lastElapsed).TotalSeconds;
                var instantRate = deltaSeconds > 0 ? (currentBytes - lastBytes) / deltaSeconds : 0;
                var avgRate = currentElapsed.TotalSeconds > 0
                    ? currentBytes / currentElapsed.TotalSeconds
                    : 0;

                var remainingBytes = totalBytes - currentBytes;
                var etaSeconds = avgRate > 0 ? remainingBytes / avgRate : 0;
                var eta = TimeSpan.FromSeconds(etaSeconds);

                Console.WriteLine(
                    $"[{currentElapsed:mm\\:ss}] files moved: {getCount()}, {FormatBytes(currentBytes)}/{FormatBytes(totalBytes)} | " +
                    $"{FormatRate(instantRate)} (rate in last {interval.TotalSeconds:F0}s) | " +
                    $"{FormatRate(avgRate)} (avg) | " +
                    $"ETA: {FormatEta(eta)}");

                lastBytes = currentBytes;
                lastElapsed = currentElapsed;
            }
        }
        catch (OperationCanceledException)
        {
            
        }
    }
    
    private static string FormatEta(TimeSpan eta)
    {
        if (eta <= TimeSpan.Zero || eta == TimeSpan.MaxValue)
            return "--:--";

        return eta.TotalHours >= 1
            ? $"{(int)eta.TotalHours:D2}:{eta.Minutes:D2}:{eta.Seconds:D2}"
            : $"{eta.Minutes:D2}:{eta.Seconds:D2}";
    }
    private static string FormatBytes(long bytes)
    {
        double mb = bytes / (1024.0 * 1024.0);
        return mb >= 1024
            ? $"{mb / 1024.0:F2} GB"
            : $"{mb:F1} MB";
    }

    private static string FormatRate(double bytesPerSecond)
    {
        double mbps = bytesPerSecond / (1024.0 * 1024.0);
        return $"{mbps:F2} MB/s";
    }
}