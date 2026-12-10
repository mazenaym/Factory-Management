namespace PlasticFactoryManagement.Models.Common.Enums;
// TASK-055. Stored as int; never renumber.
public enum ReturnReason
{
    QualityIssue = 1,
    WrongItem = 2,
    Excess = 3,
    DamagedInTransit = 4,
    CustomerRequest = 5,
    PriceDispute = 6,
    Other = 7
}

// TASK-055: condition of returned goods on a sales return line. Purchase returns are always Good (stock out at batch cost).
public enum ReturnCondition
{
    Good = 1,     // back to the original batch(es) at the saved sale allocation unit cost
    Damaged = 2   // unusable: no stock; its saved cost is recognised as a loss
}
