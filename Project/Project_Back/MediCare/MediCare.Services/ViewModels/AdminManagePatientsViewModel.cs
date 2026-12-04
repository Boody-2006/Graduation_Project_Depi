namespace MediCare.Services.ViewModels
{
    /// <summary>
    /// Represents a patient row in the Admin Manage Patients page.
    /// </summary>
    public class AdminPatientListItemViewModel
    {
        public string PatientId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? Gender { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public int Age { get; set; }
        public string? BloodType { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public int TotalAppointments { get; set; }
    }

    /// <summary>
    /// View model for the Admin Manage Patients page with search and status filter.
    /// </summary>
    public class AdminManagePatientsViewModel
    {
        public List<AdminPatientListItemViewModel> Patients { get; set; } = new();
        public string? SearchTerm { get; set; }
        public string StatusFilter { get; set; } = "all";
    }
}
