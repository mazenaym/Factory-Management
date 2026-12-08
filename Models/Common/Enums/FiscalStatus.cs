namespace PlasticFactoryManagement.Models.Common.Enums;
// TASK-052. Stored as int; never renumber.
public enum FiscalYearStatus
{
    Open = 1,
    Closed = 2
}

public enum FiscalPeriodStatus
{
    Open = 1,
    Closed = 2,
    Locked = 3
}

public enum PeriodAction
{
    YearCreated = 1,
    PeriodClosed = 2,
    PeriodReopened = 3,
    PeriodLocked = 4,
    PeriodUnlocked = 5,
    YearClosed = 6,
    YearReopened = 7
}
