using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using NATS.Client.Core;
using RemoteCommandExecutor.Application.DTOs;
using RemoteCommandExecutor.Application.Services;
using RemoteCommandExecutor.Domain.Entities;
using RemoteCommandExecutor.Domain.Repositories;

namespace RemoteCommandExecutor.Infrastructure.Messaging;

public class NatsService : INatsService, IDisposable
{
    private readonly NatsConnection _nats;
    private readonly ILogger<NatsService> _logger;
    private readonly IServiceProvider _serviceProvider;

    public NatsService(
        IOptions<NatsOptions> options,
        ILogger<NatsService> logger,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;

        var opts = NatsOpts.Default with
        {
            Url = options.Value.Url,
            AuthOpts = NatsAuthOpts.Default with
            {
                Username = options.Value.User,
                Password = options.Value.Password
            }
        };

        _nats = new NatsConnection(opts);
    }

    public async Task PublishCommandAsync(Guid executionId, CommandRequest request, CancellationToken cancellationToken = default)
    {
        var message = new
        {
            execution_id = executionId.ToString(),
            agent_id = request.AgentId,
            command = request.Command,
            working_directory = request.WorkingDirectory ?? ""
        };

        var json = JsonSerializer.Serialize(message);
        var subject = $"command.execute.{request.AgentId}";

        await _nats.PublishAsync(subject, Encoding.UTF8.GetBytes(json), cancellationToken: cancellationToken);

        _logger.LogInformation("Published command to NATS subject: {Subject}", subject);
    }

    public async Task SubscribeToResultsAsync(CancellationToken cancellationToken = default)
    {
        var subject = "command.result.*";
        _logger.LogInformation("SUBSCRIBING TO NATS SUBJECT: {Subject}", subject);

        await foreach (var msg in _nats.SubscribeAsync<string>(subject, cancellationToken: cancellationToken))
        {
            try
            {
                _logger.LogInformation("Received result from NATS: {Subject}", msg.Subject);

                var result = JsonSerializer.Deserialize<CommandExecutionResult>(msg.Data ?? "");
                if (result != null)
                {
                    await UpdateExecutionResultAsync(result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing NATS result message");
            }
        }
    }

    private async Task UpdateExecutionResultAsync(CommandExecutionResult result)
    {
        using var scope = _serviceProvider.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ICommandExecutionRepository>();

        var execution = await repository.GetByIdAsync(result.ExecutionId);
        if (execution != null)
        {
            execution.Status = result.ExitCode == 0 ? CommandStatus.Completed : CommandStatus.Failed;
            execution.Output = result.Output;
            execution.Error = result.Error;
            execution.ExitCode = result.ExitCode;
            execution.CompletedAt = DateTime.UtcNow;
            execution.ExecutionTimeMs = result.ExecutionTimeMs;

            await repository.UpdateAsync(execution);

            _logger.LogInformation("Updated execution {ExecutionId} with result", result.ExecutionId);
        }
    }

    public void Dispose()
    {
        _nats?.DisposeAsync().AsTask().Wait();
    }
}

public class NatsOptions
{
    public string Url { get; set; } = "nats://localhost:4222";
    public string User { get; set; } = "natsuser";
    public string Password { get; set; } = "natspass123";
}