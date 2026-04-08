namespace CorePayment.Shared.Contracts.Messages;

public record SubmitPaymentRequest(string CustomerId, decimal Amount, string Currency = "USD");

public record SubmitPaymentResponse(Guid PaymentId, string Status, string Message);

public record SubmitPaymentCommand(
    Guid PaymentId,
    string CustomerId,
    decimal Amount,
    string Currency,
    DateTime RequestedAtUtc);

public record ReserveWalletFundsCommand(
    Guid PaymentId,
    string CustomerId,
    decimal Amount,
    string Currency,
    DateTime RequestedAtUtc);

public record ProcessBankDebitCommand(
    Guid PaymentId,
    string CustomerId,
    decimal Amount,
    string Currency,
    DateTime RequestedAtUtc);

public record WalletReservationCompletedEvent(
    Guid PaymentId,
    bool Succeeded,
    string? FailureReason,
    DateTime ProcessedAtUtc);

public record BankDebitCompletedEvent(
    Guid PaymentId,
    bool Succeeded,
    string? FailureReason,
    DateTime ProcessedAtUtc);

public record PaymentCompletedEvent(
    Guid PaymentId,
    string CustomerId,
    decimal Amount,
    string Currency,
    DateTime CompletedAtUtc);

public record PaymentFailedEvent(
    Guid PaymentId,
    string FailureReason,
    DateTime FailedAtUtc);

public record GetPaymentStatusQuery(Guid PaymentId);

public record PaymentStatusResponse(
    Guid PaymentId,
    string Status,
    string? FailureReason,
    DateTime UpdatedAtUtc);
