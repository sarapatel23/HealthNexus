using HealthNexus.DTOs;

namespace HealthNexus.Services
{
    public interface ITreatmentService
    {
        Task<List<TreatmentDto>> GetAllTreatmentsAsync();
        Task<TreatmentDto> GetTreatmentByIdAsync(int id);
        Task<List<TreatmentDto>> GetTreatmentsByPatientAsync(int patientId);
        Task<List<TreatmentDto>> GetTreatmentsByDoctorAsync(int doctorId);
        Task<TreatmentDto> AddTreatmentAsync(TreatmentDto treatmentDto);
        Task<TreatmentDto> UpdateTreatmentAsync(TreatmentDto treatmentDto);
        Task DeleteTreatmentAsync(int id);
    }
}
