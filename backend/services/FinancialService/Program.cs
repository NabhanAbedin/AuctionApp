using System.Text;
using FinancialService.Data;
using FinancialService.Messaging.Consumers;
using FinancialService.Services.Implementations;
using FinancialService.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:key"])
            )
        };
    });

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:5174")
            .AllowCredentials()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

builder.Services.AddDbContext<FinancialServiceContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
});

builder.Services.AddControllers();

builder.Services.AddSingleton<IConnection>(sp =>
{
    var factory = new ConnectionFactory
    {
        HostName = builder.Configuration["RabbitMQ:Host"],
        Port = int.Parse(builder.Configuration["RabbitMQ:Port"] ?? "5672"),
        UserName = builder.Configuration["RabbitMQ:Username"],
        Password = builder.Configuration["RabbitMQ:Password"]
    };

    return factory.CreateConnectionAsync().GetAwaiter().GetResult();
});

builder.Services.AddScoped<IFinancesService, FinancesService>();
builder.Services.AddHostedService<NewUserConsumer>();
builder.Services.AddHostedService<WinnersFinancesConsumer>();

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { error = "An unexpected error occurred" });
    });
});

var connection = app.Services.GetRequiredService<IConnection>();
using var setupChannel = await connection.CreateChannelAsync();


await setupChannel.ExchangeDeclareAsync(
    exchange: "winners",
    type: ExchangeType.Direct,
    durable: true,
    autoDelete: false
);

await setupChannel.QueueDeclareAsync("winners.catalog", durable: true, exclusive: false);
await setupChannel.QueueDeclareAsync("winners.finances", durable: true, exclusive: false);

await setupChannel.ExchangeDeclareAsync(
    exchange: "users",
    type: ExchangeType.Direct,
    durable: true,
    autoDelete: false
);

await setupChannel.QueueDeclareAsync("users.finances", durable: true, exclusive: false, autoDelete: false);
await setupChannel.QueueBindAsync("users.finances", "users", routingKey: "users.created.finances");

await setupChannel.CloseAsync();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FinancialServiceContext>();
    db.Database.Migrate();
}


// app.UseHttpsRedirection();
app.UseAuthentication();
app.MapControllers();

app.UseAuthorization();


app.Run();


