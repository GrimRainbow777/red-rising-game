using Godot;
using RedRising.Rules;
namespace RedRising;
/// <summary>The questions and announcements that stop the game until they are answered.</summary>
public static class Dialogs
{
    public static void Handover(GameScreen g, int seat, Action ready) => ready();
    public static void Help(GameScreen g, bool first, Action then) => then();
    public static void Pause(GameScreen g) { }
    public static void End(GameScreen g) { }
    public static void Decide(GameScreen g, Decision d) { g.Orders.Add(new Order(OrderKind.Answer) { Decision = d.Id, Choice = Events.Of(d.Key).Options.Length - 1 }); g.NextDecision(); }
}
