using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace tennis.model.Models
{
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

}
