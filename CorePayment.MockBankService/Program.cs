using CorePayment.MockBankService.Consumers;
using MassTransit;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();
    x.AddConsumer<ProcessBankDebitConsumer>();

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

app.MapGet("/", () => Results.Ok(new { service = "CorePayment.MockBankService", status = "running" }));

app.MapGet("/bank/rules", () => Results.Ok(new
{
    message = "MockBank rejects requests when customer id starts with bank-fail.",
    rejectPrefix = "bank-fail"
}));

app.MapHealthChecks("/health");

app.Run();
