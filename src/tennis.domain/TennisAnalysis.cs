// File: Tennis.Domain/TennisSession.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tennis.Domain
{
    [Table("TennisSession", Schema = "dbo")] // map to dbo.TennisSession
    public class TennisSession
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(64)]
        public string JobId { get; set; } = string.Empty;

        // --- user input ---
        [StringLength(150)]
        public string? Name { get; set; }

        // Use DateTime? for DB 'date' (simpler than DateOnly? unless you set a converter)
        public DateTime? DOB { get; set; }

        public int? Age { get; set; }

        // --- results from Python ---
        public int? TotalShots { get; set; }
        public int? Forehand { get; set; }
        public int? Backhand { get; set; }

        [StringLength(16)]
        public string? RacketHand { get; set; }

        public double? ModelFps { get; set; }

        [StringLength(400)]
        public string? VideoPath { get; set; }

        // --- misc ---
        // Your table says 'date'; using DateTime? keeps it simple
        public DateTime? CreatedAt { get; set; }

        // tinyint in SQL -> byte? in C#
        public byte? Status { get; set; }

        public string? Error { get; set; }

        public double? AvgBallSpeed { get; set; }
    }
}
