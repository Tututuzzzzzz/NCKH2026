using CorePayment.Shared.Contracts.Messages;
using MassTransit;

namespace CorePayment.WalletService.Consumers;

public sealed class ReserveWalletFundsConsumer(
    IPublishEndpoint publishEndpoint,
    ILogger<ReserveWalletFundsConsumer> logger)
    : IConsumer<ReserveWalletFundsCommand>
{
    private const decimal RejectionThreshold = 5000m;

    public async Task Consume(ConsumeContext<ReserveWalletFundsCommand> context)
    {
        var message = context.Message;

        var succeeded = message.Amount <= RejectionThreshold;
        var failureReason = succeeded
            ? null
            : $"Wallet reservation rejected because amount exceeds {RejectionThreshold}.";

        logger.LogInformation(
            "Processed wallet reservation for PaymentId {PaymentId}. Success: {Succeeded}",
            message.PaymentId,
            succeeded);

        await publishEndpoint.Publish(
            new WalletReservationCompletedEvent(
                message.PaymentId,
                succeeded,
                failureReason,
                DateTime.UtcNow),
            context.CancellationToken);
    }
}
