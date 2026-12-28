using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain.Moon;

// The apron's things as an entity of the game's (as the crew: ApronCrew), and one of them as an actor of a scene's.
internal static partial class ApronThings
{
    // what of each stops a walker, as it stands in its scene (a box doesn't turn with its actor, so each is given for the way its one place
    // has it facing); the rest are walked through: what moves, what lies on the ground, a second body on the same spot as another's
    private static short[]? BoxOf(int generic) => generic switch
    {
        LighterDark or LighterLit => new short[] { -1500, 0, -1500, 1500, 2000, 1700 },
        StackBase => new short[] { -980, 0, -410, 980, 1152, 410 },             // (its front to the loaders, north)
        Bowser => new short[] { -540, 0, -1950, 540, 1300, 260 },
        DrumsFull or DrumsShort => new short[] { -760, 0, -760, 760, 590, 760 },
        ScannerOff or ScannerOn => new short[] { -400, 0, -400, 400, 1200, 400 },
        MastOff or MastOn => new short[] { -380, 0, -380, 380, 3400, 380 },
        HornPost => new short[] { -150, 0, -150, 150, 2260, 150 },
        Tripod => new short[] { -150, 0, -150, 150, 1200, 150 },
        RoverOnJacks => new short[] { -650, 0, -650, 650, 1200, 650 },
        Slab => new short[] { -512, -SlabThick, -512, 512, 0, 512 },
        BarrowParked => new short[] { -300, 0, -300, 300, 700, 300 },
        _ => new short[] { -200, 0, -200, 200, 400, 200 },
    };
    private static bool Stops(int generic) => generic is LighterDark or LighterLit or StackBase or Bowser or DrumsFull or DrumsShort or ScannerOff or ScannerOn or MastOff or MastOn
        or HornPost or Tripod or RoverOnJacks or Slab or BarrowParked;

    // (the entity in a folder this was built into, -1 in another: nothing written)
    public static int Find(string gameDirectory) => Everything(gameDirectory).First() is var t ? ApronEntity.Find(gameDirectory, new ApronEntity.Look(t.Generic, t.Name, t.Body, BoxOf(t.Generic))) : -1;
    private static int entity = -1;
    private static string? madeIn;
    public static List<string> Log { get; private set; } = new();
    public static int Entity(string gameDirectory)
    {
        if (madeIn == gameDirectory) return entity;
        var all = Everything(gameDirectory).ToList();
        var anims = all.SelectMany(p => p.Anims).GroupBy(a => a.Generic).OrderBy(g => g.Key).Select(g => (g.First(), AnimBones)).ToList();
        (entity, Log) = ApronEntity.Install(gameDirectory, "the Moon's apron's things", all.Select(p => new ApronEntity.Look(p.Generic, p.Name, p.Body, BoxOf(p.Generic))).ToList(), anims);
        madeIn = gameDirectory;
        return entity;
    }

    // One of them where it stands. (Drawn in depth against the ground and the bricks, never left out by the engine's rough test of a big
    // thing's middle, casting no shadow of its own; `moves`: something that glides from point to point, as the game's lifts do. Its track runs
    // when its life sets it: a move of 3 starts a track that has come to its stop over from its beginning)
    public static SceneActorModel Actor(string gameDirectory, int generic, int x, int y, int z, int beta = 0, bool moves = false, int anim = Still)
    {
        var a = SceneOps.BlankActor(SceneGame.Lba2, x, y, z, Entity(gameDirectory));
        a.Body = generic; a.Anim = anim; a.Beta = beta & 4095; a.LifePoints = -1; a.Move = 0; a.HitForce = 0; a.CoulObj = RaceTrackStory.DefaultVoice;
        a.Flags = 0x181000u | (moves ? 0x4000u : 0);
        // (walked through: over the armour from which the engine leaves a thing out of a walker's way)
        a.Armor = Stops(generic) && !moves ? 51 : RaceTrackStory.WalkOverArmour;
        return a;
    }
}
