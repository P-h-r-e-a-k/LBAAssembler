using LBAAssembler.LbaScript;
using LBAAssembler.Scenes;
using LBAAssembler.Terrain.Moon;
using People = LBAAssembler.Terrain.Moon.MoonPeople;
using Things = LBAAssembler.Terrain.Moon.MoonBaseProps;

namespace LBAAssembler.Terrain;

// The people inside the Emerald Moon's base (the user, 2026-12-28, of the plan "make the moon more alive": "Let's make all of the moon
// changes. Go with all of your suggestions for it"): twenty-one of them in seven rooms, each at a piece of work that tells how HAL is.
// While he is ill (Q_HAL below HalMended) everything he did for them is done by hand -- the airlock pumped, the suits' seals listened to,
// the stew cold, messages carried at a run; once he is mended it runs again and they have time; after the race they talk of nothing else.
//   - 53, the way in: the keeper at the hand pump. 167: the suit fitter. 168: the courier the door won't let out.
//   - 13, the hall and the mess: the cook, two at cards at the mess's real table, someone asleep in a real bunk, the messenger on his way
//     from one end of the hall to the other, the suit tailor, the laundry hand between his tub and his line.
//   - 23, by HAL's stairs: his two acolytes and their shrine, the cable layer rolling his drum down the passage, the storeman, the porter.
//   - 54: the night porter by the cell, the cleaner.
//   - 31, Dispatch, in the diamond building: the dispatcher at HAL's three buttons, the Franco waiting for his flight home, the Cup's case
//     and its hostess, the tea trolley, and over the buttons the flight board, in the game's language (FlightBoard, LANGUAGE_VAR).
// Someone who walks stops for Twinsen when he comes near and goes on when he has gone, so that nobody is ever walked into or stands in a
// doorway; whoever has nothing in his arms turns to him. One press of Action is one answer: he whom Twinsen squarely faces, or, with none
// of them straight before him, the first within EveryoneTalks' wider angle a frame later (MoonTurn). Nobody is armed, nobody is Zoe or Baldino.
internal static partial class RaceTrackStory
{
    private const int MoonWayIn = 53, MoonFitting = 167, MoonPadDoor = 168, MoonPassage = 23, MoonCells = 54, MoonDispatch = 31;
    // (a variable none of the seven scenes' scripts uses; a walker's track: labels under MoonAtWork he is on his way, and stops for Twinsen)
    private const int MoonTurn = 66, MoonAtWork = 50;
    // (MoonTurn: 0 the press is anyone's, 1 it has had its answer, 2 none squarely faced answered it, so the first within AnswerFacing may. The two
    // at the cards, and the acolytes, stand so near each other that the first of the two had every answer)
    private const int MoonAsked = 1, MoonWider = 2, MoonSquare = 230;
    private const int Ill = 0, Mended = 1, Won = 2;

    // what one of them does in one of the story's three states: the body he wears, his animation, what he says; the track's label he starts
    // at (0: he stays where he is), and the one he stops at for Twinsen
    private sealed record MoonAct(int Body, int Anim, MoonBaseLine Line, int Track = 0, int Held = 0);

    private static string MoonState(int state) => state switch { Ill => $"{HalMended} > var_game({QHal})", Mended => $"{HalMended} <= var_game({QHal}) && {HalWon} > var_game({QHal})", _ => $"{HalWon} <= var_game({QHal})" };

    // one of the seven rooms, being peopled
    private sealed class MoonRoom(IslandBeatsA b, SceneModel model, Func<MoonBaseLine, int> say)
    {
        public readonly BuStage Stage = new(b, model);
        private bool lastIn;
        private const int Floor = 512;
        private static int At(double cell) => (int)Math.Round(cell * 512);
        private SceneActorModel Actor(int generic, double x, int y, double z, int beta, bool stops, uint flags)
        {
            var a = Citadel.CitadelProps.Actor(generic, At(x), y, At(z), beta);
            a.Entity = Things.Entity(b.GameDirectory); a.Move = 3; a.HitForce = 0; a.Flags = flags;
            if (!stops) a.Armor = WalkOverArmour;
            return a;
        }

        public int Point(double x, double z) => Stage.Pt(At(x), Floor, At(z));
        // a point walked up to and stopped at: goto_point is done half a cell and more (500) short of its point, so the point goes as far past the
        // place, on the way he comes from (fromX, fromZ)
        public int Stop(double fromX, double fromZ, double x, double z)
        {
            double dx = x - fromX, dz = z - fromZ, d = Math.Max(0.01, Math.Sqrt(dx * dx + dz * dz)), past = 492.0 / 512;
            return Point(x + dx / d * past, z + dz / d * past);
        }

