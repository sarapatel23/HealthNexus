using HealthNexus.ApplicationLayer.MedicalRecords.Abstractions;
using HealthNexus.ApplicationLayer.MedicalRecords.ReadModels;
using HealthNexus.Infrastructure.Data;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Infrastructure.Repositories
{
    public class MedicalRecordRepository : GenericRepository<MedicalRecord>, HealthNexus.ApplicationLayer.MedicalRecords.Abstractions.IMedicalRecordRepository
    {
        public MedicalRecordRepository(HealthNexusDbContext context) : base(context)
        {
        }

        public Task<List<MedicalRecordReadModel>> GetAllMedicalRecordsAsync(
            int? assignedDoctorId,
            CancellationToken cancellationToken = default)
        {
            var query = _context.MedicalRecords.AsNoTracking();
            if (assignedDoctorId.HasValue)
            {
                query = query.Where(record => record.Patient.AssignedDoctorId == assignedDoctorId.Value);
            }

            return ProjectReadModels(query).ToListAsync(cancellationToken);
        }

        public Task<List<MedicalRecordReadModel>> GetRecordsByPatientAsync(
            int patientId,
            int? assignedDoctorId,
            CancellationToken cancellationToken = default)
        {
            var query = _context.MedicalRecords
                .AsNoTracking()
                .Where(record => record.PatientId == patientId);
            if (assignedDoctorId.HasValue)
            {
                query = query.Where(record => record.Patient.AssignedDoctorId == assignedDoctorId.Value);
            }

            return ProjectReadModels(query).ToListAsync(cancellationToken);
        }

        public Task<List<MedicalRecordReadModel>> GetRecordsByDoctorAsync(
            int doctorId,
            CancellationToken cancellationToken = default)
        {
            return ProjectReadModels(_context.MedicalRecords
                .AsNoTracking()
                .Where(record => record.Patient.AssignedDoctorId == doctorId))
                .ToListAsync(cancellationToken);
        }

        public Task<MedicalRecord?> GetRecordByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return _context.MedicalRecords
                .Include(record => record.Patient)
                .Include(record => record.Doctor)
                .FirstOrDefaultAsync(record => record.Id == id, cancellationToken);
        }

        private static IQueryable<MedicalRecordReadModel> ProjectReadModels(IQueryable<MedicalRecord> query)
        {
            return query.Select(record => new MedicalRecordReadModel
            {
                Id = record.Id,
                PatientId = record.PatientId,
                PatientName = record.Patient.FullName,
                DoctorId = record.DoctorId,
                DoctorName = record.Doctor.FullName,
                RecordDate = record.RecordDate,
                Diagnosis = record.Diagnosis,
                Treatment = record.Treatment,
                Notes = record.Notes,
                Status = record.Status,
                CreatedAt = record.CreatedAt
            });
        }
    }
}
