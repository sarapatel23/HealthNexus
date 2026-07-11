using HealthNexus.Data;
using HealthNexus.Models;
using HealthNexus.DTOs;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Repositories
{
    public class MedicalRecordRepository : GenericRepository<MedicalRecord>, IMedicalRecordRepository
    {
        public MedicalRecordRepository(HealthNexusDbContext context) : base(context)
        {
        }

        public async Task<List<MedicalRecordDto>> GetRecordsByPatientAsync(int patientId)
        {
            return await _context.MedicalRecords
                .Where(mr => mr.PatientId == patientId)
                .Include(mr => mr.Patient)
                .Include(mr => mr.Doctor)
                .Select(mr => new MedicalRecordDto
                {
                    Id = mr.Id,
                    PatientId = mr.PatientId,
                    PatientName = mr.Patient.FullName,
                    DoctorId = mr.DoctorId,
                    DoctorName = mr.Doctor.FullName,
                    RecordDate = mr.RecordDate,
                    Diagnosis = mr.Diagnosis,
                    Treatment = mr.Treatment,
                    Notes = mr.Notes,
                    Status = mr.Status,
                    CreatedAt = mr.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<List<MedicalRecordDto>> GetRecordsByDoctorAsync(int doctorId)
        {
            return await _context.MedicalRecords
                .Where(mr => mr.DoctorId == doctorId)
                .Include(mr => mr.Patient)
                .Include(mr => mr.Doctor)
                .Select(mr => new MedicalRecordDto
                {
                    Id = mr.Id,
                    PatientId = mr.PatientId,
                    PatientName = mr.Patient.FullName,
                    DoctorId = mr.DoctorId,
                    DoctorName = mr.Doctor.FullName,
                    RecordDate = mr.RecordDate,
                    Diagnosis = mr.Diagnosis,
                    Treatment = mr.Treatment,
                    Notes = mr.Notes,
                    Status = mr.Status,
                    CreatedAt = mr.CreatedAt
                })
                .ToListAsync();
        }
    }
}
