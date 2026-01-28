using Microsoft.EntityFrameworkCore;
using RemoteCommandExecutor.Application.Services;
using RemoteCommandExecutor.Domain.Repositories;
using RemoteCommandExecutor.Infrastructure.Messaging;
using RemoteCommandExecutor.Infrastructure.DataContext;
using RemoteCommandExecutor.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// NATS Configuration
builder.Services.Configure<NatsOptions>(options =>
{
    options.Url = builder.Configuration["NATS:Url"] ?? "nats://localhost:4222";
    options.User = builder.Configuration["NATS:User"] ?? "natsuser";
    options.Password = builder.Configuration["NATS:Password"] ?? "natspass123";
});

// Repositories
builder.Services.AddScoped<ICommandExecutionRepository, CommandExecutionRepository>();

// Services
builder.Services.AddScoped<ICommandExecutionService, CommandExecutionService>();
builder.Services.AddSingleton<INatsService, NatsService>();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Run migrations
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    dbContext.Database.Migrate();
}

// Start NATS subscriber
var natsService = app.Services.GetRequiredService<INatsService>();
_ = Task.Run(async () =>
{
    try
    {
        await natsService.SubscribeToResultsAsync();
    }
    catch (Exception ex)
    {
        var logger = app.Services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Error in NATS subscriber");
    }
});

app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

app.Run();