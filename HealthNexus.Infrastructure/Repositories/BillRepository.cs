using HealthNexus.ApplicationLayer.Billing.Abstractions;
using HealthNexus.ApplicationLayer.Billing.ReadModels;
using HealthNexus.Infrastructure.Data;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Infrastructure.Repositories;

public sealed class BillRepository : GenericRepository<Bill>, IBillRepository
{
    public BillRepository(HealthNexusDbContext context) : base(context)
    {
    }

    public Task<List<BillReadModel>> GetAllBillsAsync(
        int? assignedDoctorId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Bills.AsNoTracking();
        if (assignedDoctorId.HasValue)
        {
            query = query.Where(bill => bill.Patient.AssignedDoctorId == assignedDoctorId.Value);
        }

        return ProjectReadModels(query).ToListAsync(cancellationToken);
    }

    public Task<BillReadModel?> GetBillReadModelByIdAsync(
        int id,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Bills.AsNoTracking().Where(bill => bill.Id == id);
        if (assignedDoctorId.HasValue)
        {
            query = query.Where(bill => bill.Patient.AssignedDoctorId == assignedDoctorId.Value);
        }

        return ProjectReadModels(query).FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<BillReadModel>> GetBillsByPatientAsync(
        int patientId,
        int? assignedDoctorId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Bills
            .AsNoTracking()
            .Where(bill => bill.PatientId == patientId);
        if (assignedDoctorId.HasValue)
        {
            query = query.Where(bill => bill.Patient.AssignedDoctorId == assignedDoctorId.Value);
        }

        return ProjectReadModels(query).ToListAsync(cancellationToken);
    }

    public Task<Bill?> GetBillByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.Bills
            .Include(bill => bill.Patient)
            .Include(bill => bill.Treatment)
            .FirstOrDefaultAsync(bill => bill.Id == id, cancellationToken);
    }

    private static IQueryable<BillReadModel> ProjectReadModels(IQueryable<Bill> query)
    {
        return query.Select(bill => new BillReadModel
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
        });
    }
}
