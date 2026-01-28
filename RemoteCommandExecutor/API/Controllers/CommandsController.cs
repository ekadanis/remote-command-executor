using Microsoft.AspNetCore.Mvc;
using RemoteCommandExecutor.Application.DTOs;
using RemoteCommandExecutor.Application.Services;

namespace RemoteCommandExecutor.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CommandsController : ControllerBase
{
    private readonly ICommandExecutionService _commandService;
    private readonly ILogger<CommandsController> _logger;

    public CommandsController(
        ICommandExecutionService commandService,
        ILogger<CommandsController> logger)
    {
        _commandService = commandService;
        _logger = logger;
    }

    [HttpPost("execute")]
    public async Task<ActionResult<CommandResponse>> ExecuteCommand([FromBody] CommandRequest request)
    {
        try
        {
            var result = await _commandService.ExecuteCommandAsync(request);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing command");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CommandResponse>> GetExecution(Guid id)
    {
        var execution = await _commandService.GetExecutionByIdAsync(id);
        if (execution == null)
        {
            return NotFound();
        }
        return Ok(execution);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CommandResponse>>> GetAllExecutions()
    {
        var executions = await _commandService.GetAllExecutionsAsync();
        return Ok(executions);
    }

    [HttpGet("agent/{agentId}")]
    public async Task<ActionResult<IEnumerable<CommandResponse>>> GetExecutionsByAgent(string agentId)
    {
        var executions = await _commandService.GetExecutionsByAgentIdAsync(agentId);
        return Ok(executions);
    }
}