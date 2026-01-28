package main

import (
	"context"
	"encoding/json"
	"fmt"
	"log"
	"os"
	"os/exec"
	"os/signal"
	"syscall"
	"time"

	"github.com/nats-io/nats.go"
)

type CommandMessage struct {
	ExecutionID      string `json:"execution_id"`
	AgentID          string `json:"agent_id"`
	Command          string `json:"command"`
	WorkingDirectory string `json:"working_directory"`
}

type CommandResult struct {
	ExecutionID     string `json:"execution_id"`
	AgentID         string `json:"agent_id"`
	ExitCode        int    `json:"exit_code"`
	Output          string `json:"output"`
	Error           string `json:"error"`
	ExecutionTimeMs int64  `json:"execution_time_ms"`
}

type Agent struct {
	agentID string
	nc      *nats.Conn
}

func NewAgent(agentID string, natsURL string) (*Agent, error) {
	nc, err := nats.Connect(natsURL,
		nats.MaxReconnects(-1),
		nats.ReconnectWait(2*time.Second),
	)
	if err != nil {
		return nil, fmt.Errorf("failed to connect to NATS: %w", err)
	}

	log.Printf("Connected to NATS at %s", natsURL)
	return &Agent{
		agentID: agentID,
		nc:      nc,
	}, nil
}

func (a *Agent) Start(ctx context.Context) error {
	subject := fmt.Sprintf("command.execute.%s", a.agentID)
	
	log.Printf("Agent %s subscribing to subject: %s", a.agentID, subject)

	_, err := a.nc.Subscribe(subject, func(msg *nats.Msg) {
		a.handleCommand(msg)
	})
	if err != nil {
		return fmt.Errorf("failed to subscribe: %w", err)
	}

	log.Printf("Agent %s started and waiting for commands...", a.agentID)

	<-ctx.Done()
	return nil
}

func (a *Agent) handleCommand(msg *nats.Msg) {
	var cmd CommandMessage
	if err := json.Unmarshal(msg.Data, &cmd); err != nil {
		log.Printf("Error unmarshaling command: %v", err)
		return
	}

	log.Printf("Received command: %s (execution_id: %s)", cmd.Command, cmd.ExecutionID)

	result := a.executeCommand(cmd)
	a.publishResult(result)
}

func (a *Agent) executeCommand(cmd CommandMessage) CommandResult {
	startTime := time.Now()

	result := CommandResult{
		ExecutionID: cmd.ExecutionID,
		AgentID:     cmd.AgentID,
	}

	// Determine shell based on OS
	var execCmd *exec.Cmd
	if isWindows() {
		execCmd = exec.Command("cmd", "/C", cmd.Command)
	} else {
		execCmd = exec.Command("sh", "-c", cmd.Command)
	}

	// Set working directory if provided
	if cmd.WorkingDirectory != "" {
		execCmd.Dir = cmd.WorkingDirectory
	}

	// Execute command
	output, err := execCmd.CombinedOutput()
	executionTime := time.Since(startTime).Milliseconds()

	result.Output = string(output)
	result.ExecutionTimeMs = executionTime

	if err != nil {
		result.Error = err.Error()
		if exitErr, ok := err.(*exec.ExitError); ok {
			result.ExitCode = exitErr.ExitCode()
		} else {
			result.ExitCode = 1
		}
		log.Printf("Command failed (execution_id: %s): %v", cmd.ExecutionID, err)
	} else {
		result.ExitCode = 0
		log.Printf("Command succeeded (execution_id: %s) in %dms", cmd.ExecutionID, executionTime)
	}

	return result
}

func (a *Agent) publishResult(result CommandResult) {
	data, err := json.Marshal(result)
	if err != nil {
		log.Printf("Error marshaling result: %v", err)
		return
	}

	subject := fmt.Sprintf("command.result.%s", result.AgentID)
	if err := a.nc.Publish(subject, data); err != nil {
		log.Printf("Error publishing result: %v", err)
		return
	}

	log.Printf("Published result for execution_id: %s to subject: %s", result.ExecutionID, subject)
}

func (a *Agent) Close() {
	if a.nc != nil {
		a.nc.Close()
	}
}

func isWindows() bool {
	return os.PathSeparator == '\\' && os.PathListSeparator == ';'
}

func main() {
	natsURL := getEnv("NATS_URL", "nats://natsuser:natspass123@localhost:4222")
	agentID := getEnv("AGENT_ID", "agent-001")

	agent, err := NewAgent(agentID, natsURL)
	if err != nil {
		log.Fatalf("Failed to create agent: %v", err)
	}
	defer agent.Close()

	ctx, cancel := context.WithCancel(context.Background())
	defer cancel()

	// Handle graceful shutdown
	sigChan := make(chan os.Signal, 1)
	signal.Notify(sigChan, syscall.SIGINT, syscall.SIGTERM)

	go func() {
		<-sigChan
		log.Println("Shutting down agent...")
		cancel()
	}()

	if err := agent.Start(ctx); err != nil {
		log.Fatalf("Agent error: %v", err)
	}

	log.Println("Agent stopped")
}

func getEnv(key, defaultValue string) string {
	value := os.Getenv(key)
	if value == "" {
		return defaultValue
	}
	return value
}