namespace PlasticFactoryManagement.Services;

// TASK-059: invoice-time payments may now pick the receiving / paying account and ask for the service fee. Those choices join the
// request fingerprint only when used, so every older request keeps its original fingerprint and replays unchanged.
internal static class PaymentFingerprint
{
    public static object With(object payload, int? accountId, bool applyFee) =>
        accountId == null && !applyFee ? payload : new { Document = payload, PaymentAccountId = accountId, ApplyFee = applyFee };
}
