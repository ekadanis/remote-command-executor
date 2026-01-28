using RemoteCommandExecutor.Domain.Entities;

namespace RemoteCommandExecutor.Domain.Repositories;

public interface ICommandExecutionRepository
{
    Task<CommandExecution?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<CommandExecution>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<CommandExecution>> GetByAgentIdAsync(string agentId, CancellationToken cancellationToken = default);
    Task<CommandExecution> AddAsync(CommandExecution execution, CancellationToken cancellationToken = default);
    Task UpdateAsync(CommandExecution execution, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}