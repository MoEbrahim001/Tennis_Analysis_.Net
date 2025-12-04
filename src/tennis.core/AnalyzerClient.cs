using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using tennis.model.Models; // AnalyzeResult DTO your UI expects
using MetricsEnvelope = Tennis.Model.MetricsEnvelope;

namespace tennis.core
{
    public interface IAnalyzerClient
    {
        Task<AnalyzeResult?> GetResultAsync(string jobId, CancellationToken ct);
        Task<LiveStatus?> GetStatusAsync(string jobId, CancellationToken ct);
        Task<MetricsEnvelope?> GetMetricsAsync(string jobId, CancellationToken ct);
        Task<AnalyzeResponse?> AnalyzeAsync(
            IFormFile file,
            AnalyzerOptions? options = null,
            IDictionary<string, string>? extraFormFields = null,
            CancellationToken ct = default);
    }

    /// <summary>
    /// Pure HTTP client for the analyzer service (no EF/DbContext here).
    /// If you want to merge DB+live later, do that in the WebAPI project.
    /// </summary>
    public sealed class AnalyzerClient : IAnalyzerClient
    {
        private readonly HttpClient _http;   // BaseAddress must point at analyzer service

        public AnalyzerClient(HttpClient http)
        {
            _http = http;
        }

        /// <summary>
        /// Build a full result for the UI using live status only (no DB in tennis.core).
        /// </summary>
        public async Task<AnalyzeResult?> GetResultAsync(string jobId, CancellationToken ct)
        {
            var live = await GetStatusAsync(jobId, ct);
            if (live == null) return null;

            // Map LiveStatus -> AnalyzeResult
            return new AnalyzeResult
            {
                JobId = jobId,
                TotalShots = live.TotalShots,
                Forehand = live.Forehand,
                Backhand = live.Backhand,
                RacketHand = live.RacketHand,
                ModelFps = live.ModelFps,
                AvgBallSpeed = live.AvgBallSpeed,
                VideoPath = live.VideoPath,
                CreatedAt = live.CreatedAt ?? DateTime.UtcNow,
                Name = live.Name,
                Dob = live.Dob,
                Age = live.Age,
                Status = (byte?)live.StatusCode,
                Error = live.Error
            };
        }

        public async Task<AnalyzeResponse?> AnalyzeAsync(
       IFormFile file,
       AnalyzerOptions? options = null,
       IDictionary<string, string>? extraFormFields = null,
       CancellationToken ct = default)
        {
            options ??= new AnalyzerOptions();
            using var content = new MultipartFormDataContent();

            try
            {
                // video
                content.Add(new StreamContent(file.OpenReadStream()), "file", file.FileName);

                // flags (snake_case)
                content.Add(new StringContent(options.SaveMp4.ToString()), "save_mp4");
                content.Add(new StringContent(options.AutoThreshold.ToString()), "auto_threshold");
                content.Add(new StringContent(options.BallRelaxed.ToString()), "ball_relaxed");
                content.Add(new StringContent(options.BallAllowGreen.ToString()), "ball_allow_green");
                content.Add(new StringContent(options.Debug.ToString()), "debug");
                if (!string.IsNullOrWhiteSpace(options.SummaryCsv))
                    content.Add(new StringContent(options.SummaryCsv!), "summary_csv");

                // extra user/job fields
                if (extraFormFields != null)
                {
                    foreach (var kv in extraFormFields)
                        content.Add(new StringContent(kv.Value ?? string.Empty), kv.Key);
                }

                //
                // ?? FIX: catch timeout, network disconnects, or service down
                //
                using var resp = await _http.PostAsync("analyze", content, ct);

                if (!resp.IsSuccessStatusCode)
                {
                    // service reachable but returned error
                    return null;
                }

                return await resp.Content.ReadFromJsonAsync<AnalyzeResponse>(cancellationToken: ct);
            }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested)
            {
                // ?? HttpClient timed out
                Console.WriteLine("? AnalyzerClient: request TIMED OUT.");
                return null;
            }
            catch (HttpRequestException ex)
            {
                // ?? service unreachable / connection refused
                Console.WriteLine($"? AnalyzerClient: analyzer service unreachable: {ex.Message}");
                return null;
            }
            catch (Exception ex)
            {
                // unexpected exception
                Console.WriteLine($"? AnalyzerClient: unexpected error: {ex.Message}");
                return null;
            }
        }


        public async Task<LiveStatus?> GetStatusAsync(string jobId, CancellationToken ct)
        {
            try
            {
                return await _http.GetFromJsonAsync<LiveStatus>($"/api/Analyze/status/{jobId}", ct);
            }
            catch
            {
                return null;
            }
        }

        public Task<MetricsEnvelope?> GetMetricsAsync(string jobId, CancellationToken ct)
            => _http.GetFromJsonAsync<MetricsEnvelope>($"/metrics/{jobId}", ct);
    }

    // ===== Simple DTOs (keep or remove if you already have them elsewhere) =====

    public sealed class AnalyzeResponse
    {
        public string? JobId { get; set; }
        public string? Status { get; set; } // e.g., "queued"
    }

    public sealed class LiveStatus
    {
        public int? TotalShots { get; set; }
        public int? Forehand { get; set; }
        public int? Backhand { get; set; }
        public string? RacketHand { get; set; }
        public double? ModelFps { get; set; }
        public double? AvgBallSpeed { get; set; }
        public string? VideoPath { get; set; }
        public DateTime? CreatedAt { get; set; }
        public int? StatusCode { get; set; }
        public string? Name { get; set; }
        public string? Dob { get; set; }
        public int? Age { get; set; }
        public string? Error { get; set; }
    }

    public sealed class AnalyzerOptions
    {
        public bool SaveMp4 { get; set; } = true;
        public bool AutoThreshold { get; set; } = true;
        public bool BallRelaxed { get; set; } = true;
        public bool BallAllowGreen { get; set; } = true;
        public bool Debug { get; set; } = false;
        public string? SummaryCsv { get; set; }
    }
}
