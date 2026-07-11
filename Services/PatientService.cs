using HealthNexus.DTOs;
using HealthNexus.Models;
using HealthNexus.Repositories;

namespace HealthNexus.Services
{
    public class PatientService : IPatientService
    {
        private readonly IPatientRepository _patientRepository;

        public PatientService(IPatientRepository patientRepository)
        {
            _patientRepository = patientRepository;
        }

        public async Task<List<PatientDto>> GetAllPatientsAsync()
        {
            return await _patientRepository.GetPatientsWithDoctorAsync();
        }

        public async Task<PatientDto> GetPatientByIdAsync(int id)
        {
            var patient = await _patientRepository.GetByIdAsync(id);
            return patient == null ? null : MapToDto(patient);
        }

        public async Task<PatientDto> AddPatientAsync(PatientDto patientDto)
        {
            var patient = new Patient
            {
                FullName = patientDto.FullName,
                DateOfBirth = patientDto.DateOfBirth,
                Gender = patientDto.Gender,
                ContactNumber = patientDto.ContactNumber,
                Address = patientDto.Address,
                MedicalHistory = patientDto.MedicalHistory,
                AssignedDoctorId = patientDto.AssignedDoctorId
            };
            var result = await _patientRepository.AddAsync(patient);
            return MapToDto(result);
        }

        public async Task<PatientDto> UpdatePatientAsync(PatientDto patientDto)
        {
            var patient = new Patient
            {
                Id = patientDto.Id,
                FullName = patientDto.FullName,
                DateOfBirth = patientDto.DateOfBirth,
                Gender = patientDto.Gender,
                ContactNumber = patientDto.ContactNumber,
                Address = patientDto.Address,
                MedicalHistory = patientDto.MedicalHistory,
                AssignedDoctorId = patientDto.AssignedDoctorId
            };
            var result = await _patientRepository.UpdateAsync(patient);
            return MapToDto(result);
        }

        public async Task DeletePatientAsync(int id)
        {
            await _patientRepository.DeleteAsync(id);
        }

        private PatientDto MapToDto(Patient patient)
        {
            return new PatientDto
            {
                Id = patient.Id,
                FullName = patient.FullName,
                DateOfBirth = patient.DateOfBirth,
                Gender = patient.Gender,
                ContactNumber = patient.ContactNumber,
                Address = patient.Address,
                MedicalHistory = patient.MedicalHistory,
                AssignedDoctorId = patient.AssignedDoctorId,
                AssignedDoctorName = patient.AssignedDoctor?.FullName
            };
        }
    }
}
