// Contracts/DeviceContracts.cs
using System.ComponentModel.DataAnnotations;

namespace IoTTelemetryLab.Contracts;

public record DeviceNameRequest(
    [Required(ErrorMessage = "Назва пристрою обов'язкова.")]
    [StringLength(100, ErrorMessage = "Назва пристрою не може перевищувати 100 символів.")]
    string Name);
