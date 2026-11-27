using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.Infrastructure.Data;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;
using HealthNexus.ApplicationLayer.Patients.DTOs;

namespace HealthNexus.Infrastructure.Repositories
{
    public class PatientRepository : GenericRepository<Patient>, HealthNexus.ApplicationLayer.Patients.Abstractions.IPatientRepository, IPatientDataStore, IDoctorLookup
    {
        public PatientRepository(HealthNexusDbContext context) : base(context)
        {
        }

        public new async Task<Patient?> GetByIdAsync(int id)
        {
            return await _context.Patients
                .Include(p => p.AssignedDoctor)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        async Task<Patient?> IPatientDataStore.GetByIdAsync(
            int id,
            CancellationToken cancellationToken)
        {
            return await _context.Patients
                .Include(patient => patient.AssignedDoctor)
                .FirstOrDefaultAsync(patient => patient.Id == id, cancellationToken);
        }

        async Task<Patient> IPatientDataStore.AddAsync(
            Patient patient,
            CancellationToken cancellationToken)
        {
            _context.Patients.Add(patient);
            await _context.SaveChangesAsync(cancellationToken);
            return patient;
        }

        async Task<Patient> IPatientDataStore.UpdateAsync(
            Patient patient,
            CancellationToken cancellationToken)
        {
            _context.Entry(patient).State = EntityState.Modified;
            await _context.SaveChangesAsync(cancellationToken);
            return patient;
        }

        async Task IPatientDataStore.DeleteAsync(int id, CancellationToken cancellationToken)
        {
            var patient = await _context.Patients.FindAsync(new object?[] { id }, cancellationToken);
            if (patient is not null)
            {
                _context.Patients.Remove(patient);
                await _context.SaveChangesAsync(cancellationToken);
            }
        }

        public async Task<(List<Patient> Patients, int TotalCount)> GetPatientsWithDoctorAsync(
            string? searchTerm = null,
            int? assignedDoctorId = null,
            int pageNumber = 1,
            int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            var query = _context.Patients
                .AsNoTracking()
                .Include(p => p.AssignedDoctor)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var normalizedSearchTerm = searchTerm.Trim();
                query = query.Where(patient =>
                    patient.FullName.Contains(normalizedSearchTerm) ||
                    patient.ContactNumber.Contains(normalizedSearchTerm) ||
                    patient.Email.Contains(normalizedSearchTerm));
            }

            if (assignedDoctorId.HasValue)
            {
                query = query.Where(patient => patient.AssignedDoctorId == assignedDoctorId.Value);
            }

            var totalCount = await query.CountAsync(cancellationToken);
            var patients = await query
                .OrderBy(patient => patient.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (patients, totalCount);
        }

        public async Task<bool> HasRelatedRecordsAsync(int patientId)
        {
            return await _context.MedicalRecords.AnyAsync(mr => mr.PatientId == patientId)
                || await _context.Treatments.AnyAsync(t => t.PatientId == patientId)
                || await _context.Appointments.AnyAsync(a => a.PatientId == patientId)
                || await _context.Bills.AnyAsync(b => b.PatientId == patientId)
                || await _context.Reports.AnyAsync(r => r.PatientId == patientId);
        }

        async Task<bool> IPatientDataStore.HasRelatedRecordsAsync(
            int patientId,
            CancellationToken cancellationToken)
        {
            return await _context.MedicalRecords.AnyAsync(
                    record => record.PatientId == patientId,
                    cancellationToken)
                || await _context.Treatments.AnyAsync(
                    treatment => treatment.PatientId == patientId,
                    cancellationToken)
                || await _context.Appointments.AnyAsync(
                    appointment => appointment.PatientId == patientId,
                    cancellationToken)
                || await _context.Bills.AnyAsync(
                    bill => bill.PatientId == patientId,
                    cancellationToken)
                || await _context.Reports.AnyAsync(
                    report => report.PatientId == patientId,
                    cancellationToken);
        }

        public override async Task<Patient> UpdateAsync(Patient patient)
        {
            _context.Entry(patient).State = EntityState.Modified;
            await _context.SaveChangesAsync();
            return patient;
        }

        public Task<bool> IsActiveDoctorAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            return _context.Users
                .AnyAsync(user =>
                    user.Id == userId &&
                    user.IsActive &&
                    user.Role != null &&
                    user.Role.Name == "Doctor",
                    cancellationToken);
        }

        public async Task<IReadOnlyList<ActiveDoctorDto>> GetActiveDoctorsAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.Users
                .AsNoTracking()
                .Where(user =>
                    user.IsActive &&
                    user.Role != null &&
                    user.Role.Name == "Doctor")
                .OrderBy(user => user.FullName)
                .Select(user => new ActiveDoctorDto
                {
                    Id = user.Id,
                    FullName = user.FullName
                })
                .ToListAsync(cancellationToken);
        }
    }
}
