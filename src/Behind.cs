namespace RedRising;

/// <summary>
/// Work on other threads. The engine must not go away while any of it runs, or everything it touches is gone from under its hands.
/// So Main.Quit first shuts the door here, and then waits until nobody is left inside.
/// </summary>
public static class Behind
{
    static int inside; static volatile bool shut;
    /// <summary>Another thread is still at work. It may need frames to finish, so nobody may stand and wait for it: the game would freeze for good.</summary>
    public static bool Busy => Volatile.Read(ref inside) > 0;
    /// <summary>The game ends. Whatever is asked for from now on never begins.</summary>
    public static void Shut() => shut = true;

    public static Task<T> Run<T>(Func<T> work)
    {
        if (shut) return new TaskCompletionSource<T>().Task; Interlocked.Increment(ref inside);
        return Task.Run(() => { try { return work(); } finally { Interlocked.Decrement(ref inside); } });
    }
    public static Task Run(Action work) => Run(() => { work(); return true; });
    /// <summary>Does something as soon as other work has ended, well or badly.</summary>
    public static void After(Task work, Action then) { Interlocked.Increment(ref inside); work.ContinueWith(_ => { try { then(); } finally { Interlocked.Decrement(ref inside); } }); }
}
