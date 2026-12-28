using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Coffee along the way, for Dottie's flask (the user, 2026-12-28: "Let's look at the scenes we have on different islands and look for places
// we can add a source of coffee for Twinsen to refil his flask with, perhaps a complimentary coffee machine in the Imperial hotel lobby, or a
// small coffee machine in each hotel room for example"). Her last note says it: "fill it at the family's coffee bar, or from any pot that's
// still warm". One on each island the story takes him to with the flask:
//   - the Imperial Hotel: the lobby's machine by the lift, the house's compliments, and one in each room upstairs (HotelProps.Coffee);
//   - Bù Yard's canteen: the cook fills it from the urn on the range (RaceTrackStory.BuTemple) -- the last before the Emerald Moon;
//   - the moon base: the man with the tea trolley, going round Dispatch (RaceTrackStory.MoonBase);
//   - the Francos' refinery: the pot on the mess room's stove (FrancoRefinery/Refinery.Rooms).
// All free, and as often as he likes: four cups each time. Those with nobody by them pour him a cup on the spot when there's no flask to
// fill -- none yet, or a full one: quicker on foot, as the cycle shop's cup makes him (CoffeeVar), no life with it.
internal static partial class RaceTrackStory
{
    // the flask in his pocket and room in it
    internal static readonly string FlaskWants = $"0 < var_game({FlaskSlot}) && {FlaskFull} > var_game({FlaskDrinks})";
    internal static string FlaskFilled => $"set_var_game({FlaskDrinks}, {FlaskFull});";

    // a pot nobody minds: Twinsen fills the flask from it, or has a cup (`fill`, `cup`: his lines' numbers); statements, `deep` in
    internal static string PotOfCoffee(int fill, int cup, int deep = 3)
    {
        var pad = new string(' ', deep * 4);
        return $"{pad}if ({FlaskWants})\n{pad}{{\n{pad}    message_obj(0, {fill});\n{pad}    {FlaskFilled}\n{pad}}}\n{pad}else\n{pad}{{\n{pad}    message_obj(0, {cup});\n{pad}    set_var_game({CoffeeVar}, 1);\n{pad}}}\n";
    }
    // someone who pours it for him: `filled` his line's number, `otherwise` what he says when there's no flask to fill (statements)
    internal static string PouredBy(int filled, string otherwise, int deep = 3)
    {
        var pad = new string(' ', deep * 4);
        return $"{pad}if ({FlaskWants})\n{pad}{{\n{pad}    message({filled});\n{pad}    {FlaskFilled}\n{pad}}}\n{pad}else\n{pad}{{\n{otherwise.TrimEnd()}\n{pad}}}\n";
    }

    // ---- the Imperial Hotel

    private enum HotelCoffeeLine { LobbyFill, LobbyCup, RoomFill, RoomCup }
    private static readonly string[][] HotelCoffeeLines =
    {
        // LobbyFill
        new[]
        {
            "Compliments of the house, says the card. One cup per guest. It doesn't say how big the cup can be!",
            "Offert par la maison, dit la carte. Une tasse par client. Elle ne dit pas de quelle taille !",
            "Mit den besten Empfehlungen des Hauses, steht auf der Karte. Eine Tasse pro Gast. Wie groß die Tasse sein darf, steht da nicht!",
            "Cortesía de la casa, dice la tarjeta. Una taza por huésped. ¡No dice de qué tamaño!",
            "Offre la casa, dice il cartoncino. Una tazza per ospite. Non dice quanto grande!",
            "Cortesia da casa, diz o cartão. Uma chávena por hóspede. Não diz de que tamanho!",
        },
        // LobbyCup
        new[]
        {
            "Compliments of the house? Don't mind if I do.",
            "Offert par la maison ? Ce n'est pas de refus.",
            "Auf Kosten des Hauses? Da sage ich nicht Nein.",
            "¿Cortesía de la casa? No voy a decir que no.",
            "Offre la casa? Non dico di no.",
            "Cortesia da casa? Não digo que não.",
        },
        // RoomFill
        new[]
        {
            "A little machine of my own! Into Dottie's flask it goes. Four cups, piping hot.",
            "Une petite machine rien que pour moi ! Et hop, dans le thermos de Dottie. Quatre tasses, bien brûlantes.",
            "Eine kleine Maschine ganz für mich! Und ab damit in Dotties Flasche. Vier Tassen, dampfend heiß.",
            "¡Una maquinita para mí solo! Directo al termo de Dottie. Cuatro tazas, bien calientes.",
            "Una macchinetta tutta per me! Dritto nel thermos di Dottie. Quattro tazze, bollenti.",
            "Uma maquininha só para mim! Direto para o termo da Dottie. Quatro chávenas, bem quentes.",
        },
        // RoomCup
        new[]
        {
            "Mmm. I could get used to hotel life.",
            "Mmm. Je pourrais m'habituer à la vie d'hôtel.",
            "Mmm. An das Hotelleben könnte ich mich gewöhnen.",
            "Mmm. Podría acostumbrarme a la vida de hotel.",
            "Mmm. Potrei abituarmi alla vita d'albergo.",
            "Mmm. Podia habituar-me à vida de hotel.",
        },
    };

