using System.Collections.Concurrent;

namespace tennis.webapi
{
    public class PendingAnalysis
    {
        public string JobId { get; init; } = default!;
        public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

        // optional metadata you may want to show later
        public string? Name { get; set; }
        public DateTime? DOB { get; set; }
        public int? Age { get; set; }

        // set by webhook when analysis finishes
        public tennis.webapi.Controllers.AnalyzeController.AnalyzerDoneDto? Result { get; set; }
        public string Status =>
            Result is null ? "processing" :
            !string.IsNullOrEmpty(Result.Error) ? "failed" : "ready"; // "ready" = done but not saved
    }

    public interface IAnalysisStore
    {
        void Enqueue(PendingAnalysis item);
        bool TryGet(string jobId, out PendingAnalysis? item);
        bool Remove(string jobId);
        void SetResult(string jobId, tennis.webapi.Controllers.AnalyzeController.AnalyzerDoneDto dto);
    }

    public class InMemoryAnalysisStore : IAnalysisStore
    {
        private readonly ConcurrentDictionary<string, PendingAnalysis> _map = new();

        public void Enqueue(PendingAnalysis item) => _map[item.JobId] = item;

        public bool TryGet(string jobId, out PendingAnalysis? item) =>
            _map.TryGetValue(jobId, out item);

        public bool Remove(string jobId) => _map.TryRemove(jobId, out _);

        public void SetResult(string jobId, tennis.webapi.Controllers.AnalyzeController.AnalyzerDoneDto dto)
        {
            if (_map.TryGetValue(jobId, out var item)) item.Result = dto;
        }
    }
}
