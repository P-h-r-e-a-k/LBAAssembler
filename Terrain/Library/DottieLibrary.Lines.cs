namespace LBAAssembler.Terrain.Library;

// The reading room's lines, in the Desert's text file, in every language (English, French, German, Spanish, Italian, Portuguese): the
// book's title (before the hunt reaches it), Twinsen finding the note in it (the note itself the engine's, from the shared texts), the
// note had; the hall's plaque. In French Zoe is Zoé; Dottie is Dottie everywhere.
internal static partial class DottieLibrary
{
    public enum Line { Title, NoteFound, NoteHad, Plaque }

    private static readonly string[][] Lines =
    {
        new[]
        {
            "\"Rally Pace Notes for Beginners\". Someone has used it as a coaster.",
            "« Les notes de rallye pour les débutants ». Quelqu'un s'en est servi comme dessous de verre.",
            "„Rallye-Aufschriebe für Anfänger“. Jemand hat es als Untersetzer benutzt.",
            "«Notas de rally para principiantes». Alguien lo ha usado de posavasos.",
            "«Note di rally per principianti». Qualcuno l'ha usato come sottobicchiere.",
            "«Notas de rali para principiantes». Alguém o usou como base para copos.",
        },
        new[]
        {
            "The book with the coffee ring... and a note tucked inside the cover. Dottie's handwriting!",
            "Le livre avec la tache de café... et une note glissée sous la couverture. C'est l'écriture de Dottie !",
            "Das Buch mit dem Kaffeerand... und unter dem Einband steckt ein Zettel. Dotties Handschrift!",
            "El libro con la mancha de café... y una nota metida bajo la tapa. ¡Es la letra de Dottie!",
            "Il libro con l'alone di caffè... e un biglietto infilato sotto la copertina. È la calligrafia di Dottie!",
            "O livro com a mancha de café... e um bilhete metido dentro da capa. É a letra da Dottie!",
        },
        new[]
        {
            "Dottie's coffee-ringed book. The note's already in my pocket.",
            "Le livre de Dottie, avec sa tache de café. La note est déjà dans ma poche.",
            "Dotties Buch mit dem Kaffeerand. Den Zettel habe ich schon in der Tasche.",
            "El libro de Dottie, con su mancha de café. La nota ya la tengo en el bolsillo.",
            "Il libro di Dottie, con l'alone di caffè. Il biglietto ce l'ho già in tasca.",
            "O livro da Dottie, com a mancha de café. O bilhete já está no meu bolso.",
        },
        new[]
        {
            "A brass plate: \"Dottie's Reading Room. Quiet, please!\"",
            "Une plaque de laiton : « Salle de lecture de Dottie. Silence, s'il vous plaît ! »",
            "Ein Messingschild: „Dotties Lesezimmer. Bitte Ruhe!“",
            "Una placa de latón: «Sala de lectura de Dottie. ¡Silencio, por favor!»",
            "Una targa d'ottone: «Sala di lettura di Dottie. Silenzio, per favore!»",
            "Uma placa de latão: «Sala de leitura da Dottie. Silêncio, por favor!»",
        },
    };
}
