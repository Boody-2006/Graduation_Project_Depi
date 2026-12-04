using System;
using System.Collections.Generic;
using System.Text;

namespace MediCare.Services.ViewModels
{
    public class MedicalDocumentViewModel
    {
        public int Id { get; set; }

        public string OriginalFileName { get; set; } = string.Empty;

        public string ContentType { get; set; } = string.Empty;

        public long FileSize { get; set; }

        public DateTime UploadedAt { get; set; }

        public int MedicalRecordId { get; set; }
    }
}
