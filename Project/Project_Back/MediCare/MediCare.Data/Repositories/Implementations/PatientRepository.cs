using MediCare.Data.Data;
using MediCare.Data.Entities;
using MediCare.Data.Repositories.Interfaces;

namespace MediCare.Data.Repositories.Implementations
{
    public class PatientRepository : GenericRepository<Patient>, IPatientRepository
    {
        public PatientRepository(ApplicationDbContext context)
            : base(context)
        {
        }
    }
}
