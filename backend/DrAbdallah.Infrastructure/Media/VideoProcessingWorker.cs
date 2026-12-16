using System.Diagnostics;
using System.Security.Cryptography;
using DrAbdallah.Domain.Media;
using DrAbdallah.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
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

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using (var startupScope = scopeFactory.CreateAsyncScope())
        {
            var startupDb = startupScope.ServiceProvider.GetRequiredService<AppDbContext>();
            await startupDb.VideoProcessingJobs.Where(x => x.Status == "processing")
                .ExecuteUpdateAsync(update => update.SetProperty(x => x.Status, "pending"), stoppingToken);
        }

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

    private async Task ProcessNextAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var job = await db.VideoProcessingJobs
            .Where(x => x.Status == "pending")
            .OrderBy(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (job is null) return;

        job.Status = "processing";
        job.Attempts++;
        job.StartedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var session = await db.VideoUploadSessions.SingleAsync(x => x.Id == job.UploadSessionId, cancellationToken);
        var source = await db.MediaAssets.SingleAsync(x => x.Id == session.SourceAssetId, cancellationToken);
        session.Status = "processing";
        source.Status = "processing";
        await db.SaveChangesAsync(cancellationToken);
        var workDirectory = Path.Combine(Path.GetTempPath(), "dr-abdallah-media", job.Id.ToString("N"));
        Directory.CreateDirectory(workDirectory);

        try
        {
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
                    "-y", "-i", inputPath, "-vf", $"scale=-2:{height}",
                    "-c:v", "libx264", "-preset", "veryfast", "-crf", "23",
                    "-c:a", "aac", "-b:a", height <= 480 ? "96k" : "128k",
                    "-f", "hls", "-hls_time", "6", "-hls_playlist_type", "vod",
                    "-hls_segment_filename", segmentPattern, playlistPath
                }) start.ArgumentList.Add(argument);

                using var process = Process.Start(start) ?? throw new InvalidOperationException("Unable to start FFmpeg.");
                var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
                await process.WaitForExitAsync(cancellationToken);
                var stderr = await stderrTask;
                if (process.ExitCode != 0 || !File.Exists(playlistPath))
                    throw new InvalidOperationException($"FFmpeg {height}p failed: {stderr}");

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
        catch (Exception exception)
        {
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
}
