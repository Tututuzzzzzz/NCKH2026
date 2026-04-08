using CorePayment.Orchestrator.State;
using CorePayment.Shared.Contracts.Messages;
using MassTransit;

namespace CorePayment.Orchestrator.Consumers;

public sealed class WalletReservationCompletedConsumer(
    PaymentStateStore stateStore,
    IPublishEndpoint publishEndpoint,
    ILogger<WalletReservationCompletedConsumer> logger)
    : IConsumer<WalletReservationCompletedEvent>
{
    public async Task Consume(ConsumeContext<WalletReservationCompletedEvent> context)
    {
        var message = context.Message;
        stateStore.RecordWalletResult(message.PaymentId, message.Succeeded, message.FailureReason);

        logger.LogInformation(
            "Wallet result received for PaymentId {PaymentId}. Success: {Succeeded}",
            message.PaymentId,
            message.Succeeded);

        await PublishFinalResultIfReady(message.PaymentId, publishEndpoint, stateStore, context.CancellationToken);
    }

    private static async Task PublishFinalResultIfReady(
        Guid paymentId,
        IPublishEndpoint publishEndpoint,
        PaymentStateStore stateStore,
        CancellationToken cancellationToken)
    {
        var decision = stateStore.TryFinalize(paymentId);
        if (!decision.ReadyToPublish)
        {
            return;
        }

        if (decision.Succeeded)
        {
            await publishEndpoint.Publish(
                new PaymentCompletedEvent(
                    paymentId,
                    decision.CustomerId!,
                    decision.Amount,
                    decision.Currency!,
                    DateTime.UtcNow),
                cancellationToken);

            return;
        }

        await publishEndpoint.Publish(
            new PaymentFailedEvent(
                paymentId,
                decision.FailureReason ?? "Unknown failure.",
                DateTime.UtcNow),
            cancellationToken);
    }
}
