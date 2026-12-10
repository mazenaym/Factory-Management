namespace PlasticFactoryManagement.Models.Common.Enums;
// TASK-053. Stored as int; never renumber.
public enum AdjustmentReason
{
    Loss = 1,
    Theft = 2,
    Damage = 3,
    Evaporation = 4,
    MeasurementError = 5,
    Found = 6,
    Other = 7
}
