namespace RemoteCommandExecutor.Domain.Entities;

public class CommandExecution
{
    public Guid Id { get; set; }
    public string AgentId { get; set; } = string.Empty;
    public string Command { get; set; } = string.Empty;
    public string? WorkingDirectory { get; set; }
    public CommandStatus Status { get; set; }
    public string? Output { get; set; }
    public string? Error { get; set; }
    public int? ExitCode { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int ExecutionTimeMs { get; set; }
}

public enum CommandStatus
{
    Pending,
    Running,
    Completed,
    Failed,
    Timeout
}