using System.Collections.Concurrent;

namespace RobotMcpClient.Services;

/// <summary>Reuses a tool call's outcome if its ID is delivered again within one user request.</summary>
/// <remarks>This is an in-memory delivery guard, not an exactly-once guarantee across MCP/network failures.</remarks>
internal sealed class ToolCallGuard
{
    private readonly ConcurrentDictionary<string, Lazy<Task<object?>>> _calls = new(StringComparer.Ordinal);

    public Task<object?> InvokeAsync(string callId, Func<Task<object?>> invoke)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(callId);
        return _calls.GetOrAdd(callId, _ => new Lazy<Task<object?>>(
            async () => await invoke().ConfigureAwait(false),
            LazyThreadSafetyMode.ExecutionAndPublication)).Value;
    }

    // Call only between user requests, once all invocations from the previous run have finished.
    public void Clear() => _calls.Clear();
}
