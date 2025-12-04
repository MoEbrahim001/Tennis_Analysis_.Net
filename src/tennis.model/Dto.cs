
namespace Tennis.Model;
public record MetricRow(string JobId,int Second,int TotalShots,int Forehand,int Backhand,
    double? BallX,double? BallY,double? BallSpeed,string? RacketHand,double? ModelFps);
public record MetricsEnvelope(string job_id,string status,List<MetricRow> rows);
public record AnalyzeResult(string job_id,string status);
public record ResultEnvelope(string job_id,string status,string? video_url);