        // Someone, at (x, z) facing `beta`; `like`: the game's entity whose voice's colour he speaks in; `acts`: ill, mended, won. `reach`: how
        // near Twinsen asks him from, facing him unless `alone`. `hold`: how near Twinsen stops a walker. `shadow`: not for someone sitting, nor
        // with a load on wheels. `last`: the last of the room's (his life runs after theirs), who opens a press no one has answered to the wider angle.
        // `onMended`: what is done as HAL is mended while Twinsen is in the room (his next act's body, animation and track, if null).
        // `post`: the Moon post's parcel for him (its bit) and what he says as he takes it (RaceTrackStory.MoonPost).
        // `pours`: what he says as he fills Dottie's flask with coffee, while there is room in it (RaceTrackStory.CoffeeStops).
        public int Someone(string name, int like, double x, double z, int beta, MoonAct[] acts, string? track = null, int reach = 1500, bool alone = false, int hold = 0, bool stops = true, bool shadow = true,
            int y = Floor, string? onMended = null, bool last = false, (int Bit, MoonBaseLine Line)? post = null, MoonBaseLine? pours = null)
        {
            var a = Actor(acts[0].Body, x, y, z, beta, stops, shadow ? 0u : 0x1000u);
            var (own, _) = (a.Entity, a.Entity = like); a.CoulObj = 0;
            GiveVoice(a, b.Store);
            a.Entity = own;
            string Put(MoonAct act) => $"            body({act.Body});\n            anim({act.Anim});\n" + (act.Track > 0 ? $"            set_track(label_{act.Track});\n" : "");
            var life = $@"void comportement_0()
{{
    if (4 <= chapter())
    {{
        if ({HalMended} > var_game({QHal}))
        {{
{Put(acts[Ill])}            set_comportement(comportement_1);
        }}
        else if ({HalWon} > var_game({QHal}))
        {{
{Put(acts[Mended])}            set_comportement(comportement_2);
        }}
        else
        {{
{Put(acts[Won])}            set_comportement(comportement_3);
        }}
    }}
    else
    {{
        invisible(1);
        suicide();
    }}
}}
";
            if (lastIn) throw new InvalidOperationException($"the moon base's {name} comes after the last of the room");
            lastIn = last;
            string Ask(string when, MoonAct act) => $@"        if ({when})
        {{
            set_var_cube({MoonTurn}, {MoonAsked});
            {(post is { } p ? PostOr(p.Bit, say(p.Line), $"message({say(act.Line)});") : pours is { } flask ? PouredBy(say(flask), $"                message({say(act.Line)});").Trim() : $"message({say(act.Line)});")}
        }}
";
            string Answers(MoonAct act) => $@"    if (0 == action() && {MoonWider} != var_cube({MoonTurn}))
    {{
        set_var_cube({MoonTurn}, 0);
    }}
    if ({reach} > distance(0) && {Driving} != comportement_hero())
    {{
{Ask($"1 == action() && 0 == var_cube({MoonTurn})" + (alone ? "" : $" && {MoonSquare} > angle_obj(0)"), act)}{(alone ? "" : Ask($"{MoonWider} == var_cube({MoonTurn}) && {AnswerFacing} > angle_obj(0)", act))}    }}
" + (last ? $@"    if ({MoonWider} == var_cube({MoonTurn}))
    {{
        set_var_cube({MoonTurn}, {MoonAsked});
    }}
    else if (0 == var_cube({MoonTurn}) && 1 == action())
    {{
        set_var_cube({MoonTurn}, {MoonWider});
    }}
" : "");
            // HAL mended with Twinsen looking on (the mechanics are up his stairs): the ill state's behaviours, walking or held, go on to the mended's
            var same = acts[Ill].Body == acts[Mended].Body && acts[Ill].Anim == acts[Mended].Anim && acts[Ill].Track == acts[Mended].Track && acts[Ill].Held == acts[Mended].Held;
            string Next(bool held) => $"    if ({HalMended} <= var_game({QHal}))\n    {{\n" + (same ? "" : onMended ?? Put(acts[Mended])) + $"        set_comportement(comportement_{(same && held ? 5 : 2)});\n    }}\n";
            for (var i = 0; i < 3; i++)
                life += $"\nvoid comportement_{i + 1}()\n{{\n{(i == Ill ? Next(false) : "")}{Answers(acts[i])}" + (hold > 0 && acts[i].Held > 0 ? $@"    if (1 <= l_track() && {MoonAtWork} > l_track() && {hold} > distance(0))
    {{
        stop_l_track();
        set_track(label_{acts[i].Held});
        set_comportement(comportement_{i + 4});
    }}
" : "") + "}\n";
            // (held up by Twinsen: on his way again from where his track had got to, once he has gone)
            if (hold > 0)
                for (var i = 0; i < 3; i++)
                    life += $"\nvoid comportement_{i + 4}()\n{{\n{(i == Ill ? Next(true) : "")}{Answers(acts[i])}    if ({hold + 250} < distance(0))\n    {{\n        restore_l_track();\n        set_comportement(comportement_{i + 1});\n    }}\n}}\n";
            return Stage.Add(a, life, track is null ? null : "label(0);\nstop();\n\n" + track, name);
        }

