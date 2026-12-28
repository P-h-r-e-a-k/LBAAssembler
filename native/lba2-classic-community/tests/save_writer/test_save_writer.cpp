// Host-only test for the thread the saves made on entering a scene are written by (SOURCES/SAVEWRITER.CPP): each on the disk once
// waited for, the last of a file's the one written, and those still kept when the game ends written first.

#include "DIRECTORIES.H"
#include "SAVEWRITER.H"

#include <SYSTEM/FILES.H>
#include <SYSTEM/LOADSAVE.H>

#include <chrono>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <string>

// (DIRECTORIES.CPP's: called by GetSavePath)
void (*Directories_BeforeSaves)(void) = NULL;

#define CHECK(cond)                                                     \
    do {                                                                \
        if (!(cond)) {                                                  \
            std::fprintf(stderr, "%s:%d: CHECK failed: %s\n", __FILE__, \
                         __LINE__, #cond);                              \
            std::abort();                                               \
        }                                                               \
    } while (0)

static const char *kAuto = "test_save_writer.auto.lba";
static const char *kStory = "test_save_writer.story.lba";
static const char *kLeft = "test_save_writer.left.lba";

static std::string Contents(const char *path) {
    std::string s;
    FILE *f = std::fopen(path, "rb");
    if (!f)
        return "(none)";
    for (int c; (c = std::fgetc(f)) != EOF;)
        s += (char)c;
    std::fclose(f);
    return s;
}

static S32 Post(const char *path, const std::string &contents) {
    return SaveWriter_Post(path, contents.data(), (U32)contents.size());
}

int main(int argc, char **argv) {
    if (argc > 1) { // (the game ended with a save still kept: below)
        SaveWriter_Collect(TRUE);
        CHECK(Post(kLeft, "left"));
        SaveWriter_Collect(FALSE);
        return 0;
    }
    std::remove(kAuto);
    std::remove(kStory);
    std::remove(kLeft);

    // not collecting: the caller writes it itself, and waiting for nothing returns
    CHECK(!SaveWriter_Collecting());
    CHECK(!Post(kAuto, "refused"));
    SaveWriter_Wait();
    CHECK(!ExistsOnFilesystem(kAuto));

    // a scene entered: two saves, given to the thread together
    CHECK(!SaveWriter_Collect(TRUE));
    const S32 first = SaveWriter_Collecting();
    CHECK(first != 0);
    std::string bytes = "one";
    CHECK(Post(kAuto, bytes));
    bytes[0] = 'X'; // (its bytes were copied)
    CHECK(Post(kStory, std::string(300000, 's')));
    SaveWriter_Wait(); // (returns at once while collecting)
    CHECK(SaveWriter_Collect(FALSE));
    CHECK(Directories_BeforeSaves != NULL);
    const auto from = std::chrono::steady_clock::now();
    Directories_BeforeSaves();
    CHECK(std::chrono::steady_clock::now() - from < std::chrono::seconds(30));
    CHECK(Contents(kAuto) == "one");
    CHECK(Contents(kStory) == std::string(300000, 's'));

    // scenes entered one right after another: the last one's saves, and what only an earlier one had
    for (int n = 0; n < 50; n++) {
        SaveWriter_Collect(TRUE);
        CHECK(SaveWriter_Collecting() != first);
        CHECK(Post(kAuto, "scene " + std::to_string(n)));
        if (n == 10)
            CHECK(Post(kStory, "ten"));
        SaveWriter_Collect(FALSE);
    }
    SaveWriter_Wait();
    CHECK(Contents(kAuto) == "scene 49");
    CHECK(Contents(kStory) == "ten");

    // a file that cannot be written is no hang and no harm to the others
    SaveWriter_Collect(TRUE);
    CHECK(Post("no-such-folder/a.lba", "lost"));
    CHECK(Post(kAuto, "after"));
    SaveWriter_Collect(FALSE);
    SaveWriter_Wait();
    CHECK(Contents(kAuto) == "after");

    // written there and then right after: the thread's temporary file is not in its way
    SaveWriter_Collect(TRUE);
    CHECK(Post(kAuto, "thread"));
    SaveWriter_Collect(FALSE);
    SaveWriter_Wait();
    char now[] = "now";
    CHECK(SaveReplace(kAuto, now, 3));
    CHECK(Contents(kAuto) == "now");

    // the game ending with a save still kept
    CHECK(std::system(("\"" + std::string(argv[0]) + "\" left").c_str()) == 0);
    CHECK(Contents(kLeft) == "left");

    std::remove(kAuto);
    std::remove(kStory);
    std::remove(kLeft);
    std::printf("save writer: ok\n");
    return 0;
}
