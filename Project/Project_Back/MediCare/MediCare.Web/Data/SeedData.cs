using MediCare.Data.Data;
using MediCare.Data.Entities;
using MediCare.Services.Factories;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Data
{
    /// <summary>
    /// Week 4 demo data: doctor fees, past Done appointments and reviews,
    /// so the charts are not empty. Safe to run on every start (it never duplicates).
    /// </summary>
    public static class SeedData
    {
        public const string SeedMarker = "[demo seed]";

        private static readonly decimal[] DefaultFees = { 200m, 300m, 400m, 500m, 600m };

        private static readonly string[] Comments =
        {
            "Very professional and kind.",
            "Explained everything clearly.",
            "Short waiting time, thank you.",
            "Good experience overall.",
            "Helpful, I feel much better."
        };

        public static async Task SeedAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            var logger = services.GetService<ILoggerFactory>()?.CreateLogger("Week4DataSeeder");

            await SeedConsultationFeesAsync(context);
            await SeedPastAppointmentsAndReviewsAsync(context, logger);
        }

        private static async Task SeedConsultationFeesAsync(ApplicationDbContext context)
        {
            var doctors = await context.Doctors
                .Where(d => d.ConsultationFee <= 0)
                .OrderBy(d => d.Id)
                .ToListAsync();

            if (doctors.Count == 0) return;

            for (int i = 0; i < doctors.Count; i++)
                doctors[i].ConsultationFee = DefaultFees[i % DefaultFees.Length];

            await context.SaveChangesAsync();
        }

        private static async Task SeedPastAppointmentsAndReviewsAsync(
            ApplicationDbContext context, ILogger? logger)
        {
            if (await context.Appointments.AnyAsync(a => a.Notes == SeedMarker))
                return;

            var doctors = await context.Doctors
                .Where(d => d.ApprovalStatus == "Approved")
                .OrderBy(d => d.Id)
                .ToListAsync();

            var patients = await context.Patients.OrderBy(p => p.Id).ToListAsync();

            if (doctors.Count == 0 || patients.Count == 0)
            {
                logger?.LogInformation("Demo data skipped: no approved doctors or no patients yet.");
                return;
            }

            // Slots already used by real appointments (the database has a unique index on them).
            var taken = (await context.Appointments
                    .Where(a => AppointmentStatus.Active.Contains(a.Status))
                    .Select(a => new { a.DoctorId, a.AppointmentDate, a.StartTime })
                    .ToListAsync())
                .Select(a => (a.DoctorId, a.AppointmentDate.Date, a.StartTime))
                .ToHashSet();

            var random = new Random(42);
            var seeded = new List<Appointment>();

            for (int d = 0; d < doctors.Count; d++)
            {
                var doctor = doctors[d];

                for (int k = 0; k < 10; k++)
                {
                    var date = DateTime.Today.AddDays(-(3 + k * 17 + d));
                    var start = new TimeOnly(9, 0).AddMinutes((k % 8) * 30);

                    if (!taken.Add((doctor.Id, date, start))) continue;

                    seeded.Add(new Appointment
                    {
                        DoctorId = doctor.Id,
                        PatientId = patients[(d + k) % patients.Count].Id,
                        AppointmentDate = date,
                        StartTime = start,
                        Type = AppointmentTypes.Consultation,
                        Status = AppointmentStatus.Done,
                        PaymentStatus = "Paid",
                        Fee = doctor.ConsultationFee,
                        Notes = SeedMarker,
                        CreatedAt = date.AddDays(-2)
                    });
                }
            }

            context.Appointments.AddRange(seeded);
            await context.SaveChangesAsync();

            int[] ratings = { 3, 4, 4, 5, 5, 5 };

            foreach (var appointment in seeded)
            {
                if (random.Next(100) >= 70) continue;

                context.DoctorReviews.Add(new DoctorReview
                {
                    AppointmentId = appointment.Id,
                    Rating = ratings[random.Next(ratings.Length)],
                    Comment = Comments[random.Next(Comments.Length)],
                    CreatedAt = appointment.AppointmentDate.AddDays(1).ToUniversalTime()
                });
            }

            await context.SaveChangesAsync();

            foreach (var doctor in doctors)
            {
                var average = await context.DoctorReviews
                    .Where(r => r.Appointment.DoctorId == doctor.Id)
                    .Select(r => (double?)r.Rating)
                    .AverageAsync();

                if (average.HasValue)
                    doctor.AverageRating = Math.Round(average.Value, 1);
            }

            await context.SaveChangesAsync();
        }
    }
}