        // A thing they work at, there from one state to another (all three, unless said); `solid`: walked round. Its animation of its own started.
        public int Thing(int generic, double x, double z, int beta = 0, bool solid = true, int from = Ill, int to = Won, int y = Floor, bool moves = false)
        {
            var start = moves ? $"        anim({Things.Anim(generic)});\n" : "";
            var past = to == Won ? "" : $"    if ({(to == Ill ? HalMended : HalWon)} <= var_game({QHal}))\n    {{\n        invisible(1);\n        suicide();\n    }}\n";
            var life = $@"void comportement_0()
{{
    if (4 > chapter())
    {{
        invisible(1);
        suicide();
    }}
{past}    if ({(from == Ill ? "4 <= chapter()" : $"{(from == Mended ? HalMended : HalWon)} <= var_game({QHal})")})
    {{
        invisible(0);
{start}        set_comportement(comportement_1);
    }}
    else
    {{
        invisible(1);
    }}
}}

void comportement_1()
{{
{past}}}
";
            return Stage.Add(Actor(generic, x, y, z, beta, solid, 0x1000), life);
        }

        // The Moon post: all four parcels waiting to be taken; one by whoever it was for, once he has it (`y`: on something, a counter)
        public void Post(int generic, double x, double z, int beta, int bit = 0, int y = Floor) => Stage.Add(PostParcel(b, generic, At(x), y, At(z), beta), bit == 0 ? PostWaits() : PostStands(PostGiven(bit)));

        // Dispatch's flight board: the state's words in the language the game is in (the engine's LANGUAGE_VAR, so that the options' choice changes it there and then)
        public void Board(double x, int y, double z)
        {
            string In(int state) => string.Concat(Enumerable.Range(0, FlightBoard.Languages).Select(l => $"        if ({l} == var_game({FlightBoard.LanguageVar}))\n        {{\n            body({FlightBoard.Body(state, l)});\n        }}\n"));
            Stage.Add(Actor(FlightBoard.Body(Ill, 0), x, y, z, 0, false, 0x1000), $@"void comportement_0()
{{
    if ({HalMended} > var_game({QHal}))
    {{
        anim({FlightBoard.Blink});
        set_comportement(comportement_1);
    }}
    else if ({HalWon} > var_game({QHal}))
    {{
        anim({FlightBoard.Blink});
        set_comportement(comportement_2);
    }}
    else
    {{
        anim({FlightBoard.BlinkFast});
        set_comportement(comportement_3);
    }}
}}
" + string.Concat(Enumerable.Range(0, 3).Select(i => $"\nvoid comportement_{i + 1}()\n{{\n    if (0 <= var_game({QHal}))\n    {{\n{In(i)}    }}\n}}\n")));
        }
    }

    // a walker's track, piece by piece: on his way to a point; at work there
    private static string MoonGo(int label, int anim, params int[] points) => $"label({label});\nanim({anim});\n" + string.Concat(points.Select((p, i) => i == 0 ? $"goto_point({p});\n" : $"\nlabel({label + i});\nanim({anim});\ngoto_point({p});\n")) + "\n";
    private static string MoonDo(int label, params string[] steps) => $"label({label});\n{string.Join("\n", steps)}\n\n";
    // stopped for Twinsen: turned to him, or (behind something on wheels) standing as he is
    private static string MoonHeld(int label, int anim, bool turns) => $"label({label});\nanim({anim});\n{(turns ? "face_twinsen(-1);\n" : "")}stop();\n\n";

