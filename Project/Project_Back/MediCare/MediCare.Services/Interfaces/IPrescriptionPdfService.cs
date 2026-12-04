using System;
using System.Collections.Generic;
using System.Text;

namespace MediCare.Services.Interfaces
{
    public interface IPrescriptionPdfService
    {
        Task<byte[]?> GenerateAsync(int medicalRecordId);
    }
}
