using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace tennis.model.Models
{
    public sealed class AnalyzeResponse
    {
        [JsonPropertyName("job_id")] public string Job_Id { get; set; } = default!;
        [JsonPropertyName("status")] public string Status { get; set; } = default!;
        public string? VideoPath { get; set; }          // e.g. "/outputs/out.mp4" when done
    }

    public sealed class ResultResponse
    {
        [JsonPropertyName("job_id")] public string Job_Id { get; set; } = default!;
        [JsonPropertyName("status")] public string Status { get; set; } = default!;
        [JsonPropertyName("video_url")] public string? VideoPath { get; set; }
    }

    public sealed class MetricRow
    {
        [JsonPropertyName("job_id")] public string Job_Id { get; set; } = default!;
        [JsonPropertyName("second")] public int Second { get; set; }
        [JsonPropertyName("total_shots")] public int Total_Shots { get; set; }
        [JsonPropertyName("forehand")] public int Forehand { get; set; }
        [JsonPropertyName("backhand")] public int Backhand { get; set; }
        [JsonPropertyName("ball_x")] public float? Ball_X { get; set; }
        [JsonPropertyName("ball_y")] public float? Ball_Y { get; set; }
        [JsonPropertyName("ball_speed")] public float? Ball_Speed { get; set; }
        [JsonPropertyName("racket_hand")] public string? Racket_Hand { get; set; }
        [JsonPropertyName("model_fps")] public float? Model_Fps { get; set; }
        [JsonPropertyName("notes")] public string? Notes { get; set; }
    }

    public sealed class MetricsEnvelope
    {
        [JsonPropertyName("job_id")] public string Job_Id { get; set; } = default!;
        [JsonPropertyName("status")] public string Status { get; set; } = default!;
        [JsonPropertyName("rows")] public List<MetricRow> Rows { get; set; } = new();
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
    public sealed class AnalyzerResultDto
    {
        public string? jobId { get; set; }
        public int? totalShots { get; set; }
        public int? forehand { get; set; }
        public int? backhand { get; set; }
        public string? racketHand { get; set; }
        public double? modelFps { get; set; }
        public double? avgBallSpeed { get; set; }
        public DateTime? createdAt { get; set; }
        public string? name { get; set; }
        public string? dob { get; set; }
        public int? age { get; set; }
        public string? error { get; set; }
    }

}
