using System;
using System.Collections.Generic;
using System.Text;

namespace MediCare.Data.Entities
{
    public class Notification
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        public string Type { get; set; } = string.Empty;

        public bool IsRead { get; set; }

        public DateTime CreatedAt { get; set; }

        public int? AppointmentId { get; set; }

        public ApplicationUser User { get; set; } = null!;
    }
}
