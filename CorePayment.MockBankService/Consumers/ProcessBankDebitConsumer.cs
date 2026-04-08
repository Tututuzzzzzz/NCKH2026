using CorePayment.Shared.Contracts.Messages;
using MassTransit;

namespace CorePayment.MockBankService.Consumers;

public sealed class ProcessBankDebitConsumer(
    IPublishEndpoint publishEndpoint,
    ILogger<ProcessBankDebitConsumer> logger)
    : IConsumer<ProcessBankDebitCommand>
{
    public async Task Consume(ConsumeContext<ProcessBankDebitCommand> context)
    {
        var message = context.Message;

        var succeeded = !message.CustomerId.StartsWith("bank-fail", StringComparison.OrdinalIgnoreCase);
        var failureReason = succeeded
            ? null
            : "Mock bank rejected debit for this customer profile.";

        logger.LogInformation(
            "Processed bank debit for PaymentId {PaymentId}. Success: {Succeeded}",
            message.PaymentId,
            succeeded);

        await publishEndpoint.Publish(
            new BankDebitCompletedEvent(
                message.PaymentId,
                succeeded,
                failureReason,
                DateTime.UtcNow),
            context.CancellationToken);
    }
}
