using HealthNexus.Data;
using HealthNexus.DTOs;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Services
{
    public class BillService : IBillService
    {
        private readonly HealthNexusDbContext _context;

        public BillService(HealthNexusDbContext context)
        {
            _context = context;
        }

        public async Task<List<BillDto>> GetAllBillsAsync()
        {
            var bills = await _context.Bills
                .Include(b => b.Patient)
                .Include(b => b.Treatment)
                .AsNoTracking()
                .ToListAsync();

            return bills.Select(MapToDto).ToList();
        }

        public async Task<BillDto> GetBillByIdAsync(int id)
        {
            var bill = await _context.Bills
                .Include(b => b.Patient)
                .Include(b => b.Treatment)
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id);

            return bill != null ? MapToDto(bill) : null;
        }

        public async Task<List<BillDto>> GetBillsByPatientAsync(int patientId)
        {
            var bills = await _context.Bills
                .Where(b => b.PatientId == patientId)
                .Include(b => b.Patient)
                .Include(b => b.Treatment)
                .AsNoTracking()
                .ToListAsync();

            return bills.Select(MapToDto).ToList();
        }

        public async Task<BillDto> AddBillAsync(BillDto billDto)
        {
            var bill = new Bill
            {
                PatientId = billDto.PatientId,
                TreatmentId = billDto.TreatmentId,
                BillNumber = billDto.BillNumber,
                IssueDate = billDto.IssueDate,
                DueDate = billDto.DueDate,
                TotalAmount = billDto.TotalAmount,
                PaidAmount = billDto.PaidAmount,
                Status = billDto.Status,
                Description = billDto.Description,
                IsLowCostApplied = billDto.IsLowCostApplied,
                DiscountPercentage = billDto.DiscountPercentage,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Bills.Add(bill);
            await _context.SaveChangesAsync();

            bill = await _context.Bills
                .Include(b => b.Patient)
                .Include(b => b.Treatment)
                .FirstOrDefaultAsync(b => b.Id == bill.Id);

            return MapToDto(bill);
        }

        public async Task<BillDto> UpdateBillAsync(BillDto billDto)
        {
            var bill = await _context.Bills.FindAsync(billDto.Id);
            if (bill == null)
                throw new ArgumentException("Bill not found");

            bill.BillNumber = billDto.BillNumber;
            bill.IssueDate = billDto.IssueDate;
            bill.DueDate = billDto.DueDate;
            bill.TotalAmount = billDto.TotalAmount;
            bill.PaidAmount = billDto.PaidAmount;
            bill.Status = billDto.Status;
            bill.Description = billDto.Description;
            bill.IsLowCostApplied = billDto.IsLowCostApplied;
            bill.DiscountPercentage = billDto.DiscountPercentage;
            bill.UpdatedAt = DateTime.UtcNow;

            _context.Bills.Update(bill);
            await _context.SaveChangesAsync();

            bill = await _context.Bills
                .Include(b => b.Patient)
                .Include(b => b.Treatment)
                .FirstOrDefaultAsync(b => b.Id == bill.Id);

            return MapToDto(bill);
        }

        public async Task DeleteBillAsync(int id)
        {
            var bill = await _context.Bills.FindAsync(id);
            if (bill != null)
            {
                _context.Bills.Remove(bill);
                await _context.SaveChangesAsync();
            }
        }

        private BillDto MapToDto(Bill bill)
        {
            return new BillDto
            {
                Id = bill.Id,
                PatientId = bill.PatientId,
                PatientName = bill.Patient?.FullName,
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
}
