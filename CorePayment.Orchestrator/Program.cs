using CorePayment.Orchestrator.Consumers;
using CorePayment.Orchestrator.State;
using CorePayment.Shared.Contracts.Messages;
using MassTransit;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<PaymentStateStore>();

builder.Services.AddMassTransit(x =>
{
	x.SetKebabCaseEndpointNameFormatter();

	x.AddConsumer<SubmitPaymentConsumer>();
	x.AddConsumer<WalletReservationCompletedConsumer>();
	x.AddConsumer<BankDebitCompletedConsumer>();
	x.AddConsumer<GetPaymentStatusQueryConsumer>();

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

app.MapGet("/", () => Results.Ok(new { service = "CorePayment.Orchestrator", status = "running" }));

app.MapGet("/payments/{paymentId:guid}", (Guid paymentId, PaymentStateStore stateStore) =>
{
	var status = stateStore.GetStatus(paymentId)
		?? new PaymentStatusResponse(paymentId, "Unknown", "No status found.", DateTime.UtcNow);

	return Results.Ok(status);
})
.WithName("GetOrchestratorPaymentStatus")
.WithOpenApi();

app.MapHealthChecks("/health");

app.Run();
