using CorePayment.Shared.Contracts.Messages;
using MassTransit;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();
    x.AddRequestClient<GetPaymentStatusQuery>();

    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitMq = builder.Configuration.GetSection("RabbitMq");
        var host = rabbitMq["Host"] ?? "localhost";
        var username = rabbitMq["Username"] ?? "guest";
        var password = rabbitMq["Password"] ?? "guest";

        cfg.Host(host, "/", h =>
        {
            h.Username(username);
            h.Password(password);
        });

        cfg.ConfigureEndpoints(context);
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/", () => Results.Ok(new { service = "CorePayment.ApiGateway", status = "running" }));

app.MapPost("/payments", async (
    [FromBody] SubmitPaymentRequest request,
    IPublishEndpoint publishEndpoint,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.CustomerId))
    {
        return Results.BadRequest("CustomerId is required.");
    }

    if (request.Amount <= 0)
    {
        return Results.BadRequest("Amount must be greater than zero.");
    }

    var paymentId = Guid.NewGuid();
    var command = new SubmitPaymentCommand(
        paymentId,
        request.CustomerId,
        request.Amount,
        string.IsNullOrWhiteSpace(request.Currency) ? "USD" : request.Currency.ToUpperInvariant(),
        DateTime.UtcNow);

    await publishEndpoint.Publish(command, cancellationToken);

    var response = new SubmitPaymentResponse(
        paymentId,
        "Submitted",
        "Payment request accepted. Use GET /payments/{paymentId} to track status.");

    return Results.Accepted($"/payments/{paymentId}", response);
})
.WithName("SubmitPayment")
.WithOpenApi();

app.MapGet("/payments/{paymentId:guid}", async (
    Guid paymentId,
    IRequestClient<GetPaymentStatusQuery> requestClient,
    CancellationToken cancellationToken) =>
{
    try
    {
        var response = await requestClient.GetResponse<PaymentStatusResponse>(
            new GetPaymentStatusQuery(paymentId),
            cancellationToken);

        return Results.Ok(response.Message);
    }
    catch (RequestTimeoutException)
    {
        return Results.NotFound(new
        {
            PaymentId = paymentId,
            Status = "Unknown",
            Message = "No status found for this payment yet."
        });
    }
})
.WithName("GetPaymentStatus")
.WithOpenApi();

app.MapHealthChecks("/health");

app.Run();
