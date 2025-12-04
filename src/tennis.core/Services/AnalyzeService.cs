using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using tennis.core;               // IAnalyzerClient, AnalyzerOptions
using tennis.core;               // IAnalyzerClient, AnalyzerOptions
using tennis.domain;
using tennis.domain.Services;
using tennis.model.Models;       // AnalyzeResponse, AnalyzerResultDto, AnalyzeResult, LiveStatus, TennisSession
                                 // AnalyzeResponse, AnalyzerResultDto, AnalyzeResult, LiveStatus, TennisSession

namespace tennis.core.Services
{
    public class AnalyzeService : IAnalyzeService
    {
        private readonly IAnalyzerClient _client;
        private readonly string _publicOutput;

        public AnalyzeService(
            IAnalyzerClient client,
            IConfiguration cfg)
        {
            _client = client;

            // TODO: move to appsettings.json later
            _publicOutput = cfg["Paths:PublicOutput"]
                            ?? @"C:\Users\dell\Downloads\tennis-shot-counter\tennis-shot-counter\output";
        }

        private string? EnsurePublicVideoUrl(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            if (path.StartsWith("/output/", StringComparison.OrdinalIgnoreCase))
                return path;

            if (path.StartsWith(_publicOutput, StringComparison.OrdinalIgnoreCase))
                return "/output/" + Path.GetFileName(path);

            var fileName = Path.GetFileName(path);
            return "/output/" + fileName;
        }

        // --------------------------------------------------------------------
        // 1) Webhook: done
        // --------------------------------------------------------------------
        public Task HandleWebhookDoneAsync(AnalyzerResultDto payload, CancellationToken ct)
        {
            // TODO: if you keep some in-memory store, plug it here.
            // For now, just a stub so it compiles.
            return Task.CompletedTask;
        }

        // --------------------------------------------------------------------
        // 2) Webhook: simple
        // --------------------------------------------------------------------
        public Task HandleSimpleWebhookAsync(string jobId, CancellationToken ct)
        {
            // TODO: same as above; can store a simple "ready" result if needed.
            return Task.CompletedTask;
        }

        // --------------------------------------------------------------------
        // 3) Status
        // --------------------------------------------------------------------
        public Task<tennis.model.Models.LiveStatus?> GetStatusAsync(string jobId, CancellationToken ct)
        {
            return Task.FromResult<tennis.model.Models.LiveStatus?>(null);
        }


        // --------------------------------------------------------------------
        // 4) IsDone
        // --------------------------------------------------------------------
        public Task<(bool Done, string Status, string? Error)> IsDoneAsync(
            string jobId,
            CancellationToken ct)
        {
            // TODO: real implementation based on status
            return Task.FromResult((false, "processing", (string?)null));
        }

        // --------------------------------------------------------------------
        // 5) Save
        // --------------------------------------------------------------------
        public Task<TennisSession> SaveAsync(
            string jobId,
            string? name,
            DateTime? dob,
            int? age,
            bool failed,
            CancellationToken ct)
        {
            // TODO: implement using your actual AppDbContext type instead of DbContext
            throw new NotImplementedException("Implement SaveAsync using your AppDbContext and TennisSession.");
        }

        // --------------------------------------------------------------------
        // 6) Summary
        // --------------------------------------------------------------------
        public Task<AnalyzeResult?> GetSummaryAsync(string jobId, CancellationToken ct)
        {
            // TODO: implement reading AnalyzeResult from DB
            return Task.FromResult<AnalyzeResult?>(null);
        }

        // --------------------------------------------------------------------
        // 7) GetByJob
        // --------------------------------------------------------------------
        public Task<TennisSession?> GetByJobAsync(string jobId, CancellationToken ct)
        {
            // TODO: implement reading TennisSession from DB
            return Task.FromResult<TennisSession?>(null);
        }

        // --------------------------------------------------------------------
        // 8) List
        // --------------------------------------------------------------------
        public Task<IReadOnlyList<AnalyzeResult>> ListAsync(CancellationToken ct)
        {
            // TODO: implement reading all / recent AnalyzeResult from DB
            IReadOnlyList<AnalyzeResult> empty = Array.Empty<AnalyzeResult>();
            return Task.FromResult(empty);
        }

        // --------------------------------------------------------------------
        // 9) Analyze (start job)
        // --------------------------------------------------------------------
        public async Task<tennis.model.Models.AnalyzeResponse> AnalyzeAsync(
      IFormFile file,
      bool saveMp4,
      bool autoThreshold,
      bool ballRelaxed,
      bool ballAllowGreen,
      bool debug,
      string? summaryCsv,
      string? name,
      DateTime? dob,
      int? age,
      string baseUrl,
      CancellationToken ct)
        {
            var jobId = Guid.NewGuid().ToString("N");

            var opts = new AnalyzerOptions
            {
                SaveMp4 = saveMp4,
                AutoThreshold = autoThreshold,
                BallRelaxed = ballRelaxed,
                BallAllowGreen = ballAllowGreen,
                Debug = debug,
                SummaryCsv = summaryCsv
            };

            var webhookUrl = $"{baseUrl}/api/Analyze/webhook/done";

            var extra = new Dictionary<string, string?>
            {
                ["job_id"] = jobId,
                ["webhook_url"] = webhookUrl,
                ["name"] = name ?? string.Empty,
                ["dob"] = dob?.ToString("yyyy-MM-dd") ?? string.Empty,
                ["age"] = age?.ToString() ?? string.Empty
            };

            // NOTE: using the IFormFile overload (4 parameters)
            var resp = await _client.AnalyzeAsync(file, opts, extra, ct);
            if (resp is null)
                throw new InvalidOperationException("Analyzer service did not accept the job.");

            // ⚠️ Use the real property names from your AnalyzeResponse class:
            // If your AnalyzeResponse has 'job_id' and 'status':
            return new tennis.model.Models.AnalyzeResponse
            {
                Job_Id = jobId,
                Status = resp.Status ?? "queued"
            };

            // If instead it has 'JobId' / 'Status', change to:
            // return new AnalyzeResponse { JobId = jobId, Status = resp.Status ?? "queued" };
        }
    }
}
