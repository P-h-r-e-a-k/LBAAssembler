using System.IO;

namespace LBAAssembler.Terrain;

// The ferry's own films (tools/FerryFilm; the user, 2026-12-20: "The next time you make a release include the ferry film please, it may not
// be perfect so keep the work tree so we can update it later if we need to, but let's include it for now"): films\FERRY<n>D.SMK (toward the
// Desert) and FERRY<n>C.SMK (toward Citadel), made by tools/FerryFilm/make_film.py on the branch ferry-film-1 (its work tree
// E:/dump/TEMP/wt/ferryfilm) and copied into films\ by hand for each new cut. The program carries them (the resources Films/...) and the
// story's build writes them into the game folder's VIDEO\, where the engine finds a film in a file of its own (PLAYACF.CPP Acf_LooseFilm):
// RACEMOD.CPP RaceMod_FerryFilm plays one in a crossing film's place (BOAT1/3/4) -- always on a session's first crossing, then now and then.
// A game with no movie bank (VIDEO.HQR) and no LBA2 CD still plays them: only the bank's own films need either.
internal static class FerryFilms
{
    public const string Folder = "VIDEO";
    private const string Prefix = "Films/";

    public static string Install(string gameDirectory)
    {
        var assembly = typeof(FerryFilms).Assembly;
        var films = assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(Prefix, StringComparison.Ordinal) && n.EndsWith(".SMK", StringComparison.OrdinalIgnoreCase))
            .OrderBy(n => n, StringComparer.Ordinal).ToList();
        if (films.Count == 0) return "The ferry's films: none carried -- the crossings show the game's own";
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
            written.Add($"{file} ({to.Length / (1024.0 * 1024):0.0} MB)");
        }
        return $"The ferry's films: {string.Join(", ", written)} into {Path.GetFileName(folder)}\\ (RACEMOD.CPP RaceMod_FerryFilm)";
    }
}
