using HealthNexus.ApplicationLayer.Auth.Abstractions;
using HealthNexus.ApplicationLayer.Auth.Handlers;
using HealthNexus.ApplicationLayer.Abstractions;
using HealthNexus.ApplicationLayer.Appointments.Abstractions;
using HealthNexus.ApplicationLayer.Billing.Abstractions;
using HealthNexus.ApplicationLayer.Rooms.Abstractions;
using HealthNexus.ApplicationLayer.Equipment.Abstractions;
using HealthNexus.ApplicationLayer.MedicalRecords.Abstractions;
using HealthNexus.ApplicationLayer.Reports.Abstractions;
using HealthNexus.ApplicationLayer.Patients.Abstractions;
using HealthNexus.ApplicationLayer.Patients.Handlers;
using HealthNexus.ApplicationLayer.Treatments.Abstractions;
using HealthNexus.Infrastructure.Data;
using HealthNexus.Infrastructure.Auth;
using HealthNexus.ApplicationLayer.Audit;
using HealthNexus.Infrastructure.Audit;
using HealthNexus.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HealthNexus.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<HealthNexusDbContext>(options =>
            options
                .UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection"),
                    sqlOptions => sqlOptions.CommandTimeout(30))
                .EnableSensitiveDataLogging(false)
                .EnableDetailedErrors(false));

        services.AddScoped<IUserAuthenticationStore, UserAuthenticationStore>();
        services.AddScoped<IPasswordHashService, BcryptPasswordHashService>();
        services.AddScoped<IPatientDataAudit, PatientDataAudit>();
        services.AddScoped<ILoginCommandHandler, LoginCommandHandler>();

        services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IPatientDataStore>(sp => (IPatientDataStore)sp.GetRequiredService<IPatientRepository>());
        services.AddScoped<IDoctorLookup>(sp => (IDoctorLookup)sp.GetRequiredService<IPatientRepository>());
        services.AddScoped<IMedicalRecordRepository, MedicalRecordRepository>();
        services.AddScoped<ITreatmentRepository, TreatmentRepository>();
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddScoped<IBillRepository, BillRepository>();
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<IEquipmentRepository, EquipmentRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();

        services.AddScoped<ICreatePatientCommandHandler, CreatePatientCommandHandler>();
        services.AddScoped<IUpdatePatientCommandHandler, UpdatePatientCommandHandler>();
        services.AddScoped<IDeletePatientCommandHandler, DeletePatientCommandHandler>();
        services.AddScoped<IGetPatientsQueryHandler, GetPatientsQueryHandler>();
        services.AddScoped<IGetPatientByIdQueryHandler, GetPatientByIdQueryHandler>();
        services.AddScoped<IGetActiveDoctorsQueryHandler, GetActiveDoctorsQueryHandler>();

        return services;
    }
}
