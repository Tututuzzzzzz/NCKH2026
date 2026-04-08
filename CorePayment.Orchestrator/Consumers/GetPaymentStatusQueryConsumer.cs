using CorePayment.Orchestrator.State;
using CorePayment.Shared.Contracts.Messages;
using MassTransit;

namespace CorePayment.Orchestrator.Consumers;

public sealed class GetPaymentStatusQueryConsumer(PaymentStateStore stateStore)
    : IConsumer<GetPaymentStatusQuery>
{
    public Task Consume(ConsumeContext<GetPaymentStatusQuery> context)
    {
        var paymentId = context.Message.PaymentId;
        var status = stateStore.GetStatus(paymentId)
            ?? new PaymentStatusResponse(paymentId, "Unknown", "No status found.", DateTime.UtcNow);

        return context.RespondAsync(status);
    }
}
