using Azure.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using tennis.core;
using Tennis.ViewModel;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using tennis.core;                     // <-- keep lowercase to match your project
using Tennis.ViewModel;
// using Tennis.Model;
using tennis.webapi;                   // AppDbContext
using Tennis.Domain;
using tennis.model.Models;             // TennisSession
using Microsoft.Extensions.Configuration;
using System.IO;
using Microsoft.AspNetCore.Hosting;
using CoreAnalyzerOptions = tennis.core.AnalyzerOptions;

namespace tennis.webapi.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // /api/analyze
    [IgnoreAntiforgeryToken]
    public class AnalyzeController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _cfg;
        private readonly IAnalysisStore _store;
        private readonly IWebHostEnvironment _env;
        private readonly IAnalyzerClient _client;

        public AnalyzeController(IAnalyzerClient client, AppDbContext db, IConfiguration cfg, IAnalysisStore store, IWebHostEnvironment env)
        {
            _client = client;
            _db = db;
            _cfg = cfg;
            _store = store;
            _env = env;
        }

        private readonly string _publicOutput =
     @"C:\Users\dell\Downloads\tennis-shot-counter\tennis-shot-counter\output";

        private string EnsurePublicVideoUrl(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            // 1) If Python already gave us a URL like "/output/xxx.mp4"
            if (path.StartsWith("/output/", StringComparison.OrdinalIgnoreCase))
                return path;

            // 2) If it's a full physical path under our output folder
            if (path.StartsWith(_publicOutput, StringComparison.OrdinalIgnoreCase))
                return "/output/" + Path.GetFileName(path);

            // 3) If it's something like "output\xxx.mp4" or "output/xxx.mp4"
            var fileName = Path.GetFileName(path);
            return "/output/" + fileName;
        }


        // ---------- webhook payload ----------
        public record AnalyzerWebhookPayload(
            string job_id,
            int? total_shots,
            int? forehand,
            int? backhand,
            double? avg_ball_speed,
            double? model_fps,
            string? racket_hand,
            string? video_path,
            string? error
        );

        // ---------- webhook: analyzer calls this when it finishes ----------
        [HttpPost("webhook/done")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult WebhookDone([FromBody] AnalyzerWebhookPayload body)
        {
            if (string.IsNullOrWhiteSpace(body.job_id))
                return BadRequest("Missing job_id.");

            var dto = new AnalyzerDoneDto(
                JobId: body.job_id,
                TotalShots: body.total_shots ?? 0,
                Forehand: body.forehand ?? 0,
                Backhand: body.backhand ?? 0,
                AvgBallSpeed: body.avg_ball_speed,
                ModelFps: body.model_fps,
                RacketHand: body.racket_hand,
                VideoPath: body.video_path,
                Error: body.error
            );

            _store.SetResult(body.job_id, dto);
            return Ok(new { ok = true });
        }
        [HttpPost("webhook/simple")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult SimpleWebhook([FromQuery] string jobId)
        {
            if (string.IsNullOrWhiteSpace(jobId))
                return BadRequest("Missing jobId.");

            // Mark ready with default data; tweak defaults if you want
            var dto = new AnalyzerDoneDto(
                JobId: jobId,
                TotalShots: 0,
                Forehand: 0,
                Backhand: 0,
                AvgBallSpeed: null,
                ModelFps: null,
                RacketHand: null,
                VideoPath: null,
                Error: null
            );

            _store.SetResult(jobId, dto);
            return Ok(new { ok = true, jobId, status = "ready" });
        }

        // ---------- live status (Angular: GET /api/Analyze/status/{jobId}) ----------
        // ---------- live status (GET /api/Analyze/status/{jobId}) ----------
        // GET /api/Analyze/status/{jobId}
        [HttpGet("status/{jobId}")]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
        public async Task<IActionResult> Status([FromRoute] string jobId)
        {
            // DB fallback first
            var saved = await _db.Set<TennisSession>().AsNoTracking().FirstOrDefaultAsync(s => s.JobId == jobId);
            if (saved is not null)
            {
                return Ok(new
                {
                    jobId,
                    status = "ready",
                    totalShots = saved.TotalShots,
                    forehand = saved.Forehand,
                    backhand = saved.Backhand,
                    avgBallSpeed = saved.AvgBallSpeed,
                    modelFps = saved.ModelFps,
                    racketHand = saved.RacketHand,
                    videoPath = EnsurePublicVideoUrl(saved.VideoPath),
                    error = (string?)null
                });
            }

            // Try memory next
            if (_store.TryGet(jobId, out var pending) && pending is not null)
            {
                if (pending.Status == "ready" && pending.Result is not null)
                {
                    var r = pending.Result;
                    return Ok(new
                    {
                        jobId,
                        status = "ready",
                        totalShots = r.TotalShots,
                        forehand = r.Forehand,
                        backhand = r.Backhand,
                        avgBallSpeed = r.AvgBallSpeed,
                        modelFps = r.ModelFps,
                        racketHand = r.RacketHand,
                        videoPath = EnsurePublicVideoUrl(r.VideoPath),
                        error = r.Error
                    });
                }
                if (pending.Status == "failed")
                    return Ok(new { jobId, status = "failed", error = pending.Result?.Error });
            }

            // Finally ask analyzer
            try
            {
                var st = await _client.GetStatusAsync(jobId, HttpContext.RequestAborted);
                if (st is null) return Ok(new { jobId, status = "processing" });

                var isReady = !string.IsNullOrWhiteSpace(st.VideoPath);
                return Ok(new
                {
                    jobId,
                    status = isReady ? "ready" : "processing",
                    totalShots = st.TotalShots,
                    forehand = st.Forehand,
                    backhand = st.Backhand,
                    avgBallSpeed = st.AvgBallSpeed,
                    modelFps = st.ModelFps,
                    racketHand = st.RacketHand,
                    videoPath = EnsurePublicVideoUrl(st.VideoPath),
                    error = st.Error
                });
            }
            catch
            {
                return Ok(new { jobId, status = "processing" });
            }
        }

        // GET /api/Analyze/done/{jobId}
        [HttpGet("done/{jobId}")]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
        public async Task<IActionResult> IsDone([FromRoute] string jobId)
        {
            // Memory fast-path
            if (_store.TryGet(jobId, out var pending) && pending is not null)
            {
                if (pending.Status == "ready")
                    return Ok(new { jobId, done = true, status = "ready", error = (string?)null });

                if (pending.Status == "failed")
                    return Ok(new { jobId, done = false, status = "failed", error = pending.Result?.Error });
            }

            // Ask analyzer directly
            try
            {
                var st = await _client.GetStatusAsync(jobId, HttpContext.RequestAborted);
                var isReady = st is not null && !string.IsNullOrWhiteSpace(st!.VideoPath);
                if (isReady)
                {
                    // cache for next calls
                    var dto = new AnalyzerDoneDto(
                        JobId: jobId,
                        TotalShots: st!.TotalShots ?? 0,
                        Forehand: st.Forehand ?? 0,
                        Backhand: st.Backhand ?? 0,
                        AvgBallSpeed: st.AvgBallSpeed,
                        ModelFps: st.ModelFps,
                        RacketHand: st.RacketHand,
                        VideoPath: st.VideoPath,
                        Error: st.Error
                    );
                    _store.SetResult(jobId, dto);
                    return Ok(new { jobId, done = true, status = "ready", error = (string?)null });
                }

                return Ok(new { jobId, done = false, status = "processing", error = (string?)null });
            }
            catch
            {
                return Ok(new { jobId, done = false, status = "processing", error = (string?)null });
            }
        }
        public sealed class SavePayload
        {
            public string? Name { get; set; }
            public DateTime? DOB { get; set; }
            public int? Age { get; set; }
        }

        [HttpPost("save/{jobId}")]
        [ProducesResponseType(typeof(TennisSession), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Save(
         [FromRoute] string jobId,
         [FromBody] SavePayload? body,
         [FromQuery] bool failed = false)
        {
            if (!_store.TryGet(jobId, out var pending) || pending is null)
                return NotFound("Unknown job.");

            var r = pending.Result;

            var name = body?.Name ?? pending.Name;
            var dob = body?.DOB ?? pending.DOB;
            var age = body?.Age ?? pending.Age;

            // compute age if needed
            if (age == null && dob != null)
            {
                var today = DateTime.UtcNow.Date;
                var a = today.Year - dob.Value.Year;
                if (dob.Value.Date > today.AddYears(-a)) a--;
                age = a;
            }

            if (failed || r is null || pending.Status != "ready")
            {
                var failedSession = new TennisSession
                {
                    JobId = jobId,
                    Name = name,
                    DOB = dob,
                    Age = age,
                    Status = 2,                // 2 = failed
                    CreatedAt = DateTime.UtcNow,
                    // all analysis fields stay null
                };

                _db.Add(failedSession);
                await _db.SaveChangesAsync();
                _store.Remove(jobId);

                return Ok(failedSession);
            }

            var session = new TennisSession
            {
                JobId = r.JobId,
                Name = name,
                DOB = dob,
                Age = age,
                TotalShots = r.TotalShots,
                Forehand = r.Forehand,
                Backhand = r.Backhand,
                AvgBallSpeed = r.AvgBallSpeed,
                ModelFps = r.ModelFps,
                RacketHand = r.RacketHand,
                VideoPath = EnsurePublicVideoUrl(r.VideoPath),
                CreatedAt = DateTime.UtcNow,
                Status = 3                   // 3 = ready (as you already use)
            };

            _db.Add(session);
            await _db.SaveChangesAsync();

            _store.Remove(jobId);

            return Ok(session);
        }

        public record AnalysisSummaryDto(
     int? TotalShots,
     int? Forehand,
     int? Backhand,
     string? RacketHand,
     double? ModelFps,
     double? AvgBallSpeed,
     DateTime? CreatedAt
 );

        // Wrapper that includes status for clarity
        public record SummaryResponse(
            string JobId,
            string Status, // "processing" | "ready"
            AnalysisSummaryDto? Data
        );

        [HttpGet("summary/{jobId}")]
        [ProducesResponseType(typeof(SummaryResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> Summary([FromRoute] string jobId)
        {
            // 1) In-memory (pending) first
            if (_store.TryGet(jobId, out var pending) && pending is not null)
            {
                if (pending.Result is not null) // job finished
                {
                    var r = pending.Result;
                    return Ok(new SummaryResponse(
                        jobId, "ready",
                        new AnalysisSummaryDto(
                            r.TotalShots, r.Forehand, r.Backhand,
                            r.RacketHand, r.ModelFps, r.AvgBallSpeed,
                            DateTime.UtcNow // not saved yet; a placeholder timestamp
                        )));
                }

                // still processing — return empty data (no 404)
                return Ok(new SummaryResponse(jobId, "processing", null));
            }

            // 2) DB fallback (after Save)
            var entity = await _db.Set<TennisSession>().FirstOrDefaultAsync(s => s.JobId == jobId);
            if (entity is not null)
            {
                return Ok(new SummaryResponse(
                    jobId, "ready",
                    new AnalysisSummaryDto(
                        entity.TotalShots, entity.Forehand, entity.Backhand,
                        entity.RacketHand, entity.ModelFps, entity.AvgBallSpeed,
                        entity.CreatedAt
                    )));
            }

            // Unknown job id (typo or wrong env)
            return Ok(new SummaryResponse(jobId, "processing", null));
        }
        // ---------- fetch a saved session by its job id (Angular: GET /api/Analyze/by-job/{jobId}) ----------
        [HttpGet("by-job/{jobId}")]
        [ProducesResponseType(typeof(TennisSession), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ByJob([FromRoute] string jobId)
        {
            var entity = await _db.Set<TennisSession>()
                .FirstOrDefaultAsync(s => s.JobId == jobId);

            if (entity is null) return NotFound();
            return Ok(entity);
        }

        // ---------- list saved sessions (Angular: GET /api/Analyze/list) ----------
        [HttpGet("list")]
        public async Task<IActionResult> List()
        {
            var items = await _db.Set<TennisSession>()
                .OrderByDescending(s => s.CreatedAt)
                .Take(100)
                .ToListAsync();

            var result = items.Select(s => new
            {
                s.Id,
                s.JobId,
                s.TotalShots,
                s.Forehand,
                s.Backhand,
                s.RacketHand,
                s.ModelFps,
                CreatedAt = s.CreatedAt.HasValue
    ? s.CreatedAt.Value.ToString("yyyy-MM-dd")
    : null,

                s.Name,
                s.DOB,
                s.Age,
                s.Status,
                s.Error,
                s.VideoPath,
                s.AvgBallSpeed
            });

            return Ok(result);
        }


        // ---------- start analysis (Angular: POST /api/Analyze) ----------
        [HttpPost]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(AnalyzeResponseVm), StatusCodes.Status200OK)]
        public async Task<IActionResult> Analyze([FromForm] AnalyzeRequest form)
        {
            if (form.File is null || form.File.Length == 0)
                return BadRequest("No file uploaded.");

            var jobId = Guid.NewGuid().ToString("N");

            // store basic info in memory so Summary/Save can use it later
            _store.Enqueue(new PendingAnalysis
            {
                JobId = jobId,
                Name = form.Name,
                DOB = form.DOB,
                Age = form.Age
            });

            // Map frontend flags to core options (these become save_mp4, auto_threshold, … in Python)
            var opts = new CoreAnalyzerOptions
            {
                SaveMp4 = form.SaveMp4,
                AutoThreshold = form.AutoThreshold,
                BallRelaxed = form.BallRelaxed,
                Debug = form.Debug,
                SummaryCsv = form.SummaryCsv
            };

            // URL the Python service will call when it finishes
            var webhookUrl = $"{Request.Scheme}://{Request.Host}/api/Analyze/webhook/done";

            var extra = new Dictionary<string, string?>
            {
                ["job_id"] = jobId,
                ["webhook_url"] = webhookUrl,
                ["name"] = form.Name ?? string.Empty,
                ["dob"] = form.DOB?.ToString("yyyy-MM-dd") ?? string.Empty,
                ["age"] = form.Age?.ToString() ?? string.Empty
            };

            // Send video to Python analyzer
            var resp = await _client.AnalyzeAsync(form.File, opts, extra, HttpContext.RequestAborted);
            if (resp is null)
                return StatusCode(StatusCodes.Status502BadGateway, "Analyzer service did not accept the job.");

            // We just tell the frontend "job queued" – real numbers arrive via webhook later
            return Ok(new AnalyzeResponseVm(jobId, resp.Status ?? "queued"));
        }




        // ---------- in-memory result type & 'done' polling ----------
        public record AnalyzerDoneDto(
            string JobId,
            int TotalShots,
            int Forehand,
            int Backhand,
            double? AvgBallSpeed,
            double? ModelFps,
            string? RacketHand,
            string? VideoPath,
            string? Error);


    }

    public class AnalyzeRequest
    {
        [Required] public IFormFile File { get; set; } = default!;

        // analyzer flags
        public bool SaveMp4 { get; set; } = true;
        public bool AutoThreshold { get; set; } = true;
        public bool BallRelaxed { get; set; } = true;
        public bool BallAllowGreen { get; set; } = true;
        public bool Debug { get; set; } = false;
        public string? SummaryCsv { get; set; }

        // user inputs to save
        public string? Name { get; set; }
        public DateTime? DOB { get; set; }
        public int? Age { get; set; }
    }
}

