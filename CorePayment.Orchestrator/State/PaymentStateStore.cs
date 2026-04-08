using System.Collections.Concurrent;
using CorePayment.Shared.Contracts.Messages;

namespace CorePayment.Orchestrator.State;

public sealed class PaymentStateStore
{
    private readonly ConcurrentDictionary<Guid, PaymentProcessState> _states = new();

    public void MarkSubmitted(SubmitPaymentCommand command)
    {
        var state = _states.GetOrAdd(command.PaymentId, _ => new PaymentProcessState(command.PaymentId));

        lock (state.SyncRoot)
        {
            state.CustomerId = command.CustomerId;
            state.Amount = command.Amount;
            state.Currency = command.Currency;
            state.Status = "Processing";
            state.UpdatedAtUtc = DateTime.UtcNow;
        }
    }

    public void RecordWalletResult(Guid paymentId, bool succeeded, string? failureReason)
    {
        var state = _states.GetOrAdd(paymentId, id => new PaymentProcessState(id));

        lock (state.SyncRoot)
        {
            state.WalletCompleted = true;
            state.WalletSucceeded = succeeded;
            state.FailureReason ??= failureReason;
            state.UpdatedAtUtc = DateTime.UtcNow;
        }
    }

    public void RecordBankResult(Guid paymentId, bool succeeded, string? failureReason)
    {
        var state = _states.GetOrAdd(paymentId, id => new PaymentProcessState(id));

        lock (state.SyncRoot)
        {
            state.BankCompleted = true;
            state.BankSucceeded = succeeded;
            state.FailureReason ??= failureReason;
            state.UpdatedAtUtc = DateTime.UtcNow;
        }
    }

    public FinalizationDecision TryFinalize(Guid paymentId)
    {
        if (!_states.TryGetValue(paymentId, out var state))
        {
            return new FinalizationDecision(false, false, null);
        }

        lock (state.SyncRoot)
        {
            if (state.Finalized || !state.WalletCompleted || !state.BankCompleted)
            {
                return new FinalizationDecision(false, false, null);
            }

            state.Finalized = true;
            state.UpdatedAtUtc = DateTime.UtcNow;

            if (state.WalletSucceeded && state.BankSucceeded)
            {
                state.Status = "Completed";
                return new FinalizationDecision(
                    true,
                    true,
                    null,
                    state.CustomerId,
                    state.Amount,
                    state.Currency);
            }

            state.Status = "Failed";
            var reason = state.FailureReason ?? "Payment failed in downstream services.";
            state.FailureReason = reason;
            return new FinalizationDecision(true, false, reason);
        }
    }

    public PaymentStatusResponse? GetStatus(Guid paymentId)
    {
        if (!_states.TryGetValue(paymentId, out var state))
        {
            return null;
        }

        lock (state.SyncRoot)
        {
            return new PaymentStatusResponse(
                state.PaymentId,
                state.Status,
                state.FailureReason,
                state.UpdatedAtUtc);
        }
    }

    public sealed record FinalizationDecision(
        bool ReadyToPublish,
        bool Succeeded,
        string? FailureReason,
        string? CustomerId = null,
        decimal Amount = 0,
        string? Currency = null);

    private sealed class PaymentProcessState
    {
        public PaymentProcessState(Guid paymentId)
        {
            PaymentId = paymentId;
            Status = "Submitted";
            UpdatedAtUtc = DateTime.UtcNow;
        }

        public Guid PaymentId { get; }
        public object SyncRoot { get; } = new();
        public string Status { get; set; }
        public string? CustomerId { get; set; }
        public decimal Amount { get; set; }
        public string? Currency { get; set; }
        public bool WalletCompleted { get; set; }
        public bool WalletSucceeded { get; set; }
        public bool BankCompleted { get; set; }
        public bool BankSucceeded { get; set; }
        public string? FailureReason { get; set; }
        public bool Finalized { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }
}
