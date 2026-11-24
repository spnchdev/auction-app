namespace Billing.Domain;

/// <summary>
/// Status of a tokenized payment gateway charge attempt.
/// </summary>
public enum PaymentTransactionStatus
{
    Pending,
    Succeeded,
    Failed
}
