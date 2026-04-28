namespace DeadLetterInspector.DlqInspector.Models;

public enum ClassifiedReason
{
    MaxDeliveryExceeded,
    TTLExpired,
    SchemaFailure,
    ExplicitDeadLetter,
    Unknown
}
