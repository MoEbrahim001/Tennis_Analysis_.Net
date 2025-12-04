using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using tennis.model.Models;   // AnalyzeResponse, AnalyzerResultDto, AnalyzeResult, LiveStatus, TennisSession

namespace tennis.domain.Services
{
    // MUST be public so other projects (tennis.core, tennis.webapi) can see it
    public interface IAnalyzeService
    {
        Task HandleWebhookDoneAsync(AnalyzerResultDto payload, CancellationToken ct);

        Task HandleSimpleWebhookAsync(string jobId, CancellationToken ct);

        Task<tennis.model.Models.LiveStatus?> GetStatusAsync(string jobId, CancellationToken ct);

        Task<tennis.model.Models.AnalyzeResponse> AnalyzeAsync(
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
            CancellationToken ct);

        Task<(bool Done, string Status, string? Error)> IsDoneAsync(string jobId, CancellationToken ct);
        Task<TennisSession> SaveAsync(string jobId, string? name, DateTime? dob, int? age, bool failed, CancellationToken ct);
        Task<AnalyzeResult?> GetSummaryAsync(string jobId, CancellationToken ct);
        Task<TennisSession?> GetByJobAsync(string jobId, CancellationToken ct);
        Task<IReadOnlyList<AnalyzeResult>> ListAsync(CancellationToken ct);
    }

}
