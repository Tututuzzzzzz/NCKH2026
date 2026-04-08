using CorePayment.Orchestrator.State;
using CorePayment.Shared.Contracts.Messages;
using MassTransit;

namespace CorePayment.Orchestrator.Consumers;

public sealed class SubmitPaymentConsumer(
    PaymentStateStore stateStore,
    IPublishEndpoint publishEndpoint,
    ILogger<SubmitPaymentConsumer> logger)
    : IConsumer<SubmitPaymentCommand>
{
    public async Task Consume(ConsumeContext<SubmitPaymentCommand> context)
    {
        var message = context.Message;
        stateStore.MarkSubmitted(message);

        logger.LogInformation("Received SubmitPaymentCommand for PaymentId {PaymentId}", message.PaymentId);

        await publishEndpoint.Publish(
            new ReserveWalletFundsCommand(
                message.PaymentId,
                message.CustomerId,
                message.Amount,
                message.Currency,
                message.RequestedAtUtc),
            context.CancellationToken);

        await publishEndpoint.Publish(
            new ProcessBankDebitCommand(
                message.PaymentId,
                message.CustomerId,
                message.Amount,
                message.Currency,
                message.RequestedAtUtc),
            context.CancellationToken);
    }
}
