namespace KinematicsDemoTests.ViewModels;

/// <summary>Advances playback time explicitly, coalescing delayed timer callbacks.</summary>
internal sealed class PlaybackTestClock : TimeProvider
{
    private long timestamp;
    private TestTimer? timer;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => Interlocked.Read(ref timestamp);

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        timer = new TestTimer(this, callback, state);
        timer.Change(dueTime, period);
        return timer;
    }

    public void Advance(TimeSpan elapsed)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(elapsed.Ticks);
        timer?.Fire(Interlocked.Add(ref timestamp, elapsed.Ticks));
    }

    private sealed class TestTimer(PlaybackTestClock clock, TimerCallback callback, object? state) : ITimer
    {
        private readonly object gate = new();
        private long nextTick;
        private TimeSpan period;
        private bool disposed;

        public bool Change(TimeSpan dueTime, TimeSpan newPeriod)
        {
            lock (gate)
            {
                if (disposed) return false;
                nextTick = dueTime == Timeout.InfiniteTimeSpan ? long.MaxValue : clock.GetTimestamp() + dueTime.Ticks;
                period = newPeriod;
                return true;
            }
        }

        public void Fire(long now)
        {
            lock (gate)
            {
                if (disposed || now < nextTick) return;
                nextTick = period > TimeSpan.Zero ? now + period.Ticks : long.MaxValue;
            }

            callback(state);
        }

        public void Dispose()
        {
            lock (gate) disposed = true;
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
