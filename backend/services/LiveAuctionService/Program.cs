using System.Text;
using LiveAuctionService.Data;
using LiveAuctionService.Hubs;
using LiveAuctionService.Jobs;
using LiveAuctionService.Messaging.Consumers;
using LiveAuctionService.Messaging.Publishers;
using LiveAuctionService.Repositories.Implementations;
using LiveAuctionService.Repositories.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Quartz;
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
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token))
                    context.Token = token;
                return Task.CompletedTask;
            }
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

builder.Services.AddControllers();
builder.Services.AddSignalR();


builder.Services.AddDbContext<LiveAuctionServiceContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
});

builder.Services.AddHttpClient("financial", c =>
{
    c.BaseAddress = new Uri(builder.Configuration["Services:FinancialServiceUrl"]);
});

builder.Services.AddQuartz(q =>
{
    var CleanupJobKey = new JobKey("CleanupJob");
    q.AddJob<CleanupJob>(opts => opts.WithIdentity(CleanupJobKey));
    q.AddTrigger(opts => opts
        .ForJob(CleanupJobKey)
        .WithIdentity("CleanupJob-trigger")
        .WithCronSchedule("0/30 * * * * ?")
    );
    
    var SendAuctionsToServicesJobKey = new JobKey("SendAuctionsToServicesJob");
    q.AddJob<SendAuctionsToServicesJob>(opts => opts.WithIdentity(SendAuctionsToServicesJobKey));
    q.AddTrigger(opts => opts
        .ForJob(SendAuctionsToServicesJobKey)
        .WithIdentity("sendAuctionsToServicesJob-trigger")
        .WithCronSchedule("0/15 * * * * ?")
    );

});

builder.Services.AddQuartzHostedService(opts => opts.WaitForJobsToComplete = true);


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

builder.Services.AddScoped<ILiveBidRepository, LiveBidRepository>();
builder.Services.AddScoped<ImessagesRepository, MessagesRepository>();
builder.Services.AddScoped<IWinnersEventPublisher, WinnersEventPublisher>();
builder.Services.AddHostedService<NewItemConsumer>();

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

await setupChannel.QueueBindAsync("winners.catalog", "winners", routingKey: "winners.update.catalog");
await setupChannel.QueueBindAsync("winners.finances", "winners", routingKey: "winners.update.finances");

await setupChannel.ExchangeDeclareAsync(
    exchange: "catalog-items",
    type: ExchangeType.Direct,
    durable: true,
    autoDelete: false
);

await setupChannel.QueueDeclareAsync("catalog-items.live-auctions", durable: true, exclusive: false);
await setupChannel.QueueBindAsync("catalog-items.live-auctions", "catalog-items", routingKey: "catalog-items.insert");

await setupChannel.CloseAsync();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LiveAuctionServiceContext>();
    db.Database.Migrate();
}

// app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();


app.MapHub<AuctionsHub>("/auctionshub");

app.Run();

