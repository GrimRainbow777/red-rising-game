namespace RedRising.Rules;

/// <summary>A kind of building in a city: its name, and what the people who live beside it would say about it.</summary>
public sealed record Building(string Key, string Name, string Text);

/// <summary>What stands in a city. The keys are the names of the models, without the letter of their variant.</summary>
public static class Places
{
    public static readonly Building[] All =
    [
        // The high town.
        new("citadel", "Citadel", "The House rules from here. The doors are ten meters high, so that visitors know their size before they speak."),
        new("palace", "Palace", "Four generations of one Gold family, and forty Browns who know which of them are talking to each other."),
        new("spire", "Spire", "Gold at the top, Silver in the middle, and a lift that wants to see your Sigil before it moves."),
        new("villa", "Villa", "Lemon trees, a fountain, and a practice ring where the children learn the razor."),
        new("dome", "Hall of the Whites", "The Whites bless every war here, and judge every crime. They bless the sword and speak the sentence, in the same soft voice."),
        new("colonnade", "Colonnade", "The deeds of the Conquering in white marble. The Reds who cut the stone are not in the picture."),
        new("statue", "Statue of a conqueror", "The plinth says that he brought order. It does not say to whom."),
        new("garden_terrace", "Gardens", "Violets designed them, Browns water them, and Golds are seen in them."),
        // The middle town.
        new("tower", "Tower", "Coppers below, Silvers above, and a view that is priced by the floor."),
        new("block", "Offices", "Every birth, debt and transfer in the province passes over a Copper's desk. Bring the right form."),
        new("arcade", "Arcade", "Greens mend holos on one side, Yellows mend people on the other. The queues are about the same."),
        new("market_hall", "Market", "Silk from the mines of Mars, fish from Europa, and prices from somewhere beyond Pluto."),
        new("plaza", "Forum", "Proclamations at noon, music at dusk, and Grays at every corner all day."),
        new("bridge", "Skybridge", "A shortcut for those who may use it. The badge check is at both ends."),
        new("elevated_track", "Tram line", "It runs on time. The Orange crew that keeps it running would like that to be known."),
        new("landing_pad", "Landing pad", "AirCars for the people who have never had to learn the names of the streets."),
        // The low town.
        new("tenement", "Tenement", "Three families to a floor and one window that opens. Somebody is always singing."),
        new("workshop", "Workshop", "Oranges and highReds build here what the towers order. The lamps are never turned off."),
        new("stacks", "Refinery", "Helium-3 goes in dirty and comes out worth more than the street around it."),
        new("water_tank", "Water tower", "The lower levels get their water second. They have learned to boil it."),
        new("pipes", "Pipelines", "Warm in winter. Children sleep against them until a Gray comes by."),
        new("shacks", "Shacks", "Built overnight, counted by day, and cleared before every visit from Luna."),
        new("lamp", "Street lamp", "Half of them work. The other half are said to be under review."),
        // What the player builds, and what the player raises.
        new("mine", "Mine", "ClawDrills, frysuits and a quota. The Helldiver goes first and alone, and the best of them are not yet twenty."),
        new("market", "Market", "Tariffs for the Coppers, profit for the Silvers, and a little left over for your House."),
        new("fort", "Fort", "Rail guns on the wall and a shield above the roofs. It hums when it is about to matter."),
        new("barracks", "Barracks", "Twenty years of service, and then a pension that is mostly a promise. They call the first year the easy one."),
        new("dock", "Docks", "Blues bring the ships in, Oranges patch them, and Reds carry everything else."),
        new("yard", "Shipyard", "A torchShip takes two years to build. The crew that will fly her is still at school."),
        // Under the rock.
        new("common", "The common", "The one open place in the mine. The clans dance here, and the gallows never leave."),
        new("homes", "Miners' homes", "Cut into the rock one above the other, with a steep path for the young and a pulley for the old."),
        new("webbery", "Webbery", "The women of the mine wind the silk of the spiderworms here. The gowns are danced in under an open sky, and nobody has told the women."),
        new("lift", "Gravity lift", "Everyone here has been told what is up there. None of it is true."),
    ];
    static readonly Dictionary<string, Building> byKey = All.ToDictionary(b => b.Key);
    /// <summary>The building behind a model such as "tower_c" or "tower_c_far", or null when it has no story.</summary>
    public static Building? Of(string model)
    {
        if (model.EndsWith("_far")) model = model[..^4];
        return byKey.GetValueOrDefault(model) ?? (model.Length > 2 && model[^2] == '_' ? byKey.GetValueOrDefault(model[..^2]) : null);
    }
    public static Building Of(Works w) => byKey[w switch { Works.Forts => "fort", Works.Mines => "mine", _ => "market" }];
}