    private static void MoonBasePeople(IslandBeatsA b)
    {
        if (MoonBaseLines.Length != Enum.GetValues<MoonBaseLine>().Length) throw new InvalidOperationException("the moon base's lines and their names don't match");
        var rooms = new[] { MoonWayIn, MoonFitting, MoonPadDoor, MoonHall, MoonPassage, MoonCells, MoonDispatch };
        if (rooms.FirstOrDefault(s => !b.Store.SceneExists(s), -1) is >= 0 and var none) { b.Log.Add($"the moon base's people left out: no scene {none}"); return; }
        if (Things.Entity(b.GameDirectory) < 0) { b.Log.AddRange(Things.Log); b.Log.Add("the moon base's people left out"); return; }
        b.Log.AddRange(Things.Log);
        var first = GroupB.AddLines(b.GameDirectory, RaceTrackIsland.Emerald.IslandByte + 3, MoonBaseLines, b.Log, "the moon base's people's");
        void Room(int scene, string what, Action<MoonRoom> fill, Func<SceneModel, Action<SceneScripts>>? also = null) => b.Edit(scene, what, model =>
        {
            var more = also?.Invoke(model);
            var room = new MoonRoom(b, model, l => first + (int)l);
            fill(room);
            var done = room.Stage.Done();
            return scripts => { done(scripts); more?.Invoke(scripts); };
        });
        Room(MoonWayIn, "the way in's keeper at his hand pump", MoonWayInPeople);
        Room(MoonFitting, "the suit fitter and a suit on its stand", MoonFittingPeople);
        Room(MoonPadDoor, "the courier at the pad's door", MoonPadDoorPeople);
        Room(MoonHall, "the hall and the mess: the cook, two at cards, a sleeper, the messenger, the tailor, the laundry", MoonHallPeople, MoonHallAlso);
        Room(MoonPassage, "by HAL's stairs: his acolytes, the cable layer, the storeman, the porter", MoonPassagePeople);
        Room(MoonCells, "the cells' night porter, and the cleaner", MoonCellsPeople);
        Room(MoonDispatch, "Dispatch: the dispatcher, the Franco going home, the Cup's case, the tea trolley, the flight board", MoonDispatchPeople);
        MoonPostItem(b);
        MoonPostman(b, l => first + (int)l);
    }
    // (the game's entities they speak like: a grey Franco, a dissident, an Esmer, the saucer's hostess)
    private const int LikeFranco = 56, LikeDissident = 57, LikeEsmer = 266, LikeHostess = 98;
    private const int FaceSouth = 0, FaceEast = 1024, FaceNorth = 2048, FaceWest = 3072;

    // The hall's three of the crew (RaceTrackStory.MoonCrew) answered whichever way Twinsen faced: with the messenger passing the quartermaster's
    // counter, and turning by the worker at the pipes, one press had two answers. They take their turn with the others, faced.
    //
    // And the game's alarm there: Twinsen in the hall's south end (his scenario zone 0, where the laundry is) woke two guards with spikes of the
    // dead -- given life and sent in by his own script, after their own had taken them out of the story. Not in the story.
    private static Action<SceneScripts> MoonHallAlso(SceneModel model)
    {
        var crew = Crew.Where(c => c.Scene == MoonHall).Select(c => model.Actors.FindIndex(a => a.Entity == c.Look.Entity && a.X == c.X && a.Z == c.Z)).Where(i => i >= 0).ToList();
        return scripts =>
        {
            const string alarm = "if (1 > life_point_obj(13) && 1 > life_point_obj(14))";
            var twinsen = scripts.GetText(0, ScriptKind.Life);
            if (!twinsen.Contains(alarm)) throw new NotTheGames("the moon hall's alarm isn't the game's");
            scripts.SetText(0, ScriptKind.Life, twinsen.Replace(alarm, alarm.Replace("if (", "if (127 <= chapter() && ")));
            const string pressed = "swif (1 == action())", asked = "if (1500 > distance(0) && ";
            foreach (var who in crew)
            {
                var life = scripts.GetText(who, ScriptKind.Life);
                var at = life.IndexOf(asked, StringComparison.Ordinal);
                var open = at < 0 ? -1 : life.IndexOf('{', at);
                if (open < 0 || !life.Contains(pressed)) throw new NotTheGames($"the moon crew's actor {who} doesn't answer as one of them does");
                life = life[..(open + 1)] + $"\n            set_var_cube({MoonTurn}, {MoonAsked});" + life[(open + 1)..];
                scripts.SetText(who, ScriptKind.Life, life.Replace(pressed, $"if (1 == action() || {MoonWider} == var_cube({MoonTurn}))")
                    .Replace(asked, $"{asked}{MoonAsked} != var_cube({MoonTurn}) && {AnswerFacing} > angle_obj(0) && ({MoonWider} == var_cube({MoonTurn}) || {MoonSquare} > angle_obj(0)) && "));
            }
        };
    }

    // ---- 53, inside the diamond's first door: the pump that HAL's door has to be opened with
    private static void MoonWayInPeople(MoonRoom r)
    {
        r.Someone("keeper", LikeFranco, 3.2, 31.2, FaceEast, new MoonAct[]
        {
            new(People.Keeper, People.Anim(People.Keeper, 0), MoonBaseLine.KeeperHand),
            new(People.Keeper, People.Anim(People.Keeper, 1), MoonBaseLine.KeeperLater),
            new(People.Keeper, People.Anim(People.Keeper, 1), MoonBaseLine.KeeperLater),
        }, alone: true);
    }

    // ---- 167: a suit on its stand, and an ear to its seals
    private static void MoonFittingPeople(MoonRoom r)
    {
        r.Thing(Things.SuitStand, 56.2 + People.SuitAt / 512.0, 4, FaceSouth);
        r.Someone("fitter", LikeFranco, 56.2, 4, FaceEast, new MoonAct[]
        {
            new(People.Fitter, People.Anim(People.Fitter, 0), MoonBaseLine.FitterHand),
            new(People.Fitter, People.Anim(People.Fitter, 1), MoonBaseLine.FitterLater),
            new(People.Fitter, People.Anim(People.Fitter, 1), MoonBaseLine.FitterLater),
        }, alone: true);
    }

