using HealthNexus.Data;
using HealthNexus.DTOs;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Services
{
    public class TreatmentService : ITreatmentService
    {
        private readonly HealthNexusDbContext _context;

        public TreatmentService(HealthNexusDbContext context)
        {
            _context = context;
        }

        public async Task<List<TreatmentDto>> GetAllTreatmentsAsync()
        {
            var treatments = await _context.Treatments
                .Include(t => t.Patient)
                .Include(t => t.Doctor)
                .AsNoTracking()
                .ToListAsync();

            return treatments.Select(MapToDto).ToList();
        }

        public async Task<TreatmentDto> GetTreatmentByIdAsync(int id)
        {
            var treatment = await _context.Treatments
                .Include(t => t.Patient)
                .Include(t => t.Doctor)
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id);

            return treatment != null ? MapToDto(treatment) : null;
        }

        public async Task<List<TreatmentDto>> GetTreatmentsByPatientAsync(int patientId)
        {
            var treatments = await _context.Treatments
                .Where(t => t.PatientId == patientId)
                .Include(t => t.Patient)
                .Include(t => t.Doctor)
                .AsNoTracking()
                .ToListAsync();

            return treatments.Select(MapToDto).ToList();
        }

        public async Task<List<TreatmentDto>> GetTreatmentsByDoctorAsync(int doctorId)
        {
            var treatments = await _context.Treatments
                .Where(t => t.DoctorId == doctorId)
                .Include(t => t.Patient)
                .Include(t => t.Doctor)
                .AsNoTracking()
                .ToListAsync();

            return treatments.Select(MapToDto).ToList();
        }

        public async Task<TreatmentDto> AddTreatmentAsync(TreatmentDto treatmentDto)
        {
            var treatment = new Treatment
            {
                PatientId = treatmentDto.PatientId,
                DoctorId = treatmentDto.DoctorId,
                TreatmentName = treatmentDto.TreatmentName,
                Description = treatmentDto.Description,
                StartDate = treatmentDto.StartDate,
                EndDate = treatmentDto.EndDate,
                Status = treatmentDto.Status,
                TotalCost = treatmentDto.TotalCost,
                PaidAmount = treatmentDto.PaidAmount,
                IsLowCostSupport = treatmentDto.IsLowCostSupport,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Treatments.Add(treatment);
            await _context.SaveChangesAsync();

            treatment = await _context.Treatments
                .Include(t => t.Patient)
                .Include(t => t.Doctor)
                .FirstOrDefaultAsync(t => t.Id == treatment.Id);

            return MapToDto(treatment);
        }

        public async Task<TreatmentDto> UpdateTreatmentAsync(TreatmentDto treatmentDto)
        {
            var treatment = await _context.Treatments.FindAsync(treatmentDto.Id);
            if (treatment == null)
                throw new ArgumentException("Treatment not found");

            treatment.TreatmentName = treatmentDto.TreatmentName;
            treatment.Description = treatmentDto.Description;
            treatment.StartDate = treatmentDto.StartDate;
            treatment.EndDate = treatmentDto.EndDate;
            treatment.Status = treatmentDto.Status;
            treatment.TotalCost = treatmentDto.TotalCost;
            treatment.PaidAmount = treatmentDto.PaidAmount;
            treatment.IsLowCostSupport = treatmentDto.IsLowCostSupport;
            treatment.UpdatedAt = DateTime.UtcNow;

            _context.Treatments.Update(treatment);
            await _context.SaveChangesAsync();

            treatment = await _context.Treatments
                .Include(t => t.Patient)
                .Include(t => t.Doctor)
                .FirstOrDefaultAsync(t => t.Id == treatment.Id);

            return MapToDto(treatment);
        }

        public async Task DeleteTreatmentAsync(int id)
        {
            var treatment = await _context.Treatments.FindAsync(id);
            if (treatment != null)
            {
                _context.Treatments.Remove(treatment);
                await _context.SaveChangesAsync();
            }
        }

        private TreatmentDto MapToDto(Treatment treatment)
        {
            return new TreatmentDto
            {
                Id = treatment.Id,
                PatientId = treatment.PatientId,
                PatientName = treatment.Patient?.FullName,
                DoctorId = treatment.DoctorId,
                DoctorName = treatment.Doctor?.FullName,
                TreatmentName = treatment.TreatmentName,
                Description = treatment.Description,
                StartDate = treatment.StartDate,
                EndDate = treatment.EndDate,
                Status = treatment.Status,
                TotalCost = treatment.TotalCost,
                PaidAmount = treatment.PaidAmount,
                IsLowCostSupport = treatment.IsLowCostSupport,
                CreatedAt = treatment.CreatedAt,
                UpdatedAt = treatment.UpdatedAt
            };
        }
    }
}
