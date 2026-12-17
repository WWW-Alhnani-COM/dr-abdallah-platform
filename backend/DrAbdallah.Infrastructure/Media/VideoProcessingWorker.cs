using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using DrAbdallah.Domain.Media;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DrAbdallah.Infrastructure.Media;

public sealed class VideoProcessingWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<VideoProcessingWorker> logger,
    Microsoft.Extensions.Configuration.IConfiguration configuration) : BackgroundService
{
    private const int StorageChunkBytes = 1024 * 1024;
    private const int MaximumDiagnosticCharacters = 16 * 1024;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await MarkExpiredJobsFailedAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessNextAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Video processing worker iteration failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        }
    }

    private async Task MarkExpiredJobsFailedAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var staleBefore = DateTimeOffset.UtcNow.AddHours(-12);
        var staleSessionIds = await db.VideoProcessingJobs.AsNoTracking()
            .Where(x => x.Status == "processing" && x.StartedAt != null && x.StartedAt < staleBefore)
            .Select(x => x.UploadSessionId)
            .ToListAsync(cancellationToken);
        if (staleSessionIds.Count == 0) return;

        var staleSessions = await db.VideoUploadSessions.AsNoTracking()
            .Where(x => staleSessionIds.Contains(x.Id))
            .Select(x => new { x.Id, x.SourceAssetId })
            .ToListAsync(cancellationToken);
        var sourceIds = staleSessions.Where(x => x.SourceAssetId != null)
            .Select(x => x.SourceAssetId!.Value).ToArray();

        await db.VideoProcessingJobs
            .Where(x => staleSessionIds.Contains(x.UploadSessionId) && x.Status == "processing" &&
                        x.StartedAt != null && x.StartedAt < staleBefore)
            .ExecuteUpdateAsync(update => update
                .SetProperty(x => x.Status, "failed")
                .SetProperty(x => x.LastError, "Processing lease expired after an interrupted worker.")
                .SetProperty(x => x.CompletedAt, DateTimeOffset.UtcNow), cancellationToken);

        await db.VideoUploadSessions.Where(x => staleSessionIds.Contains(x.Id))
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.Status, "failed"), cancellationToken);
        if (sourceIds.Length > 0)
            await db.MediaAssets.Where(x => sourceIds.Contains(x.Id))
                .ExecuteUpdateAsync(update => update.SetProperty(x => x.Status, "failed"), cancellationToken);

        logger.LogWarning("Marked {Count} expired video processing jobs as failed.", staleSessionIds.Count);
    }

    private async Task ProcessNextAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var candidateId = await db.VideoProcessingJobs
            .Where(x => x.Status == "pending")
            .OrderBy(x => x.CreatedAt)
            .Select(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (candidateId == Guid.Empty) return;

        var startedAt = DateTimeOffset.UtcNow;
        var claimed = await db.VideoProcessingJobs
            .Where(x => x.Id == candidateId && x.Status == "pending")
            .ExecuteUpdateAsync(update => update
                .SetProperty(x => x.Status, "processing")
                .SetProperty(x => x.StartedAt, startedAt)
                .SetProperty(x => x.Attempts, x => x.Attempts + 1), cancellationToken);
        if (claimed == 0) return;

        var job = await db.VideoProcessingJobs.SingleAsync(x => x.Id == candidateId, cancellationToken);
        var session = await db.VideoUploadSessions.SingleAsync(x => x.Id == job.UploadSessionId, cancellationToken);
        if (session.SourceAssetId is null)
        {
            job.Status = "failed";
            job.LastError = "Upload session has no source asset.";
            job.CompletedAt = DateTimeOffset.UtcNow;
            session.Status = "failed";
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        var source = await db.MediaAssets.SingleAsync(x => x.Id == session.SourceAssetId.Value, cancellationToken);
        session.Status = "processing";
        source.Status = "processing";
        await db.SaveChangesAsync(cancellationToken);

        var workDirectory = Path.Combine(Path.GetTempPath(), "dr-abdallah-media", job.Id.ToString("N"));
        try
        {
            Directory.CreateDirectory(workDirectory);
            var inputPath = Path.Combine(workDirectory, "source.bin");
            await using (var output = new FileStream(inputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, StorageChunkBytes, useAsync: true))
            {
                var chunks = db.MediaChunks.AsNoTracking()
                    .Where(x => x.AssetId == source.Id)
                    .OrderBy(x => x.ChunkIndex)
                    .AsAsyncEnumerable();
                await foreach (var chunk in chunks.WithCancellation(cancellationToken))
                    await output.WriteAsync(chunk.Data, cancellationToken);
            }

            var ffmpeg = configuration["Media:FFmpegPath"] ?? "ffmpeg";
            var timeoutMinutes = Math.Clamp(configuration.GetValue<int?>("Media:FFmpegTimeoutMinutes") ?? 60, 5, 240);
            foreach (var height in new[] { 360, 480, 720, 1080 })
            {
                var renditionDirectory = Path.Combine(workDirectory, $"v{height}");
                Directory.CreateDirectory(renditionDirectory);
                var playlistPath = Path.Combine(renditionDirectory, "index.m3u8");
                var segmentPattern = Path.Combine(renditionDirectory, "segment_%05d.ts");
                var start = new ProcessStartInfo(ffmpeg)
                {
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                foreach (var argument in new[]
                {
                    "-nostdin", "-y", "-i", inputPath, "-vf", $"scale=-2:{height}",
                    "-c:v", "libx264", "-threads", "2", "-preset", "veryfast", "-crf", "23",
                    "-c:a", "aac", "-b:a", height <= 480 ? "96k" : "128k",
                    "-max_muxing_queue_size", "1024",
                    "-f", "hls", "-hls_time", "6", "-hls_playlist_type", "vod",
                    "-hls_segment_filename", segmentPattern, playlistPath
                }) start.ArgumentList.Add(argument);

                await RunFfmpegAsync(start, height, TimeSpan.FromMinutes(timeoutMinutes), cancellationToken);
                if (!File.Exists(playlistPath))
                    throw new InvalidOperationException($"FFmpeg {height}p did not produce an HLS playlist.");

                var rendition = new MediaAsset
                {
                    Id = Guid.NewGuid(), LessonId = source.LessonId, ParentAssetId = source.Id,
                    Version = source.Version, Kind = "rendition", RenditionHeight = height,
                    FileName = $"v{height}/index.m3u8", ContentType = "application/vnd.apple.mpegurl",
                    Status = "ready", CreatedAt = DateTimeOffset.UtcNow
                };
                var lines = await File.ReadAllLinesAsync(playlistPath, cancellationToken);
                var rewritten = new List<string>(lines.Length);
                var segmentIndex = 0;
                foreach (var line in lines)
                {
                    var candidate = line.Trim();
                    if (candidate.Length == 0 || candidate.StartsWith('#'))
                    {
                        rewritten.Add(line);
                        continue;
                    }

                    var segmentPath = Path.Combine(renditionDirectory, Path.GetFileName(candidate));
                    if (!File.Exists(segmentPath)) throw new InvalidDataException($"FFmpeg segment missing: {candidate}");
                    var segmentBytes = await File.ReadAllBytesAsync(segmentPath, cancellationToken);
                    var segment = new MediaAsset
                    {
                        Id = Guid.NewGuid(), LessonId = source.LessonId, ParentAssetId = rendition.Id,
                        Version = source.Version, Kind = "segment", SegmentIndex = segmentIndex++,
                        FileName = Path.GetFileName(candidate), ContentType = "video/mp2t",
                        ByteLength = segmentBytes.LongLength,
                        Sha256 = Convert.ToHexString(SHA256.HashData(segmentBytes)).ToLowerInvariant(),
                        Status = "ready", CreatedAt = DateTimeOffset.UtcNow
                    };
                    db.MediaAssets.Add(segment);
                    for (var offset = 0; offset < segmentBytes.Length; offset += StorageChunkBytes)
                    {
                        var length = Math.Min(StorageChunkBytes, segmentBytes.Length - offset);
                        var data = segmentBytes.AsSpan(offset, length).ToArray();
                        db.MediaChunks.Add(new MediaChunk
                        {
                            Id = Guid.NewGuid(), AssetId = segment.Id, ChunkIndex = offset / StorageChunkBytes,
                            Data = data, ByteLength = length,
                            Sha256 = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant()
                        });
                    }
                    rewritten.Add($"__SEGMENT:{segment.Id:D}__");
                }

                rendition.ManifestText = string.Join("\n", rewritten);
                db.MediaAssets.Add(rendition);
                await db.SaveChangesAsync(cancellationToken);
            }

            source.Status = "ready";
            source.ByteLength = session.TotalBytes;
            source.Sha256 = session.ExpectedSha256 ?? string.Empty;
            session.Status = "processed";
            job.Status = "completed";
            job.CompletedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Processed video asset {AssetId} into four HLS renditions.", source.Id);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await DeletePartialOutputsAsync(db, source.Id);
            source.Status = "queued";
            session.Status = "queued";
            job.Status = "pending";
            job.StartedAt = null;
            job.LastError = null;
            await db.SaveChangesAsync(CancellationToken.None);
            throw;
        }
        catch (Exception exception)
        {
            await DeletePartialOutputsAsync(db, source.Id);
            source.Status = "failed";
            session.Status = "failed";
            job.Status = "failed";
            job.LastError = exception.Message.Length > 2000 ? exception.Message[..2000] : exception.Message;
            job.CompletedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(CancellationToken.None);
            logger.LogError(exception, "Video processing failed for upload {UploadId}.", session.Id);
        }
        finally
        {
            try { Directory.Delete(workDirectory, recursive: true); }
            catch (Exception exception) { logger.LogWarning(exception, "Unable to remove media temp directory {Directory}.", workDirectory); }
        }
    }

    private static async Task DeletePartialOutputsAsync(AppDbContext db, Guid sourceAssetId)
    {
        var renditionIds = await db.MediaAssets.AsNoTracking()
            .Where(x => x.ParentAssetId == sourceAssetId && x.Kind == "rendition")
            .Select(x => x.Id)
            .ToListAsync(CancellationToken.None);
        if (renditionIds.Count == 0) return;

        var segmentIds = await db.MediaAssets.AsNoTracking()
            .Where(x => x.ParentAssetId != null && renditionIds.Contains(x.ParentAssetId.Value) && x.Kind == "segment")
            .Select(x => x.Id)
            .ToListAsync(CancellationToken.None);
        if (segmentIds.Count > 0)
        {
            await db.MediaChunks.Where(x => x.AssetId != null && segmentIds.Contains(x.AssetId.Value)).ExecuteDeleteAsync(CancellationToken.None);
            await db.MediaAssets.Where(x => segmentIds.Contains(x.Id)).ExecuteDeleteAsync(CancellationToken.None);
        }
        await db.MediaAssets.Where(x => renditionIds.Contains(x.Id)).ExecuteDeleteAsync(CancellationToken.None);
    }

    private static async Task RunFfmpegAsync(
        ProcessStartInfo start, int height, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Unable to start FFmpeg.");
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        var stderrTask = ReadBoundedTextAsync(process.StandardError, MaximumDiagnosticCharacters, timeoutSource.Token);
        var stdoutTask = process.StandardOutput.BaseStream.CopyToAsync(Stream.Null, timeoutSource.Token);
        try
        {
            await process.WaitForExitAsync(timeoutSource.Token);
        }
        catch (OperationCanceledException)
        {
            try
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException) { }
            await process.WaitForExitAsync(CancellationToken.None);
            try { await Task.WhenAll(stderrTask, stdoutTask); }
            catch (OperationCanceledException) { }
            if (cancellationToken.IsCancellationRequested) throw;
            throw new TimeoutException($"FFmpeg {height}p exceeded the {timeout.TotalMinutes:0}-minute processing limit.");
        }

        var stderr = await stderrTask;
        await stdoutTask;
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"FFmpeg {height}p failed with exit code {process.ExitCode}: {stderr}");
    }

    private static async Task<string> ReadBoundedTextAsync(
        StreamReader reader, int maximumCharacters, CancellationToken cancellationToken)
    {
        var buffer = new char[4096];
        var result = new StringBuilder(Math.Min(maximumCharacters, 4096));
        int read;
        while ((read = await reader.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
        {
            result.Append(buffer, 0, read);
            if (result.Length > maximumCharacters)
                result.Remove(0, result.Length - maximumCharacters);
        }
        return result.ToString();
    }
}