    // ---- 168: the parcel, and the door to the pad that won't cycle for it
    private static void MoonPadDoorPeople(MoonRoom r)
    {
        r.Someone("courier", LikeEsmer, 58.2, 33.6, 500, new MoonAct[]
        {
            new(People.Courier, People.Anim(People.Courier, 0), MoonBaseLine.CourierHand),
            new(People.CourierBack, People.Anim(People.Courier, 0), MoonBaseLine.CourierLater),
            new(People.CourierBack, People.Anim(People.Courier, 0), MoonBaseLine.CourierLater),
        }, alone: true);
        r.Thing(Things.SpareHelmets, 56.7, 32.7, 300, to: Ill);
    }

    // ---- 13: the hall, the mess and the bunks
    private static void MoonHallPeople(MoonRoom r)
    {
        // the cook, his cooker before him with HAL's eye on its other side
        double cookX = 24.5, cookZ = 3.9, cookerZ = cookZ + People.CookerAt / 512.0;
        r.Thing(Things.CookerCold, cookX, cookerZ, to: Ill);
        r.Thing(Things.CookerHot, cookX, cookerZ, from: Mended, moves: true);
        r.Someone("cook", LikeFranco, cookX, cookZ, FaceSouth, new MoonAct[]
        {
            new(People.Cook, People.Anim(People.Cook, 0), MoonBaseLine.CookHand),
            new(People.Cook, People.Anim(People.Cook, 1), MoonBaseLine.CookAwake),
            new(People.Cook, People.Anim(People.Cook, 1), MoonBaseLine.CookWon),
        }, reach: 1900);

        // the card players, on the stools of the mess's own table (the bricks'), north of it and west of it; the cards on it
        r.Thing(Things.Cards, 12.5, 36.5, solid: false, to: Mended, y: 1280);
        r.Thing(Things.CardsWon, 12.5, 36.5, solid: false, from: Won, y: 1280);
        r.Someone("player", LikeFranco, 12.5, 35.1, FaceSouth, new MoonAct[]
        {
            new(People.PlayerNorth, People.Anim(People.PlayerNorth, 0), MoonBaseLine.PlayerHand),
            new(People.PlayerNorth, People.Anim(People.PlayerNorth, 0), MoonBaseLine.PlayerAwake),
            new(People.PlayerNorth, People.Anim(People.PlayerNorth, 1), MoonBaseLine.PlayerWon),
        }, reach: 1900, shadow: false);
        r.Someone("other player", LikeDissident, 11.1, 36.5, FaceEast, new MoonAct[]
        {
            new(People.PlayerWest, People.Anim(People.PlayerWest, 0), MoonBaseLine.OtherHand),
            new(People.PlayerWest, People.Anim(People.PlayerWest, 0), MoonBaseLine.OtherAwake),
            new(People.PlayerWest, People.Anim(People.PlayerWest, 1), MoonBaseLine.OtherWon),
        }, reach: 1900, shadow: false);

        // someone asleep in the lower bunk
        r.Someone("sleeper", LikeFranco, 4.3, 28.04, FaceSouth, new MoonAct[]
        {
            new(Things.Sleeper, Things.Anim(Things.Sleeper), MoonBaseLine.Sleeper), new(Things.Sleeper, Things.Anim(Things.Sleeper), MoonBaseLine.Sleeper), new(Things.Sleeper, Things.Anim(Things.Sleeper), MoonBaseLine.Sleeper),
        }, reach: 1700, stops: false, shadow: false);

        // the messenger, the length of the hall and back: at a run while HAL's tubes are dead, strolling once they aren't
        int east = r.Stop(8, 7.4, 44, 7.4), west = r.Stop(44, 7.4, 8.2, 7.4);
        int Msg(int a) => People.Anim(People.Messenger, a);
        r.Someone("messenger", LikeDissident, 12, 7.4, FaceEast, new MoonAct[]
        {
            new(People.Messenger, Msg(1), MoonBaseLine.MessengerHand, 1, 90),
            new(People.Messenger, Msg(2), MoonBaseLine.MessengerAwake, 11, 91),
            new(People.Messenger, Msg(2), MoonBaseLine.MessengerWon, 11, 91),
        }, MoonGo(1, Msg(1), east) + MoonDo(50, $"anim({Msg(0)});", "wait_nb_second(3);") + MoonGo(2, Msg(1), west) + MoonDo(51, $"anim({Msg(0)});", "wait_nb_second(3);", "goto(label_1);")
         + MoonGo(11, Msg(2), east) + MoonDo(60, $"anim({Msg(3)});", "wait_nb_second(7);") + MoonGo(12, Msg(2), west) + MoonDo(61, $"anim({Msg(3)});", "wait_nb_second(7);", "goto(label_11);")
         + MoonHeld(90, Msg(0), true) + MoonHeld(91, Msg(3), true), hold: 760, stops: false);

        // the suit tailor
        r.Someone("tailor", LikeFranco, 9.3, 29.8, 500, new MoonAct[]
        {
            new(People.Tailor, People.Anim(People.Tailor, 0), MoonBaseLine.TailorBefore),
            new(People.Tailor, People.Anim(People.Tailor, 0), MoonBaseLine.TailorBefore),
            new(People.TailorHelmet, People.Anim(People.TailorHelmet, 0), MoonBaseLine.TailorWon),
        }, shadow: false);

        // the laundry hand: a tubful scrubbed, the basket carried over to the line, that pegged out, and back (the tub clear of the bunks' end:
        // the game's clover box is round the corner of them, by the crates; and
        // the line short of the crate at the end of the wall, where Action is a rummage in it and no one's to answer)
        double walkZ = 41.35, tubX = 8, lineX = 12.7;
        r.Thing(Things.WashTub, tubX, walkZ + 380 / 512.0);
        r.Thing(Things.WashLine, lineX, 40.6, to: Mended, moves: true);
        r.Thing(Things.WashLineGloves, lineX, 40.6, from: Won, moves: true);
        r.Thing(Things.GlovesFloor, 9.6, 39.2, solid: false, from: Won);
        int Wash(int a) => People.Anim(People.Laundry, a);
        int toLine = r.Stop(tubX, walkZ, lineX, walkZ), toTub = r.Stop(lineX, walkZ, tubX, walkZ);
        r.Someone("laundry", LikeFranco, tubX, walkZ, FaceSouth, new MoonAct[]
        {
            new(People.Laundry, Wash(2), MoonBaseLine.LaundryBefore, 51, 90),
            new(People.Laundry, Wash(2), MoonBaseLine.LaundryBefore, 51, 90),
            new(People.LaundryGloves, Wash(2), MoonBaseLine.LaundryWon, 51, 90),
        }, MoonGo(1, Wash(1), toLine) + MoonDo(50, $"anim({Wash(0)});", $"angle({FaceNorth});", $"anim({Wash(3)});", "wait_nb_anim(2);", $"anim({Wash(0)});", $"angle({FaceWest});") + MoonGo(2, Wash(1), toTub)
         + MoonDo(51, $"anim({Wash(0)});", $"angle({FaceSouth});", $"anim({Wash(2)});", "wait_nb_anim(2);", $"anim({Wash(0)});", $"angle({FaceEast});", "goto(label_1);") + MoonHeld(90, Wash(0), true), hold: 700, last: true);
        // the Moon post, on the quartermaster's counter, before him (its top three bricks up)
        r.Post(Things.PostAll, 35.1, 5.9, 300, y: 1280);
    }

