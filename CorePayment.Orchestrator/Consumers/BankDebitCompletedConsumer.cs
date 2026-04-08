using CorePayment.Orchestrator.State;
using CorePayment.Shared.Contracts.Messages;
using MassTransit;

namespace CorePayment.Orchestrator.Consumers;

public sealed class BankDebitCompletedConsumer(
    PaymentStateStore stateStore,
    IPublishEndpoint publishEndpoint,
    ILogger<BankDebitCompletedConsumer> logger)
    : IConsumer<BankDebitCompletedEvent>
{
    public async Task Consume(ConsumeContext<BankDebitCompletedEvent> context)
    {
        var message = context.Message;
        stateStore.RecordBankResult(message.PaymentId, message.Succeeded, message.FailureReason);

        logger.LogInformation(
            "Bank result received for PaymentId {PaymentId}. Success: {Succeeded}",
            message.PaymentId,
            message.Succeeded);

        var decision = stateStore.TryFinalize(message.PaymentId);
        if (!decision.ReadyToPublish)
        {
            return;
        }

        if (decision.Succeeded)
        {
            await publishEndpoint.Publish(
                new PaymentCompletedEvent(
                    message.PaymentId,
                    decision.CustomerId!,
                    decision.Amount,
                    decision.Currency!,
                    DateTime.UtcNow),
                context.CancellationToken);

            return;
        }

        await publishEndpoint.Publish(
            new PaymentFailedEvent(
                message.PaymentId,
                decision.FailureReason ?? "Unknown failure.",
                DateTime.UtcNow),
            context.CancellationToken);
    }
}
