using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Tennis.Model;
using tennis.core;

namespace Tennis.Core
{
    public class MetricsIngestService : BackgroundService
    {
        private readonly IAnalyzerClient _client;               // prefer the interface
        private readonly MetricsRepository _repo;
        private readonly ILogger<MetricsIngestService> _log;
        private readonly ConcurrentDictionary<string, byte> _active = new();

        public MetricsIngestService(IAnalyzerClient client, MetricsRepository repo, ILogger<MetricsIngestService> log)
        {
            _client = client;
            _repo = repo;
            _log = log;
        }

        public void Track(string jobId) => _active.TryAdd(jobId, 1);

        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                foreach (var jobId in _active.Keys.ToArray())
                {
                    try
                    {
                        // FIX: pass ct here
                        var env = await _client.GetMetricsAsync(jobId, ct);
                        if (env is null) continue;

                        if (env.rows?.Count > 0)
                            await _repo.UpsertAsync(env.rows);

                        if (string.Equals(env.status, "done", StringComparison.OrdinalIgnoreCase))
                            _active.TryRemove(jobId, out _);
                    }
                    catch (Exception ex)
                    {
                        _log.LogWarning(ex, "poll {JobId}", jobId);
                    }
                }

                await Task.Delay(1000, ct);
            }
        }
    }
}