    // ---- 23: the passage under HAL's room
    private static void MoonPassagePeople(MoonRoom r)
    {
        // his acolytes, by the foot of his stairs, clear of the way up: a crate with a candle and a fuse on it, put out once he is well again
        r.Thing(Things.Shrine, 43.4, 26.2, to: Ill, moves: true);
        r.Thing(Things.ShrineQuiet, 43.4, 26.2, from: Mended);
        r.Someone("acolyte", LikeFranco, 42.05, 26.2, FaceEast, new MoonAct[]
        {
            new(People.Acolyte, People.Anim(People.Acolyte, 0), MoonBaseLine.AcolyteHand),
            new(People.Acolyte, People.Anim(People.Acolyte, 1), MoonBaseLine.AcolyteAwake),
            new(People.Acolyte, People.Anim(People.Acolyte, 1), MoonBaseLine.AcolyteWon),
        });
        r.Someone("acolyte with a spanner", LikeFranco, 43.4, 24.95, FaceSouth, new MoonAct[]
        {
            new(People.AcolyteTool, People.Anim(People.AcolyteTool, 0), MoonBaseLine.ToolHand),
            new(People.AcolyteTool, People.Anim(People.AcolyteTool, 1), MoonBaseLine.ToolAwake),
            new(People.AcolyteTool, People.Anim(People.AcolyteTool, 1), MoonBaseLine.ToolWon),
        });

        // the speaking tube's cable: the drum rolled down the passage and back while HAL is ill; stood at the passage's end, no one's any more, once he is well
        int Drum(int a) => People.Anim(People.CableLayer, a);
        int south = r.Point(52.4, 42.2), over = r.Point(50.8, 42.4), north = r.Point(50.8, 26), back = r.Point(52.4, 25.8);
        const double parkX = 50.9, parkZ = 41.8;
        int park = r.Point(parkX, parkZ), parking = r.Stop(50.8, 30, parkX, parkZ);
        r.Someone("cable layer", LikeFranco, 52.4, 27, FaceSouth, new MoonAct[]
        {
            new(People.CableLayer, Drum(1), MoonBaseLine.CableHand, 1, 90),
            new(People.CableLayer, Drum(0), MoonBaseLine.CableLater, 60),
            new(People.CableLayer, Drum(0), MoonBaseLine.CableLater, 60),
        }, MoonGo(1, Drum(1), south) + MoonDo(50, $"anim({Drum(0)});", "wait_nb_second(5);") + MoonGo(2, Drum(1), over, north) + MoonDo(51, $"anim({Drum(0)});", "wait_nb_second(4);") + MoonGo(4, Drum(1), back) + "goto(label_1);\n\n"
         + MoonDo(60, $"pos_point({park});", "beta(300);", $"anim({Drum(0)});", "stop();") + MoonDo(61, $"anim({Drum(1)});", $"goto_point({parking});", $"anim({Drum(0)});", "stop();") + MoonHeld(90, Drum(0), false), hold: 1060, shadow: false,
           onMended: "        set_track(label_61);\n");
        for (var i = 0; i < 4; i++) r.Thing(Things.CableRun, 49.5, 27 + i * 5.66, solid: false, from: i < 2 ? Ill : Mended);

        // the storeman, counting, and the box of the voice that was the last one
        r.Someone("storeman", LikeDissident, 42.3, 48.4, 400, new MoonAct[]
        {
            new(People.Storeman, People.Anim(People.Storeman, 0), MoonBaseLine.StoreHand),
            new(People.Storeman, People.Anim(People.Storeman, 0), MoonBaseLine.StoreLater),
            new(People.Storeman, People.Anim(People.Storeman, 0), MoonBaseLine.StoreLater),
        }, post: (PostToStore, MoonBaseLine.StorePost));
        r.Thing(Things.VoiceBox, 40.7, 48, 500);

        // the porter and his trolley: down among the stores, round, and along to the passage; and back
        int Push(int a) => People.Anim(People.Porter, a);
        int p1 = r.Point(44.4, 53.6), p2 = r.Point(46.7, 54), p3 = r.Point(46.8, 48.6), p4 = r.Point(52.2, 48.2), p5 = r.Point(52.4, 46.2), p6 = r.Point(45, 46.6);
        r.Someone("porter", LikeFranco, 44.6, 50, FaceSouth, new MoonAct[]
        {
            new(People.Porter, Push(1), MoonBaseLine.PorterBefore, 1, 90),
            new(People.Porter, Push(1), MoonBaseLine.PorterBefore, 1, 90),
            new(People.PorterFizz, Push(1), MoonBaseLine.PorterWon, 1, 90),
        }, MoonGo(1, Push(1), p1, p2) + MoonDo(50, $"anim({Push(0)});", "wait_nb_second(6);") + MoonGo(3, Push(1), p3, p4, p5) + MoonDo(51, $"anim({Push(0)});", "wait_nb_second(5);") + MoonGo(6, Push(1), p6) + "goto(label_1);\n\n" + MoonHeld(90, Push(0), false), hold: 1080, shadow: false, last: true);
        r.Post(Things.PostStore, 41.2, 49.7, 700, PostToStore);
    }