    // where they stand, each with its back to a wall: the lobby's between the lift and the first of the doors in the back wall, the Classic
    // Room's in the back corner by the painting, the two suites' on the west wall towards the door, clear of the beds' zones and of the sofas
    // (the Imperial Suite's where the little chair by its lamp was: OtringalHotel)
    // (`Zone`: Action from in here -- the lobby's is within the lift's reach, the Classic Room's within its bed's zone, and theirs is the
    // press there: the lift's script looks for it, the bed's own zone is under it. Without: from CoffeeReach round)
    private const int CoffeeReach = 900, CoffeeZone = 30;
    private static readonly (int Scene, int Prop, int X, int Z, int Beta, (int X0, int X1, int Z0, int Z1)? Zone)[] HotelCoffeeAt =
    {
        (HotelScene, HotelProps.CoffeeConsole, 14850, 2048 + HotelProps.ConsoleDeep + 6, 0, (14250, 15700, 2048, 3150)),
        (OtringalHotel.Classic, HotelProps.RoomCoffee, 1110, 1024 + HotelProps.RoomCoffeeDeep + 6, 0, (512, 1950, 1024, 2150)),
        (OtringalHotel.Junior, HotelProps.RoomCoffee, 512 + HotelProps.RoomCoffeeDeep + 6, 5000, 1024, null),
        (OtringalHotel.Suite, HotelProps.RoomCoffee, 512 + HotelProps.RoomCoffeeDeep + 6, 5376, 1024, null),
    };

    private static void HotelCoffee(IslandBeatsA b)
    {
        var entity = HotelProps.Entity(b.Store.Directory);
        if (entity < 0 || HotelCoffeeAt.Any(c => !b.Store.SceneExists(c.Scene))) { b.Log.Add("the Imperial Hotel's coffee left out: no hotel, no upper floor or no bodies of its own"); return; }
        var first = GroupB.AddLines(b.GameDirectory, b.Island.IslandByte + 3, HotelCoffeeLines, b.Log, "the Imperial Hotel's coffee machines' (Twinsen's)");
        foreach (var c in HotelCoffeeAt)
            b.Edit(c.Scene, "a coffee machine at the Imperial Hotel: Action fills Dottie's flask, or a cup", model =>
            {
                var lobby = c.Prop == HotelProps.CoffeeConsole;
                var floor = lobby ? OtringalHotel.LobbyFloorY : OtringalHotel.FloorY;
                var machine = Citadel.CitadelProps.Actor(c.Prop, c.X, floor, c.Z, c.Beta);
                machine.Entity = entity;
                if (c.Zone is { } near)
                    model.Zones.Add(new SceneZoneModel { Type = 2, Num = CoffeeZone, X0 = near.X0, X1 = near.X1, Z0 = near.Z0, Z1 = near.Z1, Y0 = floor - 100, Y1 = floor + 1200, Info = new int[8] });
                int Say(HotelCoffeeLine l) => first + (int)l;
                return IslandBeatsA.Add(model, machine, $@"void comportement_0()
{{
    swif (1 == action())
    {{
        if ({(c.Zone is null ? $"{CoffeeReach} > distance(0)" : $"{CoffeeZone} == zone_obj(0)")} && {Driving} != comportement_hero())
        {{
{PotOfCoffee(Say(lobby ? HotelCoffeeLine.LobbyFill : HotelCoffeeLine.RoomFill), Say(lobby ? HotelCoffeeLine.LobbyCup : HotelCoffeeLine.RoomCup))}        }}
    }}
}}
");
            });
    }
}
