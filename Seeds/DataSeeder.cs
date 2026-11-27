using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.Infrastructure.Data;
using HealthNexus.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthNexus.Seeds
{
    public class DataSeeder
    {
        public const string DevelopmentAdminPassword = "HN-Admin-2026-V7!Sunrise";
        public const string DevelopmentDoctorPassword = "HN-Doctor-2026-K4!Steth";
        public const string DevelopmentNursePassword = "HN-Nurse-2026-P9!Care";

        public static async Task SeedAsync(
            HealthNexusDbContext context,
            IPasswordHashService passwordHashService,
            ILogger<DataSeeder> logger,
            bool isDevelopment)
        {
            try
            {
                // Seed Roles
                if (!await context.Roles.AnyAsync())
                {
                    context.Roles.AddRange(
                        new Role { Name = "Admin" },
                        new Role { Name = "Doctor" },
                        new Role { Name = "Nurse" },
                        new Role { Name = "Patient" }
                    );
                    await context.SaveChangesAsync();
                }

                // Seed Users (5 Doctors + 5 Nurses + 1 Admin)
                if (isDevelopment && !await context.Users.AnyAsync())
                {
                    var users = new List<User>
                    {
                        new User { FullName = "Admin User", Email = "admin@healthnexus.com", PasswordHash = passwordHashService.HashPassword(DevelopmentAdminPassword), RoleId = 1, IsActive = true, CreatedAt = DateTime.UtcNow },
                        
                        // 5 Doctors
                        new User { FullName = "Dr. John Smith", Email = "john.smith@healthnexus.com", PasswordHash = passwordHashService.HashPassword(DevelopmentDoctorPassword), RoleId = 2, IsActive = true, CreatedAt = DateTime.UtcNow },
                        new User { FullName = "Dr. Manjeet Singh", Email = "manjeet.singh@healthnexus.com", PasswordHash = passwordHashService.HashPassword(DevelopmentDoctorPassword), RoleId = 2, IsActive = true, CreatedAt = DateTime.UtcNow },
                        new User { FullName = "Dr. Sara Patel", Email = "sara.patel@healthnexus.com", PasswordHash = passwordHashService.HashPassword(DevelopmentDoctorPassword), RoleId = 2, IsActive = true, CreatedAt = DateTime.UtcNow },
                        new User { FullName = "Dr. Michael Johnson", Email = "michael.johnson@healthnexus.com", PasswordHash = passwordHashService.HashPassword(DevelopmentDoctorPassword), RoleId = 2, IsActive = true, CreatedAt = DateTime.UtcNow },
                        new User { FullName = "Dr. Emily Davis", Email = "emily.davis@healthnexus.com", PasswordHash = passwordHashService.HashPassword(DevelopmentDoctorPassword), RoleId = 2, IsActive = true, CreatedAt = DateTime.UtcNow },
                        
                        // 5 Nurses
                        new User { FullName = "Nurse Sarah Johnson", Email = "sarah.johnson@healthnexus.com", PasswordHash = passwordHashService.HashPassword(DevelopmentNursePassword), RoleId = 3, IsActive = true, CreatedAt = DateTime.UtcNow },
                        new User { FullName = "Nurse Maria Garcia", Email = "maria.garcia@healthnexus.com", PasswordHash = passwordHashService.HashPassword(DevelopmentNursePassword), RoleId = 3, IsActive = true, CreatedAt = DateTime.UtcNow },
                        new User { FullName = "Nurse James Wilson", Email = "james.wilson@healthnexus.com", PasswordHash = passwordHashService.HashPassword(DevelopmentNursePassword), RoleId = 3, IsActive = true, CreatedAt = DateTime.UtcNow },
                        new User { FullName = "Nurse Anna Brown", Email = "anna.brown@healthnexus.com", PasswordHash = passwordHashService.HashPassword(DevelopmentNursePassword), RoleId = 3, IsActive = true, CreatedAt = DateTime.UtcNow },
                        new User { FullName = "Nurse Robert Taylor", Email = "robert.taylor@healthnexus.com", PasswordHash = passwordHashService.HashPassword(DevelopmentNursePassword), RoleId = 3, IsActive = true, CreatedAt = DateTime.UtcNow }
                    };

                    context.Users.AddRange(users);
                    await context.SaveChangesAsync();
                }

                if (isDevelopment)
                {
                    await RepairDevelopmentDemoCredentialsAsync(
                        context,
                        passwordHashService,
                        isDevelopment);
                }

                // Seed Rooms (20 total)
                if (!await context.Rooms.AnyAsync())
                {
                    var rooms = new List<Room>();
                    var roomTypes = new[] { "ICU", "ICU", "Private", "Private", "Semi-Private", "Semi-Private", "General" };
                    var dayRates = new decimal[] { 500, 500, 300, 300, 200, 200, 100 };
                    
                    for (int i = 1; i <= 20; i++)
                    {
                        var typeIndex = (i - 1) % roomTypes.Length;
                        var status = i % 3 == 0 ? "Occupied" : i % 5 == 0 ? "Maintenance" : "Available";
                        
                        rooms.Add(new Room
                        {
                            RoomNumber = $"Room {i:D3}",
                            RoomType = roomTypes[typeIndex],
                            Capacity = typeIndex < 2 ? 1 : typeIndex < 4 ? 2 : 4,
                            CurrentOccupancy = status == "Occupied" ? 1 : 0,
                            Status = status,
                            DailyRate = dayRates[typeIndex],
                            Facilities = typeIndex < 2 ? "ICU monitors, Ventilator, Oxygen" : typeIndex < 4 ? "TV, WiFi, Attached washroom" : "Basic amenities",
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        });
                    }

                    context.Rooms.AddRange(rooms);
                    await context.SaveChangesAsync();
                }

                // Seed Equipment (8 pieces)
                if (!await context.Equipment.AnyAsync())
                {
                    var equipment = new List<Equipment>
                    {
                        new Equipment { EquipmentName = "ECG Machine", EquipmentCode = "ECG001", Category = "Diagnostic", Status = "Available", PurchaseDate = new DateTime(2022, 1, 15), MaintenanceDate = DateTime.UtcNow.AddMonths(-2), Location = "Room 101", AvailableQuantity = 3, TotalQuantity = 3, ManufacturerName = "Philips", Specifications = "12-lead ECG, LCD display", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Equipment { EquipmentName = "X-Ray Machine", EquipmentCode = "XR001", Category = "Diagnostic", Status = "In Use", PurchaseDate = new DateTime(2021, 6, 20), MaintenanceDate = DateTime.UtcNow.AddMonths(-3), Location = "Radiology", AvailableQuantity = 1, TotalQuantity = 2, ManufacturerName = "GE Healthcare", Specifications = "Digital radiography system", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Equipment { EquipmentName = "Ventilator", EquipmentCode = "VEN001", Category = "Monitoring", Status = "Available", PurchaseDate = new DateTime(2023, 3, 10), MaintenanceDate = DateTime.UtcNow.AddDays(-15), Location = "ICU", AvailableQuantity = 4, TotalQuantity = 5, ManufacturerName = "Siemens", Specifications = "Advanced life support ventilator", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Equipment { EquipmentName = "Ultrasound Machine", EquipmentCode = "US001", Category = "Diagnostic", Status = "Available", PurchaseDate = new DateTime(2022, 8, 5), MaintenanceDate = DateTime.UtcNow.AddMonths(-1), Location = "OB-GYN", AvailableQuantity = 2, TotalQuantity = 2, ManufacturerName = "Samsung Medison", Specifications = "Portable ultrasound with color doppler", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Equipment { EquipmentName = "CT Scanner", EquipmentCode = "CT001", Category = "Diagnostic", Status = "Maintenance", PurchaseDate = new DateTime(2020, 4, 12), MaintenanceDate = DateTime.UtcNow.AddDays(-5), Location = "Imaging Center", AvailableQuantity = 0, TotalQuantity = 1, ManufacturerName = "Canon Medical", Specifications = "Multi-slice CT scanner, 256 slices", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Equipment { EquipmentName = "MRI Machine", EquipmentCode = "MRI001", Category = "Diagnostic", Status = "Available", PurchaseDate = new DateTime(2019, 9, 25), MaintenanceDate = DateTime.UtcNow.AddMonths(-2), Location = "Imaging Center", AvailableQuantity = 1, TotalQuantity = 1, ManufacturerName = "Siemens", Specifications = "1.5T Closed bore MRI", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Equipment { EquipmentName = "Defibrillator", EquipmentCode = "DEF001", Category = "Surgical", Status = "Available", PurchaseDate = new DateTime(2023, 1, 8), MaintenanceDate = DateTime.UtcNow.AddMonths(-4), Location = "Emergency", AvailableQuantity = 6, TotalQuantity = 6, ManufacturerName = "Zoll", Specifications = "Automated external defibrillator", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Equipment { EquipmentName = "Oxygen Tank", EquipmentCode = "O2001", Category = "Monitoring", Status = "Available", PurchaseDate = new DateTime(2023, 2, 14), MaintenanceDate = DateTime.UtcNow.AddDays(-10), Location = "All Wards", AvailableQuantity = 15, TotalQuantity = 20, ManufacturerName = "BOC", Specifications = "High pressure oxygen cylinders", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
                    };

                    context.Equipment.AddRange(equipment);
                    await context.SaveChangesAsync();
                }

                // Seed Patients (10 total)
                if (!await context.Patients.AnyAsync())
                {
                    var doctors = await context.Users.Where(u => u.RoleId == 2).ToListAsync();
                    var rooms = await context.Rooms.Where(r => r.Status == "Occupied").Take(5).ToListAsync();
                    
                    var patients = new List<Patient>
                    {
                        new Patient { FullName = "Alice Anderson", DateOfBirth = new DateTime(1975, 3, 12), Gender = "Female", ContactNumber = "+1-555-0001", Email = "alice@example.com", BloodGroup = "O+", EmergencyContact = "Bob Anderson", EmergencyContactNumber = "+1-555-0009", Address = "101 Oak Lane", City = "Springfield", State = "IL", ZipCode = "62701", Allergies = "Penicillin", CurrentMedications = "Metformin, Lisinopril", IsLowIncome = false, MedicalHistory = "Diabetes, Hypertension", AssignedDoctorId = doctors[0].Id, RoomId = rooms.Count > 0 ? rooms[0].Id : null, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Patient { FullName = "Bob Brown", DateOfBirth = new DateTime(1980, 6, 8), Gender = "Male", ContactNumber = "+1-555-0002", Email = "bob@example.com", BloodGroup = "A+", EmergencyContact = "Carol Brown", EmergencyContactNumber = "+1-555-0010", Address = "202 Elm St", City = "Springfield", State = "IL", ZipCode = "62702", Allergies = "None", CurrentMedications = "Aspirin", IsLowIncome = false, MedicalHistory = "Hypertension", AssignedDoctorId = doctors[1].Id, RoomId = rooms.Count > 1 ? rooms[1].Id : null, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Patient { FullName = "Carol Chen", DateOfBirth = new DateTime(1992, 9, 20), Gender = "Female", ContactNumber = "+1-555-0003", Email = "carol@example.com", BloodGroup = "B+", EmergencyContact = "David Chen", EmergencyContactNumber = "+1-555-0011", Address = "303 Maple Ave", City = "Springfield", State = "IL", ZipCode = "62703", Allergies = "Sulfa", CurrentMedications = "Inhaler", IsLowIncome = true, MedicalHistory = "Asthma", AssignedDoctorId = doctors[2].Id, RoomId = rooms.Count > 2 ? rooms[2].Id : null, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Patient { FullName = "David Davis", DateOfBirth = new DateTime(1988, 1, 14), Gender = "Male", ContactNumber = "+1-555-0004", Email = "david@example.com", BloodGroup = "AB-", EmergencyContact = "Emma Davis", EmergencyContactNumber = "+1-555-0012", Address = "404 Pine Rd", City = "Springfield", State = "IL", ZipCode = "62704", Allergies = "Latex", CurrentMedications = "Cholesterol meds", IsLowIncome = false, MedicalHistory = "High Cholesterol", AssignedDoctorId = doctors[3].Id, RoomId = rooms.Count > 3 ? rooms[3].Id : null, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Patient { FullName = "Emma Evans", DateOfBirth = new DateTime(1995, 4, 7), Gender = "Female", ContactNumber = "+1-555-0005", Email = "emma@example.com", BloodGroup = "O-", EmergencyContact = "Frank Evans", EmergencyContactNumber = "+1-555-0013", Address = "505 Cedar Ln", City = "Springfield", State = "IL", ZipCode = "62705", Allergies = "Iodine", CurrentMedications = "None", IsLowIncome = false, MedicalHistory = "Thyroid disorder", AssignedDoctorId = doctors[4].Id, RoomId = rooms.Count > 4 ? rooms[4].Id : null, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Patient { FullName = "Frank Fisher", DateOfBirth = new DateTime(1970, 11, 25), Gender = "Male", ContactNumber = "+1-555-0006", Email = "frank@example.com", BloodGroup = "A-", EmergencyContact = "Grace Fisher", EmergencyContactNumber = "+1-555-0014", Address = "606 Birch Way", City = "Springfield", State = "IL", ZipCode = "62706", Allergies = "NSAIDs", CurrentMedications = "Blood pressure meds", IsLowIncome = true, MedicalHistory = "Arthritis, Hypertension", AssignedDoctorId = doctors[0].Id, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Patient { FullName = "Grace Grant", DateOfBirth = new DateTime(1965, 7, 18), Gender = "Female", ContactNumber = "+1-555-0007", Email = "grace@example.com", BloodGroup = "B-", EmergencyContact = "Henry Grant", EmergencyContactNumber = "+1-555-0015", Address = "707 Walnut St", City = "Springfield", State = "IL", ZipCode = "62707", Allergies = "Gluten", CurrentMedications = "Thyroid hormone", IsLowIncome = false, MedicalHistory = "Hypothyroidism", AssignedDoctorId = doctors[1].Id, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Patient { FullName = "Henry Harris", DateOfBirth = new DateTime(1982, 5, 30), Gender = "Male", ContactNumber = "+1-555-0008", Email = "henry@example.com", BloodGroup = "AB+", EmergencyContact = "Iris Harris", EmergencyContactNumber = "+1-555-0016", Address = "808 Spruce Ave", City = "Springfield", State = "IL", ZipCode = "62708", Allergies = "None", CurrentMedications = "Antibiotic", IsLowIncome = false, MedicalHistory = "Infection recovery", AssignedDoctorId = doctors[2].Id, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Patient { FullName = "Iris Irving", DateOfBirth = new DateTime(1998, 8, 11), Gender = "Female", ContactNumber = "+1-555-0017", Email = "iris@example.com", BloodGroup = "O+", EmergencyContact = "Jack Irving", EmergencyContactNumber = "+1-555-0018", Address = "909 Ash Ln", City = "Springfield", State = "IL", ZipCode = "62709", Allergies = "Pollen", CurrentMedications = "Antihistamine", IsLowIncome = false, MedicalHistory = "Allergic rhinitis", AssignedDoctorId = doctors[3].Id, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                        new Patient { FullName = "Jack Jones", DateOfBirth = new DateTime(1955, 12, 2), Gender = "Male", ContactNumber = "+1-555-0019", Email = "jack@example.com", BloodGroup = "A+", EmergencyContact = "Karen Jones", EmergencyContactNumber = "+1-555-0020", Address = "1010 Oak Blvd", City = "Springfield", State = "IL", ZipCode = "62710", Allergies = "Aspirin", CurrentMedications = "Warfarin", IsLowIncome = true, MedicalHistory = "Atrial fibrillation", AssignedDoctorId = doctors[4].Id, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
                    };

                    context.Patients.AddRange(patients);
                    await context.SaveChangesAsync();
                }

                // Seed Treatments
                if (!await context.Treatments.AnyAsync())
                {
                    var patients = await context.Patients.ToListAsync();
                    var doctors = await context.Users.Where(u => u.RoleId == 2).ToListAsync();
                    var treatments = new List<Treatment>();

                    for (int i = 0; i < 15; i++)
                    {
                        var patient = patients[i % patients.Count];
                        var doctor = doctors[i % doctors.Count];
                        var startDate = DateTime.UtcNow.AddDays(-(i * 5));
                        var status = i % 3 == 0 ? "Completed" : i % 3 == 1 ? "On Hold" : "Ongoing";

                        treatments.Add(new Treatment
                        {
                            PatientId = patient.Id,
                            DoctorId = doctor.Id,
                            TreatmentName = new[] { "Diabetes Management", "Hypertension Control", "Respiratory Therapy", "Post-Surgery Recovery", "Cardiac Rehabilitation" }[i % 5],
                            Description = "Comprehensive treatment plan tailored to patient needs",
                            StartDate = startDate,
                            EndDate = status == "Completed" ? startDate.AddDays(30) : null,
                            Status = status,
                            TotalCost = 5000 + (i * 500),
                            PaidAmount = status == "Completed" ? 5000 + (i * 500) : (i % 2 == 0 ? 2500 + (i * 250) : 0),
                            IsLowCostSupport = patient.IsLowIncome,
                            CreatedAt = startDate,
                            UpdatedAt = DateTime.UtcNow
                        });
                    }

                    context.Treatments.AddRange(treatments);
                    await context.SaveChangesAsync();
                }

                // Seed Bills
                if (!await context.Bills.AnyAsync())
                {
                    var patients = await context.Patients.ToListAsync();
                    var treatments = await context.Treatments.ToListAsync();
                    var bills = new List<Bill>();

                    for (int i = 0; i < 20; i++)
                    {
                        var patient = patients[i % patients.Count];
                        var treatment = treatments.Count > 0 ? treatments[i % treatments.Count] : null;
                        var issueDate = DateTime.UtcNow.AddDays(-(i * 3));
                        var status = i % 4 == 0 ? "Paid" : i % 4 == 1 ? "Pending" : i % 4 == 2 ? "Partial" : "Overdue";

                        bills.Add(new Bill
                        {
                            PatientId = patient.Id,
                            TreatmentId = treatment?.Id,
                            BillNumber = $"BILL{DateTime.UtcNow.Year}{i:D4}",
                            IssueDate = issueDate,
                            DueDate = issueDate.AddDays(30),
                            TotalAmount = 10000 + (i * 1000),
                            PaidAmount = status == "Paid" ? 10000 + (i * 1000) : status == "Partial" ? (10000 + (i * 1000)) / 2 : 0,
                            Status = status,
                            Description = $"Medical charges for {patient.FullName}",
                            IsLowCostApplied = patient.IsLowIncome,
                            DiscountPercentage = patient.IsLowIncome ? 15 : 0,
                            CreatedAt = issueDate,
                            UpdatedAt = DateTime.UtcNow
                        });
                    }

                    context.Bills.AddRange(bills);
                    await context.SaveChangesAsync();
                }

                // Seed Appointments
                if (!await context.Appointments.AnyAsync())
                {
                    var patients = await context.Patients.ToListAsync();
                    var doctors = await context.Users.Where(u => u.RoleId == 2).ToListAsync();
                    var appointments = new List<Appointment>();

                    for (int i = 0; i < 25; i++)
                    {
                        var patient = patients[i % patients.Count];
                        var doctor = doctors[i % doctors.Count];
                        var appointmentDate = DateTime.UtcNow.AddDays(i - 5);
                        var status = i < 5 ? "Completed" : i < 10 ? "No-show" : i < 15 ? "Cancelled" : "Scheduled";

                        appointments.Add(new Appointment
                        {
                            PatientId = patient.Id,
                            DoctorId = doctor.Id,
                            AppointmentDate = appointmentDate,
                            Duration = TimeSpan.FromMinutes(30),
                            Status = status,
                            Reason = new[] { "General checkup", "Follow-up consultation", "Lab results review", "Prescription renewal", "Emergency visit" }[i % 5],
                            Notes = "Patient attended appointment and discussed treatment plan",
                            CreatedAt = appointmentDate.AddDays(-7),
                            UpdatedAt = DateTime.UtcNow
                        });
                    }

                    context.Appointments.AddRange(appointments);
                    await context.SaveChangesAsync();
                }

                // Seed Reports
                if (!await context.Reports.AnyAsync())
                {
                    var patients = await context.Patients.ToListAsync();
                    var doctors = await context.Users.Where(u => u.RoleId == 2).ToListAsync();
                    var reports = new List<Report>();

                    var reportTypes = new[] { "Lab", "Imaging", "Pathology", "Cardiology", "Neurology" };

                    for (int i = 0; i < 20; i++)
                    {
                        var patient = patients[i % patients.Count];
                        var doctor = doctors[i % doctors.Count];
                        var reportDate = DateTime.UtcNow.AddDays(-(i * 2));
                        var status = i % 3 == 0 ? "Finalized" : i % 3 == 1 ? "Reviewed" : "Pending";

                        reports.Add(new Report
                        {
                            PatientId = patient.Id,
                            DoctorId = doctor.Id,
                            ReportType = reportTypes[i % reportTypes.Length],
                            ReportTitle = $"{reportTypes[i % reportTypes.Length]} Report - {patient.FullName}",
                            Content = $"Comprehensive medical report for patient {patient.FullName}. Test results are within normal range. No significant abnormalities detected.",
                            ReportDate = reportDate,
                            Status = status,
                            FileUrl = $"/reports/report_{i}.pdf",
                            CreatedAt = reportDate,
                            UpdatedAt = DateTime.UtcNow
                        });
                    }

                    context.Reports.AddRange(reports);
                    await context.SaveChangesAsync();
                }

                // Seed Medical Records
                if (!await context.MedicalRecords.AnyAsync())
                {
                    var patients = await context.Patients.ToListAsync();
                    var doctors = await context.Users.Where(u => u.RoleId == 2).ToListAsync();
                    var medicalRecords = new List<MedicalRecord>();

                    for (int i = 0; i < 30; i++)
                    {
                        var patient = patients[i % patients.Count];
                        var doctor = doctors[i % doctors.Count];
                        var recordDate = DateTime.UtcNow.AddDays(-(i * 3));
                        var isActive = i < 15;

                        medicalRecords.Add(new MedicalRecord
                        {
                            PatientId = patient.Id,
                            DoctorId = doctor.Id,
                            RecordDate = recordDate,
                            Diagnosis = new[] { "Diabetes Follow-up", "Respiratory Check", "Blood Pressure Monitoring", "General Checkup", "Post-operative Assessment" }[i % 5],
                            Treatment = new[] { "Insulin adjustment", "Medication review", "Physical therapy", "Rest and observation", "Wound care" }[i % 5],
                            Notes = $"Patient visit #{i + 1}. Status: {(isActive ? "Active" : "Resolved")}. Good progress with treatment.",
                            Status = isActive ? "Active" : "Completed",
                            CreatedAt = recordDate,
                            UpdatedAt = isActive ? DateTime.UtcNow : recordDate
                        });
                    }

                    context.MedicalRecords.AddRange(medicalRecords);
                    await context.SaveChangesAsync();
                }

                logger.LogInformation(
                    new EventId(7410, "DatabaseSeedingCompleted"),
                    "Database seeding completed.");
            }
            catch (Exception)
            {
                logger.LogError(
                    new EventId(7411, "DatabaseSeedingFailed"),
                    "Database seeding failed; application startup will continue.");
            }
        }

        public static async Task RepairDevelopmentDemoCredentialsAsync(
            HealthNexusDbContext context,
            IPasswordHashService passwordHashService,
            bool isDevelopment)
        {
            if (!isDevelopment)
            {
                return;
            }

            var demoAccounts = new Dictionary<string, (int RoleId, string Password)>
            {
                ["admin@healthnexus.com"] = (1, DevelopmentAdminPassword),
                ["john.smith@healthnexus.com"] = (2, DevelopmentDoctorPassword),
                ["sarah.johnson@healthnexus.com"] = (3, DevelopmentNursePassword)
            };

            var emails = demoAccounts.Keys.ToArray();
            var users = await context.Users
                .Where(user => emails.Contains(user.Email))
                .ToListAsync();

            foreach (var user in users)
            {
                if (!demoAccounts.TryGetValue(user.Email, out var demoAccount) ||
                    user.RoleId != demoAccount.RoleId)
                {
                    continue;
                }

                if (!passwordHashService.VerifyPassword(
                    demoAccount.Password,
                    user.PasswordHash))
                {
                    user.PasswordHash =
                        passwordHashService.HashPassword(demoAccount.Password);
                }
            }

            await context.SaveChangesAsync();
        }
    }
}