    // ---- 54: the cells
    private static void MoonCellsPeople(MoonRoom r)
    {
        r.Someone("night porter", LikeDissident, 56.5, 53, FaceSouth, new MoonAct[]
        {
            new(People.NightPorter, People.Anim(People.NightPorter, 0), MoonBaseLine.NightBefore),
            new(People.NightPorter, People.Anim(People.NightPorter, 0), MoonBaseLine.NightBefore),
            new(People.NightPorter, People.Anim(People.NightPorter, 1), MoonBaseLine.NightWon),
        });
        // the cleaner and his mop, up one side of the passage and down the other: wet behind him, a sign and a bucket; after the race, the marks of the dancing
        int Mop(int a) => People.Anim(People.Cleaner, a);
        int e = r.Point(51.5, 56.6), n = r.Point(51.8, 54.6), w = r.Point(38.6, 54.4), s = r.Point(38.4, 56.4);
        r.Someone("cleaner", LikeFranco, 40, 56.5, FaceEast, new MoonAct[]
        {
            new(People.Cleaner, Mop(1), MoonBaseLine.CleanerBefore, 1, 90),
            new(People.Cleaner, Mop(1), MoonBaseLine.CleanerBefore, 1, 90),
            new(People.Cleaner, Mop(1), MoonBaseLine.CleanerWon, 1, 90),
        }, MoonGo(1, Mop(1), e, n) + MoonDo(50, $"anim({Mop(0)});", "wait_nb_second(5);") + MoonGo(3, Mop(1), w, s) + MoonDo(51, $"anim({Mop(0)});", "wait_nb_second(5);", "goto(label_1);") + MoonHeld(90, Mop(0), false), hold: 800, last: true);
        r.Thing(Things.WetSign, 45.6, 55.5, 600, to: Mended);
        r.Thing(Things.WetPatch, 42.4, 55.4, solid: false, to: Mended);
        r.Thing(Things.WetPatch, 48.4, 55.8, 1500, solid: false, to: Mended);
        r.Thing(Things.Bucket, 53.3, 53.2);
        r.Thing(Things.Scuffs, 43.2, 55.4, 300, solid: false, from: Won);
        r.Thing(Things.Scuffs, 49, 55.7, 1700, solid: false, from: Won);
    }

