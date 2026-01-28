using RemoteCommandExecutor.Application.DTOs;

namespace RemoteCommandExecutor.Application.Services;

public interface ICommandExecutionService
{
    Task<CommandResponse> ExecuteCommandAsync(CommandRequest request, CancellationToken cancellationToken = default);
    Task<CommandResponse?> GetExecutionByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<CommandResponse>> GetAllExecutionsAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<CommandResponse>> GetExecutionsByAgentIdAsync(string agentId, CancellationToken cancellationToken = default);
}