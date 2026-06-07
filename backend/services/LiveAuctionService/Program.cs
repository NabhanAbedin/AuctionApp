using System.Text;
using LiveAuctionService.Data;
using LiveAuctionService.Hubs;
using LiveAuctionService.Jobs;
using LiveAuctionService.Repositories.Implementations;
using LiveAuctionService.Repositories.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Quartz;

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
        .WithCronSchedule("0 0 * * * ?")
    );
    
    var SendAuctionsToServicesJobKey = new JobKey("SendAuctionsToServicesJob");
    q.AddJob<SendAuctionsToServicesJob>(opts => opts.WithIdentity(SendAuctionsToServicesJobKey));
    q.AddTrigger(opts => opts
        .ForJob(SendAuctionsToServicesJobKey)
        .WithIdentity("CleanupJob-trigger")
        .WithCronSchedule("0 0 8 * * ?")
    );

});

builder.Services.AddScoped<ILiveBidRepository, LiveBidRepository>();
builder.Services.AddScoped<ImessagesRepository, MessagesRepository>();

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

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();


app.MapHub<AuctionsHub>("/auctionshub");

app.Run();

