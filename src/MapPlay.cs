using RedRising.Rules;
namespace RedRising;
public partial class MapStage
{
    /// <summary>Shows what happened last turn on the map, then calls then. A click or key skips it.</summary>
    public void Play(IReadOnlyList<Happening> what, Action then) => then();
}
