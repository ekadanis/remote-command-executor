using Microsoft.EntityFrameworkCore;
using RemoteCommandExecutor.Domain.Entities;
using RemoteCommandExecutor.Domain.Repositories;
using RemoteCommandExecutor.Infrastructure.DataContext;

namespace RemoteCommandExecutor.Infrastructure.Repositories;

public class CommandExecutionRepository : ICommandExecutionRepository
{
    private readonly ApplicationDbContext _context;

    public CommandExecutionRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CommandExecution?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.CommandExecutions
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<CommandExecution>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.CommandExecutions
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<CommandExecution>> GetByAgentIdAsync(string agentId, CancellationToken cancellationToken = default)
    {
        return await _context.CommandExecutions
            .Where(e => e.AgentId == agentId)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<CommandExecution> AddAsync(CommandExecution execution, CancellationToken cancellationToken = default)
    {
        await _context.CommandExecutions.AddAsync(execution, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return execution;
    }

    public async Task UpdateAsync(CommandExecution execution, CancellationToken cancellationToken = default)
    {
        _context.CommandExecutions.Update(execution);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var execution = await GetByIdAsync(id, cancellationToken);
        if (execution != null)
        {
            _context.CommandExecutions.Remove(execution);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}