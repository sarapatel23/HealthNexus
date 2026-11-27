using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Billing.Abstractions;
using HealthNexus.ApplicationLayer.Billing.DTOs;
using HealthNexus.ApplicationLayer.Billing.ReadModels;
using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.ApplicationLayer.Treatments.Abstractions;
using HealthNexus.Models;

namespace HealthNexus.ApplicationLayer.Billing.Services;

public sealed class BillService : IBillService
{
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.Ordinal)
    {
        "Pending",
        "Partial",
        "Paid",
        "Overdue"
    };

    private readonly IBillRepository _billRepository;
    private readonly IPatientDataStore _patientDataStore;
    private readonly ITreatmentRepository _treatmentRepository;
    private readonly ICurrentUserContext _currentUserContext;

    public BillService(
        IBillRepository billRepository,
        IPatientDataStore patientDataStore,
        ITreatmentRepository treatmentRepository,
        ICurrentUserContext currentUserContext)
    {
        _billRepository = billRepository;
        _patientDataStore = patientDataStore;
        _treatmentRepository = treatmentRepository;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<BillDto>> GetAllBillsAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedReaderAsync(cancellationToken);
        var bills = await _billRepository.GetAllBillsAsync(
            user.IsAdmin ? null : user.UserId,
            cancellationToken);
        return bills.Select(MapToDto).ToList();
    }

    public async Task<BillDto?> GetBillByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedReaderAsync(cancellationToken);
        var bill = await _billRepository.GetBillReadModelByIdAsync(
            id,
            user.IsAdmin ? null : user.UserId,
            cancellationToken);
        return bill is null ? null : MapToDto(bill);
    }

    public async Task<List<BillDto>> GetBillsByPatientAsync(
        int patientId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAuthorizedReaderAsync(cancellationToken);
        var patient = await GetPatientAsync(patientId);
        EnsurePatientAccess(user, patient);
        var bills = await _billRepository.GetBillsByPatientAsync(
            patientId,
            user.IsAdmin ? null : user.UserId,
            cancellationToken);
        return bills.Select(MapToDto).ToList();
    }

    public async Task<BillDto> AddBillAsync(BillDto billDto, CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        ValidateBill(billDto);
        var patient = await GetPatientAsync(billDto.PatientId);
        await EnsureTreatmentBelongsToPatientAsync(billDto.TreatmentId, patient.Id, cancellationToken);

        var bill = new Bill
        {
            PatientId = patient.Id,
            TreatmentId = billDto.TreatmentId,
            BillNumber = billDto.BillNumber.Trim(),
            IssueDate = billDto.IssueDate,
            DueDate = billDto.DueDate,
            TotalAmount = billDto.TotalAmount,
            PaidAmount = billDto.PaidAmount,
            Status = billDto.Status,
            Description = billDto.Description?.Trim() ?? string.Empty,
            IsLowCostApplied = billDto.IsLowCostApplied,
            DiscountPercentage = billDto.DiscountPercentage,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _billRepository.AddAsync(bill);
        return MapToDto(await _billRepository.GetBillByIdAsync(bill.Id, cancellationToken)
            ?? throw new InvalidOperationException("The saved bill could not be reloaded."));
    }

    public async Task<BillDto> UpdateBillAsync(BillDto billDto, CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        ValidateBill(billDto);
        var bill = await _billRepository.GetBillByIdAsync(billDto.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Bill {billDto.Id} was not found.");
        await EnsureTreatmentBelongsToPatientAsync(bill.TreatmentId, bill.PatientId, cancellationToken);

        bill.BillNumber = billDto.BillNumber.Trim();
        bill.IssueDate = billDto.IssueDate;
        bill.DueDate = billDto.DueDate;
        bill.TotalAmount = billDto.TotalAmount;
        bill.PaidAmount = billDto.PaidAmount;
        bill.Status = billDto.Status;
        bill.Description = billDto.Description?.Trim() ?? string.Empty;
        bill.IsLowCostApplied = billDto.IsLowCostApplied;
        bill.DiscountPercentage = billDto.DiscountPercentage;
        bill.UpdatedAt = DateTime.UtcNow;

        await _billRepository.UpdateAsync(bill);
        return MapToDto(await _billRepository.GetBillByIdAsync(bill.Id, cancellationToken)
            ?? throw new InvalidOperationException("The updated bill could not be reloaded."));
    }

    public async Task DeleteBillAsync(int id, CancellationToken cancellationToken = default)
    {
        await RequireAdminAsync(cancellationToken);
        await _billRepository.DeleteAsync(id);
    }

    private async Task<CurrentUser> GetAuthorizedReaderAsync(CancellationToken cancellationToken)
    {
        var user = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (user.IsAdmin || (user.IsDoctor && user.UserId is > 0))
        {
            return user;
        }

        throw new UnauthorizedAccessException("This account cannot access bills.");
    }

    private async Task RequireAdminAsync(CancellationToken cancellationToken)
    {
        var user = await _currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (!user.IsAdmin)
        {
            throw new UnauthorizedAccessException("Only administrators can manage bills.");
        }
    }

    private async Task<Patient> GetPatientAsync(int patientId)
    {
        if (patientId <= 0)
        {
            throw new ArgumentException("A valid patient is required.", nameof(patientId));
        }

        return await _patientDataStore.GetByIdAsync(patientId)
            ?? throw new KeyNotFoundException($"Patient {patientId} was not found.");
    }

    private async Task EnsureTreatmentBelongsToPatientAsync(
        int? treatmentId,
        int patientId,
        CancellationToken cancellationToken)
    {
        if (!treatmentId.HasValue)
        {
            return;
        }

        var treatment = await _treatmentRepository.GetTreatmentForUpdateAsync(treatmentId.Value, cancellationToken);
        if (treatment is null)
        {
            throw new KeyNotFoundException($"Treatment {treatmentId.Value} was not found.");
        }

        if (treatment.PatientId != patientId)
        {
            throw new InvalidOperationException("The treatment must belong to the bill's patient.");
        }
    }

    private static void EnsurePatientAccess(CurrentUser user, Patient patient)
    {
        if (!user.IsAdmin && (!user.IsDoctor || user.UserId != patient.AssignedDoctorId))
        {
            throw new UnauthorizedAccessException("You are not permitted to access this patient's billing information.");
        }
    }

    private static void ValidateBill(BillDto bill)
    {
        ArgumentNullException.ThrowIfNull(bill);
        if (bill.PatientId <= 0)
        {
            throw new ArgumentException("A valid patient is required.", nameof(bill.PatientId));
        }

        if (string.IsNullOrWhiteSpace(bill.BillNumber) || bill.BillNumber.Length > 50)
        {
            throw new ArgumentException("Bill number is required and cannot exceed 50 characters.", nameof(bill.BillNumber));
        }

        if (bill.IssueDate == default || bill.DueDate == default || bill.DueDate.Date < bill.IssueDate.Date)
        {
            throw new ArgumentException("Due date must be on or after the issue date.");
        }

        if (bill.TotalAmount <= 0 || bill.PaidAmount < 0 || bill.PaidAmount > bill.TotalAmount)
        {
            throw new ArgumentException("Bill total must be positive and paid amount must be between zero and the total.");
        }

        if (!ValidStatuses.Contains(bill.Status))
        {
            throw new ArgumentException("Status must be Pending, Partial, Paid, or Overdue.", nameof(bill.Status));
        }

        if (bill.Description?.Length > 500)
        {
            throw new ArgumentException("Bill description cannot exceed 500 characters.", nameof(bill.Description));
        }

        if (bill.DiscountPercentage is < 0 or > 100)
        {
            throw new ArgumentException("Discount percentage must be between 0 and 100.", nameof(bill.DiscountPercentage));
        }
    }

    private static BillDto MapToDto(BillReadModel bill)
    {
        return new BillDto
        {
            Id = bill.Id,
            PatientId = bill.PatientId,
            PatientName = bill.PatientName,
            TreatmentId = bill.TreatmentId,
            BillNumber = bill.BillNumber,
            IssueDate = bill.IssueDate,
            DueDate = bill.DueDate,
            TotalAmount = bill.TotalAmount,
            PaidAmount = bill.PaidAmount,
            Status = bill.Status,
            Description = bill.Description,
            IsLowCostApplied = bill.IsLowCostApplied,
            DiscountPercentage = bill.DiscountPercentage,
            CreatedAt = bill.CreatedAt,
            UpdatedAt = bill.UpdatedAt
        };
    }

    private static BillDto MapToDto(Bill bill)
    {
        return new BillDto
        {
            Id = bill.Id,
            PatientId = bill.PatientId,
            PatientName = bill.Patient.FullName,
            TreatmentId = bill.TreatmentId,
            BillNumber = bill.BillNumber,
            IssueDate = bill.IssueDate,
            DueDate = bill.DueDate,
            TotalAmount = bill.TotalAmount,
            PaidAmount = bill.PaidAmount,
            Status = bill.Status,
            Description = bill.Description,
            IsLowCostApplied = bill.IsLowCostApplied,
            DiscountPercentage = bill.DiscountPercentage,
            CreatedAt = bill.CreatedAt,
            UpdatedAt = bill.UpdatedAt
        };
    }
}
