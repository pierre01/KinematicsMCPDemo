using Microsoft.VisualStudio.TestTools.UnitTesting;
using RobotMcpClient.Services;

namespace KinematicsDemoTests.Services;

[TestClass]
public class ToolCallGuardTests
{
    [TestMethod]
    public async Task DuplicateDelivery_ReusesResultWithoutMovingAgain()
    {
        var guard = new ToolCallGuard();
        var movements = 0;
        Task<object?> MoveLeft() => Task.FromResult<object?>(++movements);

        Assert.AreEqual(1, await guard.InvokeAsync("call-1", MoveLeft));
        Assert.AreEqual(1, await guard.InvokeAsync("call-1", MoveLeft));
        Assert.AreEqual(1, movements);
    }

    [TestMethod]
    public async Task SeparateCalls_AllowIdenticalRequestedMovements()
    {
        var guard = new ToolCallGuard();
        var movements = 0;
        Task<object?> MoveLeft() => Task.FromResult<object?>(++movements);

        await guard.InvokeAsync("step-1", MoveLeft);
        await guard.InvokeAsync("step-2", MoveLeft);

        Assert.AreEqual(2, movements);
    }

    [TestMethod]
    public async Task ConcurrentDuplicateDelivery_SharesPendingInvocation()
    {
        var guard = new ToolCallGuard();
        var completion = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var movements = 0;
        Task<object?> MoveLeft()
        {
            Interlocked.Increment(ref movements);
            return completion.Task;
        }

        var calls = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => Task.Run(() => Task.FromResult(guard.InvokeAsync("call-1", MoveLeft)))));
        Assert.AreEqual(1, movements);
        completion.SetResult("reached position");
        var results = await Task.WhenAll(calls);
        Assert.IsTrue(results.All(result => Equals("reached position", result)));
    }

    [TestMethod]
    public async Task FailedCall_IsNotAutomaticallyExecutedAgain()
    {
        var guard = new ToolCallGuard();
        var attempts = 0;
        Task<object?> MoveLeft()
        {
            attempts++;
            throw new InvalidOperationException("Position uncertain after connection loss.");
        }

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => guard.InvokeAsync("call-1", MoveLeft));
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => guard.InvokeAsync("call-1", MoveLeft));
        Assert.AreEqual(1, attempts);
    }

    [TestMethod]
    public async Task NewUserRequest_AllowsAgainEvenIfProviderReusesCallId()
    {
        var guard = new ToolCallGuard();
        var movements = 0;
        Task<object?> MoveLeft() => Task.FromResult<object?>(++movements);

        await guard.InvokeAsync("call-1", MoveLeft);
        guard.Clear();
        await guard.InvokeAsync("call-1", MoveLeft);

        Assert.AreEqual(2, movements);
    }
}
