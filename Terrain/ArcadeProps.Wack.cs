using System.Numerics;
using LbaBodyStudio;

namespace LBAAssembler.Terrain;

// WACK-A-WANNIE (112), the arcade's own whack game (the user, 2026-12-06: "A version of wack-a-mole but let's call it wack-a-wannie"):
// Action before it plays the game full screen (ArcadeRoom.WackGame, ARCGAMES/WACK.CPP). A Wannies' mine come to the arcade, never the
// swat game's tower again: facing +z, 1,280 wide and 1,120 deep, a timber ore bin bound in iron -- its planks' seams, iron straps along
// its foot and lip, a brass coin plate with two slots and two lit buttons -- a padded green bumper along the deck's front; the deck
// sloping up to the back, packed earth, nine burrows in three rows each ringed with stones, two hard-hatted wannies up out of theirs
// (one just bonked: his hat knocked askew, stars over him), one ducked, only his hat and its lamp over the rim; behind, a mine's
// headframe on the bin's back -- two timber legs, two back legs raking down to the bin's back corners, the head beam, the winding wheel
// (painted red) on its iron post -- the lit sign hung from the head beam (WACK-A over WANNIE in lamp yellow on dark timber, an orange rim), a miner's
// lantern on the west leg, the padded mallet hanging on the east one; down the east side a wannie in a hard hat seeing stars.
internal static partial class ArcadeProps
{
    private const float WackHalf = 640, WackBack = -560, WackFront = 560, WackDeckFront = 720, WackDeckBack = 880, WackRidge = -260,
        WackPlinth = 940, WackLegZ = -320, WackHead = 1950, WackSignHalf = 660, WackTop = 2420;

