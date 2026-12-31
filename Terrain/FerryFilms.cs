using System.IO;

namespace LBAAssembler.Terrain;

// The ferry's own films (tools/FerryFilm; the user, 2026-12-20: "The next time you make a release include the ferry film please, it may not
// be perfect so keep the work tree so we can update it later if we need to, but let's include it for now"): films\FERRY<n>D.MPG (toward the
// Desert) and FERRY<n>C.MPG (toward Citadel), made by tools/FerryFilm/make_film.py on the branch ferry-film-1 (its work tree
// E:/dump/TEMP/wt/ferryfilm) and copied into films\ by hand for each new cut. The program carries them (LBRAFilms.dll, films\LBRAFilms.csproj: the resources Films/...) and the
// story's build writes them into the game folder's VIDEO\, where the engine finds a film in a file of its own (PLAYACF.CPP Acf_LooseFilm):
// RACEMOD.CPP RaceMod_FerryFilm plays one in a crossing film's place (BOAT1/3/4) -- always on a session's first crossing, then now and then.
// The story's other films of its own ride along the same way: films\SPELL1.MPG and SPELL2.MPG, the lighthouse's spell with Twinsen in his
// racing overalls and in his everyday clothes (made by tools/FerryFilm film2.py; the script plays the one he is dressed for by name,
// play_acf("SPELL1") or play_acf("SPELL2") -- RaceTrackStory.Chapters.cs, Lighthouse), and
// films\DREAMT.MPG / DREAMF.MPG, the two ends of Polar Island's dream (film3.py; the engine plays them by name, RACEMOD.CPP DreamFilm).
// The ride down the Elevator Platform's lift and up again, LIFTD.MPG and LIFTU.MPG (in his car: LIFTDC.MPG and LIFTUC.MPG; super up to the
// clouds, LIFTS.MPG, is the script's own, RaceTrackStory.Heaven.cs), and the film after the credits, ENDLB.MPG, play in the
// place of the game's own (RACEMOD.CPP RaceMod_StoryFilm); so does the opening film of a new story, INTROLB.MPG (tools/OpeningFilm;
// GAMEMENU.CPP Introduction). A film in which people speak has its whole sound once more in each language beside
// it, <name>_EN.MP2, _FR, _DE, _SP, _IT, _PO (PLAYACF.CPP FilmTalk).
// They are MPEG-1, 1920x1080 in true colour (FILM_FILE.H), since the user's "I'd rather have higher resolution videos and a bigger download"
// (2026-12-26); before that Smacker as the game's own are, 320x200 in 256 colours: a game folder's old <name>.SMK goes as its film comes.
// A game with no movie bank (VIDEO.HQR) and no LBA2 CD still plays them: only the bank's own films need either.
internal static class FerryFilms
{
    public const string Folder = "VIDEO";
    private const string Prefix = "Films/";

    public static string Install(string gameDirectory)
    {
        var assembly = typeof(LBRAFilms.FilmLibrary).Assembly;
        var films = assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(Prefix, StringComparison.Ordinal)
                && (n.EndsWith(".MPG", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".MP2", StringComparison.OrdinalIgnoreCase)))
            .OrderBy(n => n, StringComparer.Ordinal).ToList();
        if (films.Count == 0) return "The story's films: none carried -- the crossings and the lighthouse's spell show the game's own";
        // (the game's VIDEO folder as it is spelt there, if it has one -- the movie bank's, beside them)
        var folder = Directory.EnumerateDirectories(gameDirectory)
            .FirstOrDefault(d => string.Equals(Path.GetFileName(d), Folder, StringComparison.OrdinalIgnoreCase)) ?? Path.Combine(gameDirectory, Folder);
        Directory.CreateDirectory(folder);
        var written = new List<string>();
        foreach (var name in films)
        {
            var file = name[Prefix.Length..];
            using var from = assembly.GetManifestResourceStream(name)!;
            using var to = File.Create(Path.Combine(folder, file));
            from.CopyTo(to);
            // (the same film as an earlier build wrote it: 5 to 14 MB nothing plays any more)
            if (file.EndsWith(".MPG", StringComparison.OrdinalIgnoreCase)) File.Delete(Path.Combine(folder, Path.ChangeExtension(file, ".SMK")));
            written.Add($"{file} ({to.Length / (1024.0 * 1024):0.0} MB)");
        }
        return $"The story's films: {string.Join(", ", written)} into {Path.GetFileName(folder)}\\ (the ferry's: RACEMOD.CPP RaceMod_FerryFilm)";
    }
}
