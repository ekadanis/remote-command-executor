using RemoteCommandExecutor.Application.DTOs;
using RemoteCommandExecutor.Domain.Entities;
using RemoteCommandExecutor.Domain.Repositories;

namespace RemoteCommandExecutor.Application.Services;

public class CommandExecutionService : ICommandExecutionService
{
    private readonly ICommandExecutionRepository _repository;
    private readonly INatsService _natsService;
    private readonly ILogger<CommandExecutionService> _logger;

    public CommandExecutionService(
        ICommandExecutionRepository repository,
        INatsService natsService,
        ILogger<CommandExecutionService> logger)
    {
        _repository = repository;
        _natsService = natsService;
        _logger = logger;
    }

    public async Task<CommandResponse> ExecuteCommandAsync(CommandRequest request, CancellationToken cancellationToken = default)
    {
        var execution = new CommandExecution
        {
            Id = Guid.NewGuid(),
            AgentId = request.AgentId,
            Command = request.Command,
            WorkingDirectory = request.WorkingDirectory,
            Status = CommandStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(execution, cancellationToken);

        _logger.LogInformation("🌈 Created command execution {ExecutionId} for agent {AgentId}",
            execution.Id, execution.AgentId);

        // Publish ke NATS
        await _natsService.PublishCommandAsync(execution.Id, request, cancellationToken);

        _logger.LogInformation("🌈 Published command {ExecutionId} to NATS", execution.Id);

        return MapToResponse(execution);
    }

    public async Task<CommandResponse?> GetExecutionByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var execution = await _repository.GetByIdAsync(id, cancellationToken);
        return execution == null ? null : MapToResponse(execution);
    }

    public async Task<IEnumerable<CommandResponse>> GetAllExecutionsAsync(CancellationToken cancellationToken = default)
    {
        var executions = await _repository.GetAllAsync(cancellationToken);
        return executions.Select(MapToResponse);
    }

    public async Task<IEnumerable<CommandResponse>> GetExecutionsByAgentIdAsync(string agentId, CancellationToken cancellationToken = default)
    {
        var executions = await _repository.GetByAgentIdAsync(agentId, cancellationToken);
        return executions.Select(MapToResponse);
    }

    private static CommandResponse MapToResponse(CommandExecution execution)
    {
        return new CommandResponse(
            execution.Id,
            execution.AgentId,
            execution.Command,
            execution.Status.ToString(),
            execution.Output,
            execution.Error,
            execution.ExitCode,
            execution.CreatedAt,
            execution.CompletedAt,
            execution.ExecutionTimeMs
        );
    }
}