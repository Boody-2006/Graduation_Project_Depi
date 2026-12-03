using MediCare.Data.Entities;
using MediCare.Services.ViewModels;
using System;
using System.Collections.Generic;
using System.Text;

namespace MediCare.Services.Interfaces
{
    public interface IPrescriptionService
    {
        Task<Prescription?> GetByMedicalRecordIdAsync(int medicalRecordId);

        Task<Prescription> CreateAsync(Prescription prescription);

        /// <summary>Gets the prescription for print/PDF. Only the doctor or the patient of that visit can read it.</summary>
        Task<PrescriptionPrintViewModel?> GetPrintModelAsync(int medicalRecordId);
    }
}
