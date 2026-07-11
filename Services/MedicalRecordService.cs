using HealthNexus.DTOs;
using HealthNexus.Models;
using HealthNexus.Repositories;

namespace HealthNexus.Services
{
    public class MedicalRecordService : IMedicalRecordService
    {
        private readonly IMedicalRecordRepository _recordRepository;

        public MedicalRecordService(IMedicalRecordRepository recordRepository)
        {
            _recordRepository = recordRepository;
        }

        public async Task<List<MedicalRecordDto>> GetAllMedicalRecordsAsync()
        {
            var records = await _recordRepository.GetAllAsync();
            return records.Select(MapToDto).ToList();
        }

        public async Task<List<MedicalRecordDto>> GetRecordsByPatientAsync(int patientId)
        {
            return await _recordRepository.GetRecordsByPatientAsync(patientId);
        }

        public async Task<List<MedicalRecordDto>> GetRecordsByDoctorAsync(int doctorId)
        {
            return await _recordRepository.GetRecordsByDoctorAsync(doctorId);
        }

        public async Task<MedicalRecordDto> AddRecordAsync(MedicalRecordDto recordDto)
        {
            var record = new MedicalRecord
            {
                PatientId = recordDto.PatientId,
                DoctorId = recordDto.DoctorId,
                RecordDate = recordDto.RecordDate,
                Diagnosis = recordDto.Diagnosis,
                Treatment = recordDto.Treatment,
                Notes = recordDto.Notes,
                Status = recordDto.Status,
                CreatedAt = DateTime.Now
            };
            var result = await _recordRepository.AddAsync(record);
            return MapToDto(result);
        }

        public async Task<MedicalRecordDto> UpdateRecordAsync(MedicalRecordDto recordDto)
        {
            var record = new MedicalRecord
            {
                Id = recordDto.Id,
                PatientId = recordDto.PatientId,
                DoctorId = recordDto.DoctorId,
                RecordDate = recordDto.RecordDate,
                Diagnosis = recordDto.Diagnosis,
                Treatment = recordDto.Treatment,
                Notes = recordDto.Notes,
                Status = recordDto.Status,
                UpdatedAt = DateTime.Now
            };
            var result = await _recordRepository.UpdateAsync(record);
            return MapToDto(result);
        }

        public async Task DeleteRecordAsync(int id)
        {
            await _recordRepository.DeleteAsync(id);
        }

        private MedicalRecordDto MapToDto(MedicalRecord record)
        {
            return new MedicalRecordDto
            {
                Id = record.Id,
                PatientId = record.PatientId,
                PatientName = record.Patient?.FullName,
                DoctorId = record.DoctorId,
                DoctorName = record.Doctor?.FullName,
                RecordDate = record.RecordDate,
                Diagnosis = record.Diagnosis,
                Treatment = record.Treatment,
                Notes = record.Notes,
                Status = record.Status,
                CreatedAt = record.CreatedAt
            };
        }
    }
}
