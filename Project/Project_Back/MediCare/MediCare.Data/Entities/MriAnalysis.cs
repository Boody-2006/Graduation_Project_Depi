using System;
using System.Collections.Generic;
using System.Text;

namespace MediCare.Data.Entities
{
    public class MriAnalysis
    {
        public int Id { get; set; }

        public int MriScanId { get; set; }

        public string PredictedClass { get; set; } = string.Empty;

        public double Confidence { get; set; }

        public string? ClassScores { get; set; }

        public string? ModelVersion { get; set; }

        public string? HeatmapPath { get; set; }

        public DateTime AnalyzedAt { get; set; }

        public string ReviewStatus { get; set; } = "Pending";

        public string? DoctorNotes { get; set; }

        public DateTime? ReviewedAt { get; set; }

        public string? ReviewedByDoctorId { get; set; }

        public MriScan MriScan { get; set; } = null!;

        public Doctor? ReviewedByDoctor { get; set; }
    }
}
