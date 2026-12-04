namespace MediCare.Data.Entities
{
    public class ClinicSettings
    {
        public int Id { get; set; }

        public string ClinicName { get; set; } = string.Empty;

        public string PhoneNumber { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public int DefaultSlotMinutes { get; set; } = 30;

        public int CancellationWindowHours { get; set; } = 24;
    }
}