using RemoteCommandExecutor.Application.DTOs;

namespace RemoteCommandExecutor.Application.Services;

public interface INatsService
{
    Task PublishCommandAsync(Guid executionId, CommandRequest request, CancellationToken cancellationToken = default);
    Task SubscribeToResultsAsync(CancellationToken cancellationToken = default);
}