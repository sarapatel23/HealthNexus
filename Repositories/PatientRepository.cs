using HealthNexus.Data;
using HealthNexus.Models;
using HealthNexus.DTOs;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Repositories
{
    public class PatientRepository : GenericRepository<Patient>, IPatientRepository
    {
        public PatientRepository(HealthNexusDbContext context) : base(context)
        {
        }

        public async Task<List<PatientDto>> GetPatientsWithDoctorAsync()
        {
            return await _context.Patients
                .Include(p => p.AssignedDoctor)
                .Select(p => new PatientDto
                {
                    Id = p.Id,
                    FullName = p.FullName,
                    DateOfBirth = p.DateOfBirth,
                    Gender = p.Gender,
                    ContactNumber = p.ContactNumber,
                    Address = p.Address,
                    MedicalHistory = p.MedicalHistory,
                    AssignedDoctorId = p.AssignedDoctorId,
                    AssignedDoctorName = p.AssignedDoctor.FullName
                })
                .ToListAsync();
        }
    }
}
