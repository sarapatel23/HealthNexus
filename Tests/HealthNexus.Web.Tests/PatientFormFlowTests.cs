using System.ComponentModel.DataAnnotations;
using HealthNexus.ApplicationLayer.Patients.Commands;
using HealthNexus.ApplicationLayer.Patients.DTOs;
using HealthNexus.ApplicationLayer.Patients.Handlers;
using HealthNexus.Pages.Models;

namespace HealthNexus.Web.Tests;

public class PatientFormFlowTests
{
    [Fact]
    public async Task ValidFormMapsToCommandAndInvokesCreateHandler()
    {
        var form = new PatientFormModel
        {
            FullName = "Alice Anderson",
            DateOfBirth = new DateTime(1990, 5, 10),
            Gender = "Female",
            ContactNumber = "555-1234",
            Address = "101 Oak Lane",
            MedicalHistory = "Asthma",
            AssignedDoctorId = 42
        };

        ValidateForm(form);
        var handler = new RecordingCreatePatientHandler();
        var command = PatientFormMapper.ToCreateCommand(form);

        var result = await handler.HandleAsync(command);

        Assert.NotNull(handler.LastCommand);
        Assert.Equal(form.FullName, handler.LastCommand!.FullName);
        Assert.Equal(form.DateOfBirth, handler.LastCommand.DateOfBirth);
        Assert.Equal(form.Gender, handler.LastCommand.Gender);
        Assert.Equal(form.ContactNumber, handler.LastCommand.ContactNumber);
        Assert.Equal(form.Address, handler.LastCommand.Address);
        Assert.Equal(form.MedicalHistory, handler.LastCommand.MedicalHistory);
        Assert.Equal(form.AssignedDoctorId, handler.LastCommand.AssignedDoctorId);
        Assert.Equal("Alice Anderson", result.FullName);
    }

    [Theory]
    [InlineData("", "1990-05-10", "Female", "555-1234", "101 Oak Lane", 42)]
    [InlineData("Alice Anderson", "1990-05-10", "", "555-1234", "101 Oak Lane", 42)]
    [InlineData("Alice Anderson", "1990-05-10", "Female", "", "101 Oak Lane", 42)]
    [InlineData("Alice Anderson", "1990-05-10", "Female", "555-1234", "", 42)]
    [InlineData("Alice Anderson", "1990-05-10", "Female", "555-1234", "101 Oak Lane", 0)]
    public void InvalidFormDoesNotPassValidation(
        string fullName,
        string dateText,
        string gender,
        string contactNumber,
        string address,
        int doctorId)
    {
        var form = new PatientFormModel
        {
            FullName = fullName,
            DateOfBirth = DateTime.TryParse(dateText, out var date) ? date : default,
            Gender = gender,
            ContactNumber = contactNumber,
            Address = address,
            AssignedDoctorId = doctorId
        };

        Assert.NotEmpty(ValidateForm(form));
    }

    [Fact]
    public async Task HandlerValidationErrorIsPreservedAsFriendlyException()
    {
        var handler = new RecordingCreatePatientHandler
        {
            Exception = new ArgumentException("A valid assigned doctor is required.")
        };
        var command = PatientFormMapper.ToCreateCommand(new PatientFormModel
        {
            FullName = "Alice Anderson",
            DateOfBirth = new DateTime(1990, 5, 10),
            Gender = "Female",
            ContactNumber = "555-1234",
            Address = "101 Oak Lane",
            AssignedDoctorId = 42
        });

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            handler.HandleAsync(command));

        Assert.Equal("A valid assigned doctor is required.", exception.Message);
    }

    private static List<ValidationResult> ValidateForm(PatientFormModel form)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(
            form,
            new ValidationContext(form),
            results,
            validateAllProperties: true);
        return results;
    }

    private sealed class RecordingCreatePatientHandler : ICreatePatientCommandHandler
    {
        public CreatePatientCommand? LastCommand { get; private set; }
        public Exception? Exception { get; init; }

        public Task<PatientResultDto> HandleAsync(
            CreatePatientCommand command,
            CancellationToken cancellationToken = default)
        {
            LastCommand = command;
            if (Exception is not null)
            {
                throw Exception;
            }

            return Task.FromResult(new PatientResultDto
            {
                Id = 1,
                FullName = command.FullName,
                DateOfBirth = command.DateOfBirth,
                Gender = command.Gender,
                ContactNumber = command.ContactNumber,
                Address = command.Address,
                AssignedDoctorId = command.AssignedDoctorId
            });
        }
    }
}