    private static Body BuildWack(byte[] header)
    {
        const string name = "the WACK-A-WANNIE game";
        var m = new CarMesh(name, new[] { -1 }) { Limit = 1100 };
        Finish timber = new(22, 0.6f), iron = new(49, 0.7f), earth = new(21, 0.5f), fur = new(210, 0.6f), nose = new(74, 0.5f),
            hat = new(104, 0.6f), leather = new(130, 0.6f), pad = new(68, 0.7f), post = new(23, 0.6f);

        // the bin: its foot, its front, the deck up to the ridge, a step up to the plinth the headframe stands on, its back
        var profile = new[] { new Vector2(WackBack, 0), new Vector2(WackFront, 0), new Vector2(WackFront, WackDeckFront), new Vector2(WackRidge, WackDeckBack), new Vector2(WackRidge, WackPlinth), new Vector2(WackBack, WackPlinth) };
        GameSlab(m, profile, -WackHalf, WackHalf, 30, timber, iron, i => i switch { 0 => null, 2 => earth, 3 or 5 => GameDarker(timber), _ => timber });

        // the front: the iron straps, the planks' seams, the coin plate, its slots and lit buttons; the bumper along the deck's edge
        var front = new GamePlane(new Vector3(0, 0, WackFront + 1.5f), X, Y, Z);
        GameRect(m, front, GameDark, -WackHalf + 30, 0, WackHalf - 30, 70);
        GameRect(m, front, GameDark, -WackHalf + 30, WackDeckFront - 70, WackHalf - 30, WackDeckFront - 20);
        foreach (var b in new[] { 240f, 440f }) GameRect(m, front, 20, -WackHalf + 30, b, WackHalf - 30, b + 10);
        GameRect(m, front.Up(1.5f), new Finish(102, 0.8f), -120, 290, 120, 560);
        foreach (var a in new[] { -50f, 50f })
        {
            GameRect(m, front.Up(3), GameNearBlack, a - 10, 450, a + 10, 520);
            GameDisc(m, front.Up(3), 243, a, 360, 24, 6);
        }
        HotelKit.Rod(m, new Vector3(-WackHalf + 20, WackDeckFront + 8, WackFront + 8), new Vector3(WackHalf - 20, WackDeckFront + 8, WackFront + 8), 42, leather, 6);

        // the deck: (a across, b up the slope from its front edge) -- the nine burrows, their rings of stones
        var u = Vector3.Normalize(new Vector3(0, WackDeckBack - WackDeckFront, WackRidge - WackFront));
        var deck = new GamePlane(new Vector3(0, WackDeckFront, WackFront), X, u, Vector3.Normalize(Vector3.Cross(X, u)));
        foreach (var b in new[] { 165f, 420f, 675f })
            foreach (var a in new[] { -370f, 0f, 370f })
            {
                GameBand(m, deck.Up(1.5f), 53, a, b, 96, 136, 18, 378, 5, k => k % 2 == 0 ? 53 : 99, light: 0.8f);
                GameDisc(m, deck.Up(1.5f), GameNearBlack, a, b, 96, 5, 1, 18);
            }

        // a wannie up out of his burrow: his body, head, snout and eyes, his hard hat (askew: knocked) with its lamp
        void Wannie(float a, float b, bool bonked)
        {
            var p = deck.At(a, b);
            HotelKit.Lathe(m, p - Y * 30, Y, X, Z, new[] { (0f, 0f), (78f, 0f), (80f, 70f), (70f, 140f), (50f, 175f) }, 6, _ => fur);
            var h = p + Y * 235;
            const float r = 92;
            HotelKit.Orb(m, h, r, fur, 7, 3);
            HotelKit.Orb(m, h + new Vector3(0, -22, 0.85f * r), 44, nose, 6, 2);
            var face = GamePlane.Facing(h + Z * (0.93f * r), X, Y);
            foreach (var s in new[] { -1f, 1f }) GameDisc(m, face, GameNearBlack, s * 36, 22, 15, 5);
            var axis = Vector3.Normalize(bonked ? new Vector3(0.4f, 1, 0.1f) : Y);
            var side = Vector3.Normalize(Vector3.Cross(Z, axis));
            var fore = Vector3.Cross(axis, side);
            var brim = h + axis * (0.42f * r);
            HotelKit.Lathe(m, brim, axis, side, fore, new[] { (0f, -4f), (106f, 0f), (92f, 18f), (76f, 62f), (0f, 96f) }, 7, _ => hat);
            HotelKit.Orb(m, brim + axis * 40 + fore * 88, 22, GameGlow(245), 5, 2);
            if (!bonked) return;
            var over = GamePlane.Facing(h + Z * 20, X, Y);
            foreach (var (sa, sb, sr) in new[] { (-125f, 160f, 42f), (125f, 175f, 40f) }) GameStar(m, over, 245, sa, sb, sr, 5, 0.45f);
        }
        Wannie(-370, 165, true);
        Wannie(370, 420, false);
        {
            // ducked: his hat over the rim, its lamp lit
            var p = deck.At(0, 675);
            HotelKit.Turned(m, p - Y * 15, new[] { (100f, 0f), (100f, 8f), (82f, 46f), (46f, 76f), (0f, 84f) }, 7, hat);
            HotelKit.Orb(m, p + new Vector3(0, 50, 82), 20, GameGlow(245), 5, 2);
        }

        // the headframe: its two legs on the plinth, their back legs raking down to its back corners, the head beam; the winding wheel on its
        // post over the beam
        foreach (var s in new[] { -1f, 1f })
        {
            var x = s * (WackHalf - 70);
            GameBeam(m, new Vector3(x, WackPlinth, WackLegZ), new Vector3(x, WackHead, WackLegZ), 90, 90, post);
            GameBeam(m, new Vector3(x, WackHead - 120, WackLegZ - 40), new Vector3(x, WackPlinth, WackBack + 50), 70, 70, post);
        }
        GameBeam(m, new Vector3(-WackSignHalf, WackHead + 50, WackLegZ), new Vector3(WackSignHalf, WackHead + 50, WackLegZ), 110, 100, post, Y);
        const float wheelR = 160, hub = WackHead + 100 + 40 + wheelR;
        GameBeam(m, new Vector3(0, WackHead + 100, WackLegZ), new Vector3(0, hub, WackLegZ), 60, 60, iron);
        var wheel = new GamePlane(new Vector3(0, 0, WackLegZ + 32), X, Y, Z);
        GameBand(m, wheel, 68, 0, hub, wheelR - 34, wheelR, 0, 360, 10, light: 0.9f);
        foreach (var t in new[] { 30f, 120f })
        {
            var (c, sn) = (MathF.Cos(t * MathF.PI / 180), MathF.Sin(t * MathF.PI / 180));
            float ra = wheelR - 30, w = 12;
            GameFlat(m, wheel.Up(-1), GameDark, (-ra * c - w * sn, hub - ra * sn + w * c), (ra * c - w * sn, hub + ra * sn + w * c), (ra * c + w * sn, hub + ra * sn - w * c), (-ra * c + w * sn, hub - ra * sn - w * c));
        }
        GameDisc(m, wheel.Up(1.5f), GameChrome, 0, hub, 36, 6);

        // the sign hung from the head beam: dark timber, an orange rim lit round it, WACK-A over WANNIE in lamp yellow
        const float signZ = WackLegZ + 90, signLo = 1380, signHi = WackHead - 10;
        var signFace = new GamePlane(new Vector3(0, 0, signZ + 1.5f), X, Y, Z);
        GameRect(m, signFace.Up(-24), 243, -WackSignHalf, signLo - 20, WackSignHalf, signHi + 20);
        HotelKit.BevelBox(m, new Vector3(0, (signLo + signHi) / 2, signZ - 20), new Vector3(2 * WackSignHalf - 40, signHi - signLo, 40), 12, new Finish(20, 0.5f));
        GameText(m, signFace, "WACK-A", 32, 0, 1655, 245);
        GameText(m, signFace, "WANNIE", 32, 0, 1410, 245);

        // the lantern on the west leg (its bracket, its glass lit, its cap); the mallet hanging on the east one by its handle
        {
            var hook = new Vector3(-(WackHalf - 70), 1250, WackLegZ + 45);
            var hang = hook + new Vector3(0, -30, 90);
            HotelKit.Rod(m, hook, hang, 10, iron, 4);
            HotelKit.Turned(m, hang - Y * 190, new[] { (40f, 0f), (52f, 40f), (52f, 140f), (22f, 190f) }, 5, GameGlow(244));
            HotelKit.Turned(m, hang - Y * 40, new[] { (44f, 0f), (0f, 40f) }, 5, iron);
        }
        {
            var hook = new Vector3(WackHalf - 70, 1290, WackLegZ + 45);
            var top = hook + new Vector3(0, -20, 80);
            var head = top - Y * 300;
            HotelKit.Rod(m, top, head, 18, new Finish(26, 0.6f), 5);
            HotelKit.Lathe(m, head - X * 95, X, Y, Z, new[] { (0f, 0f), (52f, 0f), (64f, 20f), (64f, 170f), (52f, 190f), (0f, 190f) }, 6, k => k is 0 or 4 ? GameBlack : pad);
        }

        // the east side: the planks' seams, a wannie in a hard hat seeing stars at an orange burst (unlit: the side faces the light's back)
        var sidePlane = new GamePlane(new Vector3(WackHalf + 1.5f, 0, 0), -Z, Y, X);
        foreach (var b in new[] { 240f, 640f }) GameRect(m, sidePlane, 20, -WackFront + 40, b, -WackBack - 40, b + 10);
        var art = sidePlane.Up(1.5f);
        GameStar(m, art, 243, 120, 420, 300, 8, 0.6f, 22);
        GameDisc(m, art.Up(1.5f), 211, 120, 380, 165, 8);
        GameBand(m, art.Up(3), 105, 135, 470, 0, 180, -8, 172, 6);
        GameRect(m, art.Up(3), 103, -60, 450, 330, 488);
        GameDisc(m, art.Up(4.5f), 244, 210, 548, 26, 5);
        foreach (var s in new[] { -1f, 1f }) GameDisc(m, art.Up(3), GameNearBlack, 120 + s * 55, 400, 18, 4);
        GameDisc(m, art.Up(3), 76, 120, 330, 46, 6);
        GameStar(m, art.Up(3), 245, -120, 690, 55, 5, 0.45f);
        return GameBody(m, header, name);
    }
}
