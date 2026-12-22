// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

namespace VFrames.Core;

public sealed record BatchProgress(
    int VideoIndex,
    int VideoCount,
    string VideoPath,
    string OutputFolder,
    int FramesExtracted,
    int? ExpectedFrames,
    double? ProgressFraction = null);

public sealed record BatchItemResult(
    string VideoPath,
    string OutputFolder,
    int FrameCount,
    int ExitCode,
    bool Success,
    bool Cancelled,
    string? ErrorDetails);

public sealed record BatchResult(IReadOnlyList<BatchItemResult> Items, bool Cancelled);

/// <summary>Processes several videos sequentially, reporting progress and supporting cancellation.</summary>
public sealed class BatchRunner
{
    private readonly FfmpegRunner _runner;

    public BatchRunner(FfmpegRunner runner)
    {
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
    }

    public async Task<BatchResult> RunAsync(
        IReadOnlyList<ExtractionOptions> jobs,
        IProgress<BatchProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var results = new List<BatchItemResult>();
        var cancelled = false;

        for (var index = 0; index < jobs.Count; index++)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                cancelled = true;
                break;
            }

            var job = jobs[index];
            try
            {
                var info = await _runner.ProbeVideoInfoAsync(job.InputPath, cancellationToken).ConfigureAwait(false);
                var effectiveFps = job.Mode == FrameRateMode.Custom ? job.Fps : info.Fps;
                // Auto mode drops duplicate frames, so its final frame count is not known in advance.
                int? expectedFrames = job.Mode != FrameRateMode.Auto
                                      && info.DurationSeconds is > 0
                                      && effectiveFps is > 0
                                      && double.IsFinite(effectiveFps.Value)
                    ? Math.Max(1, (int)Math.Ceiling(info.DurationSeconds.Value * effectiveFps.Value))
                    : null;

                var itemProgress = new ForwardingProgress(p =>
                    progress?.Report(new BatchProgress(index, jobs.Count, job.InputPath, job.OutputFolder, p.FramesExtracted, p.ExpectedFrames, p.ProgressFraction)));

                // Report the start of each video with zero frames so the GUI can clear the progress bar
                // before the next video begins.
                double? startFraction = info.DurationSeconds is > 0 ? 0.0 : null;
                progress?.Report(new BatchProgress(index, jobs.Count, job.InputPath, job.OutputFolder, 0, expectedFrames, startFraction));

                var result = await _runner.ExtractAsync(job, itemProgress, expectedFrames, info.Fps, info.DurationSeconds, cancellationToken).ConfigureAwait(false);
                var success = result.ExitCode == 0;
                results.Add(new BatchItemResult(
                    job.InputPath,
                    job.OutputFolder,
                    result.FrameCount,
                    result.ExitCode,
                    success,
                    false,
                    success ? null : result.ErrorDetails));
            }
            catch (OperationCanceledException)
            {
                cancelled = true;
                results.Add(new BatchItemResult(job.InputPath, job.OutputFolder, 0, -1, false, true, null));
                break;
            }
            catch (Exception ex)
            {
                results.Add(new BatchItemResult(job.InputPath, job.OutputFolder, 0, -1, false, false, ex.Message));
            }
        }

        return new BatchResult(results, cancelled);
    }

    private sealed class ForwardingProgress(Action<ExtractionProgress> handler) : IProgress<ExtractionProgress>
    {
        public void Report(ExtractionProgress value) => handler(value);
    }
}
