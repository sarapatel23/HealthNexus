using Xunit;
using HealthNexus.Models;

namespace HealthNexus.Domain.Tests;

public class PatientTests
{
    [Fact]
    public void Create_WithValidDetails_CreatesPatientWithNormalizedValues()
    {
        var patient = Patient.Create(
            fullName: "  Alice Anderson  ",
            dateOfBirth: new DateTime(1990, 5, 10, 14, 30, 0),
            gender: "  Female ",
            contactNumber: " 555-1234 ",
            address: "  101 Oak Lane ",
            assignedDoctorId: 2,
            medicalHistory: "  Asthma ");

        Assert.Equal("Alice Anderson", patient.FullName);
        Assert.Equal(new DateTime(1990, 5, 10), patient.DateOfBirth);
        Assert.Equal("Female", patient.Gender);
        Assert.Equal("555-1234", patient.ContactNumber);
        Assert.Equal("101 Oak Lane", patient.Address);
        Assert.Equal("Asthma", patient.MedicalHistory);
        Assert.Equal(2, patient.AssignedDoctorId);
        Assert.NotEqual(default, patient.CreatedAt);
        Assert.True(patient.UpdatedAt >= patient.CreatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_WithMissingName_Throws(string fullName)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            Patient.Create(fullName, ValidDateOfBirth, "Female", "555-1234", "101 Oak Lane", 2));

        Assert.Equal("fullName", exception.ParamName);
    }

    [Fact]
    public void Create_WithFutureDateOfBirth_Throws()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            Patient.Create("Alice Anderson", DateTime.UtcNow.Date.AddDays(1), "Female", "555-1234", "101 Oak Lane", 2));

        Assert.Equal("dateOfBirth", exception.ParamName);
    }

    [Fact]
    public void Create_WithInvalidDoctorId_Throws()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            Patient.Create("Alice Anderson", ValidDateOfBirth, "Female", "555-1234", "101 Oak Lane", 0));

        Assert.Equal("assignedDoctorId", exception.ParamName);
    }

    [Fact]
    public void UpdateDetails_WithValidDetails_UpdatesDetailsAndTimestamp()
    {
        var patient = Patient.Create(
            "Alice Anderson",
            ValidDateOfBirth,
            "Female",
            "555-1234",
            "101 Oak Lane",
            2);
        var originalCreatedAt = patient.CreatedAt;
        var originalUpdatedAt = patient.UpdatedAt;

        patient.UpdateDetails(
            fullName: "  Alice Updated  ",
            dateOfBirth: new DateTime(1991, 6, 11, 8, 0, 0),
            gender: " Female ",
            contactNumber: " 555-9876 ",
            address: " 202 Pine Road ",
            assignedDoctorId: 3,
            medicalHistory: " Hypertension ");

        Assert.Equal("Alice Updated", patient.FullName);
        Assert.Equal(new DateTime(1991, 6, 11), patient.DateOfBirth);
        Assert.Equal("Female", patient.Gender);
        Assert.Equal("555-9876", patient.ContactNumber);
        Assert.Equal("202 Pine Road", patient.Address);
        Assert.Equal("Hypertension", patient.MedicalHistory);
        Assert.Equal(3, patient.AssignedDoctorId);
        Assert.Equal(originalCreatedAt, patient.CreatedAt);
        Assert.True(patient.UpdatedAt >= originalUpdatedAt);
    }

    [Fact]
    public void UpdateDetails_WithInvalidAddress_DoesNotChangePatient()
    {
        var patient = Patient.Create(
            "Alice Anderson",
            ValidDateOfBirth,
            "Female",
            "555-1234",
            "101 Oak Lane",
            2);

        var originalName = patient.FullName;
        var originalAddress = patient.Address;

        Assert.Throws<ArgumentException>(() =>
            patient.UpdateDetails(
                "Changed Name",
                ValidDateOfBirth,
                "Female",
                "555-1234",
                "",
                2));

        Assert.Equal(originalName, patient.FullName);
        Assert.Equal(originalAddress, patient.Address);
    }

    private static DateTime ValidDateOfBirth => new(1990, 5, 10);
}