    // ---- 31, Dispatch
    private static void MoonDispatchPeople(MoonRoom r)
    {
        r.Board(3.06, 2350, 16.4);
        // the dispatcher, at HAL's three buttons on their pillars while he is ill, from this side of them, where he is seen: one pressed, the next
        int D(int a) => People.Anim(People.Dispatcher, a);
        const double by = 5.4;
        double[] at = { 13, 16, 19 };
        string Press(int k) => MoonDo(50 + k, $"anim({D(0)});", $"angle({FaceWest});", $"anim({D(2)});", "wait_nb_anim(2);", $"anim({D(0)});", "wait_nb_second(3);", $"angle({(k < 2 ? FaceSouth : FaceNorth)});");
        var pressing = string.Concat(at.Select((z, k) => MoonGo(1 + k, D(1), r.Stop(by, k == 0 ? at[2] : at[k - 1], by, z)) + Press(k))) + "goto(label_1);\n\n";
        int stand = r.Point(6.2, 14.6);
        r.Someone("dispatcher", LikeEsmer, by, 15, FaceNorth, new MoonAct[]
        {
            new(People.Dispatcher, D(1), MoonBaseLine.DispatchHand, 1, 90),
            new(People.Dispatcher, D(0), MoonBaseLine.DispatchAwake, 60),
            new(People.Dispatcher, D(3), MoonBaseLine.DispatchWon, 61),
        }, pressing + MoonDo(60, $"pos_point({stand});", "beta(700);", $"anim({D(0)});", "stop();") + MoonDo(61, $"pos_point({stand});", "beta(700);", $"anim({D(3)});", "stop();") + MoonHeld(90, D(0), true), hold: 720, post: (PostToDispatch, MoonBaseLine.DispatchPost));

        // the Franco going home, on the south side of the first bench
        r.Someone("Franco on leave", LikeDissident, 12.5, 21.1, FaceSouth, new MoonAct[]
        {
            new(People.GoingHome, People.Anim(People.GoingHome, 0), MoonBaseLine.LeaveHand),
            new(People.GoingHome, People.Anim(People.GoingHome, 0), MoonBaseLine.LeaveAwake),
            new(People.GoingHome, People.Anim(People.GoingHome, 1), MoonBaseLine.LeaveWon),
        }, reach: 1700, shadow: false);

        // the Cup's own case and its hostess
        r.Thing(Things.CupCase, 19.15, 13.2, 600, to: Mended);
        r.Thing(Things.CupCaseOpen, 19.15, 13.2, 600, from: Won);
        r.Someone("the Cup's hostess", LikeHostess, 18.6, 12.6, 600, new MoonAct[]
        {
            new(People.CupHostess, People.Anim(People.CupHostess, 0), MoonBaseLine.CaseBefore),
            new(People.CupHostess, People.Anim(People.CupHostess, 0), MoonBaseLine.CaseBefore),
            new(People.CupHostess, People.Anim(People.CupHostess, 1), MoonBaseLine.CaseWon),
        });

        // the tea trolley: a cup held out by the benches, up the hall and down again to the dispatcher, a cup there, on to the benches' other end, and round
        int T(int a) => People.Anim(People.TeaMan, a);
        int[] t = { r.Point(12.9, 17.2), r.Point(15.8, 16), r.Point(15.4, 11.2), r.Point(9.8, 10.4), r.Point(8.7, 15.6), r.Point(8.5, 22), r.Point(6.7, 22.4), r.Point(7, 18) };
        r.Someone("tea trolley", LikeFranco, 9.4, 17.2, FaceEast, new MoonAct[]
        {
            new(People.TeaMan, T(1), MoonBaseLine.TeaBefore, 1, 90),
            new(People.TeaMan, T(1), MoonBaseLine.TeaBefore, 1, 90),
            new(People.TeaMan, T(1), MoonBaseLine.TeaWon, 1, 90),
        }, MoonGo(1, T(1), t[0]) + MoonDo(50, $"anim({T(0)});", "wait_nb_second(9);") + MoonGo(2, T(1), t[1], t[2], t[3], t[4]) + MoonDo(51, $"anim({T(0)});", "wait_nb_second(9);") + MoonGo(6, T(1), t[5], t[6], t[7]) + "goto(label_1);\n\n" + MoonHeld(90, T(0), false), hold: 1050, shadow: false, last: true, pours: MoonBaseLine.TeaFlask);
        r.Post(Things.PostDispatch, 6.4, 11.4, 400, PostToDispatch);
    }
}
