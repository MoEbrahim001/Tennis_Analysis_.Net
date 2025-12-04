
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Tennis.Model;

namespace Tennis.Core;
public class MetricsRepository
{
    private readonly string _conn;
    public MetricsRepository(IConfiguration cfg)=>_conn=cfg.GetConnectionString("DefaultConnection")!;
    public async Task<int> UpsertAsync(IEnumerable<MetricRow> rows)
    {
        const string sql=@"
IF NOT EXISTS (SELECT 1 FROM dbo.TennisAnalysis WHERE JobId=@JobId AND Second=@Second)
INSERT INTO dbo.TennisAnalysis
(JobId,Second,TotalShots,Forehand,Backhand,BallX,BallY,BallSpeed,RacketHand,ModelFps,CreatedAt)
VALUES(@JobId,@Second,@TotalShots,@Forehand,@Backhand,@BallX,@BallY,@BallSpeed,@RacketHand,@ModelFps,CAST(GETDATE() AS date));";
        await using var c=new SqlConnection(_conn);
        return await c.ExecuteAsync(sql,rows);
    }
}
