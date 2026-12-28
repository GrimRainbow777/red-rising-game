using Godot;
using RedRising.Rules;
namespace RedRising;
public sealed class CircleWindow : GameWindow { public override string Title => "Inner circle"; public override string Icon => "circle"; public override void Build(Container body) { } }
public sealed class RivalsWindow : GameWindow { public override string Title => "Rival Houses"; public override string Icon => "rivals"; public override void Build(Container body) { } }
public sealed class ReformsWindow : GameWindow { public override string Title => "Reforms"; public override string Icon => "reform"; public override void Build(Container body) { } }
public sealed class NewsWindow : GameWindow { public override string Title => "News"; public override string Icon => "news"; public override void Build(Container body) { } }
