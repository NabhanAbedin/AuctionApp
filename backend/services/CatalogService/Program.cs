using System.Text;
using System.Text.Json.Serialization;
using CatalogService.Data;
using CatalogService.Messaging.Consumers;
using CatalogService.Messaging.Publishers;
using CatalogService.Services.Implementations;
using CatalogService.Services.Interfaces;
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
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:key"])
            )
        };
    });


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

builder.Services.AddDbContext<CatalogServiceContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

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


builder.Services.AddScoped<ICatalogService, CatalogsService>();
builder.Services.AddScoped<INewCatalogEventPublisher, NewCatalogEventPublisher>();
builder.Services.AddHostedService<WinnersAuctionConsumer>();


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
    exchange: "catalog-items",
    type: ExchangeType.Direct,
    durable: true,
    autoDelete: false
);

await setupChannel.QueueDeclareAsync("catalog-items.live-auctions", durable: true, exclusive: false);
await setupChannel.QueueBindAsync("catalog-items.live-auctions", "catalog-items", routingKey: "catalog-items.insert");

await setupChannel.ExchangeDeclareAsync(
    exchange: "winners",
    type: ExchangeType.Direct,
    durable: true,
    autoDelete: false
);

await setupChannel.QueueDeclareAsync("winners.catalog", durable: true, exclusive: false);
await setupChannel.QueueBindAsync("winners.catalog", "winners", routingKey: "winners.catalog");

await setupChannel.CloseAsync();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CatalogServiceContext>();
    db.Database.Migrate();
}


// app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

