using LBAAssembler.Scenes;

namespace LBAAssembler.Terrain;

// Stella Entities' corridors dressed (the quality sweep, 2026-12-09): the back corridor of the booths (scene 395) and the way in from the
// lift (scene 390) were bare. Their things (StellaWingProps, on an entity of their own) are added last in each scene, after every edit
// that counts on an actor's number -- the people's, the lounge's, the private show's: no actor before them moves. They are still things:
// no script, nothing said.
//   - scene 395: a star over each booth's way in, a poster with a lamp either side on each wall between two booths, a banquette under
//     the one and a table with an ice bucket under the other, a lamp by the doorway, and at the corridor's far end the two performers'
//     poster between two lamps, a velvet rope before it and a palm in each corner;
//   - scene 390: velvet ropes on brass posts with a lamp standard along both rims of the corridor, the doorman's stand by the hall's
//     door, the club's name in neon over the lift between two palms, a poster and two lamps on the lift's foot's west wall.
internal static partial class RaceTrackStory
{
    private static void StellaCorridors(IslandBeatsA b, List<string> log)
    {
        var entity = StellaWingProps.Entity(b.GameDirectory);
        if (entity < 0) { log.Add("Stella Entities' corridors left bare: their things' entity wasn't made"); return; }
        void Dress(int scene, string what, IEnumerable<(int Generic, int X, int Up, int Z, int Beta)> things)
        {
            if (!b.Store.SceneExists(scene)) return;
            b.Edit(scene, what, model =>
            {
                var before = model.Actors.Count;
                foreach (var (generic, x, up, z, beta) in things)
                {
                    var a = Citadel.CitadelProps.Actor(generic, x, StellaEntities.FloorY + up, z, beta);
                    a.Entity = entity;
                    SceneOps.AddActor(model, a);
                }
                log.Add($"scene {scene}: {model.Actors.Count - before} things after its {before} actors ({model.Actors.Count} in all)");
                return _ => { };
            });
        }
        if (StellaEntities.WingGrid >= 0)
            Dress(StellaRooms.Private, "Stella Entities' back corridor dressed: stars over the booths, posters, wall lamps, a banquette, a table with an ice bucket, a velvet rope and palms", StellaWingProps.Wing());
        Dress(StellaEntities.Scene, "Stella Entities' way in dressed: velvet ropes and lamp standards along the corridor, the doorman's stand, the club's name over the lift, a poster, lamps and palms", StellaEntities.WayInProps());
    }
}
