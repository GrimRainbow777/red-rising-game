using System.Reflection;
using System.Runtime.CompilerServices;

namespace RedRising;

/// <summary>
/// Work on other threads. The engine must not go away while any of it runs, or everything it touches is gone from under its hands.
/// So Main.Quit first shuts the door here, and then waits until nobody is left inside.
/// </summary>
public static class Behind
{
    static int inside; static readonly CancellationTokenSource end = new();
    /// <summary>Another thread is still at work. It may need frames to finish, so nobody may stand and wait for it: the game would freeze for good.</summary>
    public static bool Busy => Volatile.Read(ref inside) > 0;
    /// <summary>The game is about to end, so work in many small parts may stop after the one it is at.</summary>
    public static bool Closing => end.IsCancellationRequested;
    /// <summary>The same for work that has to be told.</summary>
    public static CancellationToken End => end.Token;
    /// <summary>The game ends. Whatever is asked for from now on never begins.</summary>
    public static void Shut() => end.Cancel();

    /// <param name="on">Who does the work, or null for the common threads.</param>
    public static Task<T> Run<T>(Func<T> work, TaskScheduler? on = null)
    {
        if (Closing) return new TaskCompletionSource<T>().Task; Interlocked.Increment(ref inside);
        return Task.Factory.StartNew(() => { try { return work(); } finally { Interlocked.Decrement(ref inside); } }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, on ?? TaskScheduler.Default);
    }
    public static Task Run(Action work) => Run(() => { work(); return true; });
    /// <summary>Does something as soon as other work has ended, well or badly.</summary>
    public static void After(Task work, Action then) { Interlocked.Increment(ref inside); work.ContinueWith(_ => { try { then(); } finally { Interlocked.Decrement(ref inside); } }); }

    static bool compiled;
    /// <summary>
    /// C# compiles every method the first time it runs. For a window that is a tenth of a second, right after the click that should open it. So a quiet thread does it for the whole game while the title page stands.
    /// Nobody waits for it, and it may be cut off at any moment.
    /// </summary>
    public static void Compile()
    {
        if (compiled) return; compiled = true; const BindingFlags own = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        new Thread(() =>
        {
            foreach (var t in new[] { typeof(Behind), typeof(RedRising.Rules.Engine) }.SelectMany(t => t.Assembly.GetTypes())) if (!t.ContainsGenericParameters && !Closing) foreach (var m in t.GetMethods(own).Cast<MethodBase>().Concat(t.GetConstructors(own)))
                if (!m.IsAbstract && !m.ContainsGenericParameters && m.GetMethodBody() != null) try { RuntimeHelpers.PrepareMethod(m.MethodHandle); } catch (Exception) { /* Then it is compiled when it is needed, as always. */ }
            // The first save makes the engine of C# look at every class of a match, which takes longer than ten turns.
            if (!Closing) try { RedRising.Rules.Save.Read(RedRising.Rules.Save.Write(RedRising.Rules.Engine.NewMatch(new() { Seats = [new(RedRising.Rules.HouseId.Augustus, true), new(RedRising.Rules.HouseId.Bellona, false)] }).S)); _ = EqualityComparer<Godot.Vector2I>.Default; } catch (Exception) { /* As above. */ }
        }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Compile" }.Start();
    }
}
