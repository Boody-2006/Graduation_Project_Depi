using System;
using System.Collections.Generic;
using System.Text;

namespace MediCare.Data.Entities
{
    public class MriScan
    {
        public int Id { get; set; }

        public string ImagePath { get; set; } = string.Empty;

        public string OriginalFileName { get; set; } = string.Empty;

        public DateTime UploadedAt { get; set; }

        public int MedicalRecordId { get; set; }

        public string PatientId { get; set; } = string.Empty;

        public string DoctorId { get; set; } = string.Empty;

        public MedicalRecord MedicalRecord { get; set; } = null!;

        public Patient Patient { get; set; } = null!;

        public Doctor Doctor { get; set; } = null!;

        public List<MriAnalysis> Analyses { get; set; } = new List<MriAnalysis>();
    }
}