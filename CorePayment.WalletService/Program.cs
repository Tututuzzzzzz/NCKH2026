using CorePayment.Shared.Contracts.Messages;
using CorePayment.WalletService.Consumers;
using MassTransit;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();
    x.AddConsumer<ReserveWalletFundsConsumer>();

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

app.MapGet("/", () => Results.Ok(new { service = "CorePayment.WalletService", status = "running" }));

app.MapGet("/wallet/rules", () => Results.Ok(new
{
    message = "Wallet rejects reservations above configured threshold.",
    rejectAboveAmount = 5000
}));

app.MapHealthChecks("/health");

app.Run();
