using System.Text.Json.Serialization;

namespace RemoteCommandExecutor.Application.DTOs;

public record CommandRequest(
    string AgentId,
    string Command,
    string? WorkingDirectory = null
);

public record CommandResponse(
    Guid Id,
    string AgentId,
    string Command,
    string Status,
    string? Output,
    string? Error,
    int? ExitCode,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    int ExecutionTimeMs
);

public record CommandExecutionResult(
    [property: JsonPropertyName("execution_id")]
    Guid ExecutionId,

    [property: JsonPropertyName("agent_id")]
    string AgentId,

    [property: JsonPropertyName("exit_code")]
    int ExitCode,

    [property: JsonPropertyName("output")]
    string Output,

    [property: JsonPropertyName("error")]
    string Error,

    [property: JsonPropertyName("execution_time_ms")]
    int ExecutionTimeMs
);