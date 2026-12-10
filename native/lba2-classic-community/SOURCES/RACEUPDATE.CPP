/* RACEUPDATE: the race game's updater started -- RACEUPDATE.H says what it is. Its own file for windows.h, whose names (Font, RGB, ...)
 * the engine's sources have too. */
#include "RACEUPDATE.H"
#include "RACETX.H"

#include <SYSTEM/LOG.H>

#ifdef _WIN32
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <stdio.h>

#include <cstdlib>
#include <cwchar>

// A UTF-8 path as a full wide one, its trailing separators off (a "dir\" before a closing quote would escape it). Zero: it can't be.
static int Wide(const char *utf8, wchar_t *out, DWORD size) {
    wchar_t raw[MAX_PATH * 4];
    if (!MultiByteToWideChar(CP_UTF8, 0, utf8, -1, raw, (int)(sizeof(raw) / sizeof(raw[0])))) return 0;
    const DWORD n = GetFullPathNameW(raw, size, out, NULL);
    if (!n || n >= size) return 0;
    size_t len = wcslen(out);
    while (len > 3 && (out[len - 1] == L'\\' || out[len - 1] == L'/')) out[--len] = 0;
    return 1;
}

// The language the game is running in, for the setup's windows it starts (the update's, shared tracks', ghosts', a report's): LBRA_LANGUAGE
// in the environment it inherits, EN FR DE SP IT PO as the setup's VoicePacks names them, in RaceTx_Language's order. Set again before
// each start: the player may have changed it in Options since.
static void TellLanguage(void) {
    static const wchar_t *const codes[] = {L"EN", L"FR", L"DE", L"SP", L"IT", L"PO"};
    const int lang = RaceTx_Language();
    SetEnvironmentVariableW(L"LBRA_LANGUAGE", codes[lang >= 0 && lang < 6 ? lang : 0]);
}

// One copy of the game for a user folder (2026-12-03, issue 33: on the user's PC a copy started at 16:57 was still open at "Who is
// playing?" when the game was started again at 20:00 -- the second took the first's running mark, Update\running.txt, for a crash and
// sent a report, and its log, made new, wrote over the one the first still had open). A named mutex for the folder, held by the first
// copy's main thread till it ends; taken already: the other copy's window brought to the front and this one ends. Its window not up yet,
// or not answering: up to 5 s for it (a copy closing lets the mutex go), then the player asked whether to start beside it.
static HANDLE s_oneCopy = NULL;
static HWND s_otherWindow = NULL;
static int s_beside = 0;
static BOOL CALLBACK FindOtherCopy(HWND w, LPARAM) {
    if (!IsWindowVisible(w) || GetWindow(w, GW_OWNER)) return TRUE;
    DWORD pid = 0;
    GetWindowThreadProcessId(w, &pid);
    if (!pid || pid == GetCurrentProcessId()) return TRUE;
    HANDLE p = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, FALSE, pid);
    if (!p) return TRUE;
    wchar_t theirs[MAX_PATH * 4], mine[MAX_PATH * 4];
    DWORD n = MAX_PATH * 4;
    const BOOL same = QueryFullProcessImageNameW(p, 0, theirs, &n) && GetModuleFileNameW(NULL, mine, MAX_PATH * 4) && !_wcsicmp(theirs, mine);
    CloseHandle(p);
    if (!same) return TRUE;
    s_otherWindow = w;
    return FALSE;
}

int RaceUpdate_OneCopy(const char *userDirUtf8) {
    wchar_t dir[MAX_PATH * 4];
    if (!Wide(userDirUtf8, dir, MAX_PATH * 4)) return 1;
    unsigned h = 2166136261u;
    for (const wchar_t *c = dir; *c; c++) {
        wchar_t k = (wchar_t)towlower(*c);
        if (k == L'/') k = L'\\';
        h = (h ^ (unsigned)k) * 16777619u;
    }
    wchar_t name[64];
    swprintf(name, sizeof(name) / sizeof(name[0]), L"Local\\LBRA-one-copy-%08X", h);
    s_oneCopy = CreateMutexW(NULL, TRUE, name);
    if (!s_oneCopy || GetLastError() != ERROR_ALREADY_EXISTS) return 1;
    for (int waited = 0; waited < 5000; waited += 250) {
        s_otherWindow = NULL;
        EnumWindows(FindOtherCopy, 0);
        if (s_otherWindow && !IsHungAppWindow(s_otherWindow)) {
            if (IsIconic(s_otherWindow)) ShowWindow(s_otherWindow, SW_RESTORE);
            // (Windows lets only the program in front hand the front on -- started from a shortcut, this one is; where it isn't, the
            // other's button flashes in the taskbar instead)
            if (!SetForegroundWindow(s_otherWindow) || GetForegroundWindow() != s_otherWindow) {
                FLASHWINFO flash;
                ZeroMemory(&flash, sizeof(flash));
                flash.cbSize = sizeof(flash);
                flash.hwnd = s_otherWindow;
                flash.dwFlags = FLASHW_ALL | FLASHW_TIMERNOFG;
                FlashWindowEx(&flash);
            }
            return 0;
        }
        const DWORD r = WaitForSingleObject(s_oneCopy, 250);
        if (r == WAIT_OBJECT_0 || r == WAIT_ABANDONED) return 1;
    }
    const int yes = MessageBoxW(NULL, s_otherWindow ? L"Little Big Racing Adventure is already open, but it isn't answering.\n\nStart another copy anyway?"
                                                     : L"Little Big Racing Adventure is already running.\n\nStart another copy anyway?",
                                L"Little Big Racing Adventure", MB_YESNO | MB_ICONQUESTION | MB_DEFBUTTON2) == IDYES;
    s_beside = yes;
    return yes;
}

int RaceUpdate_Beside(void) { return s_beside; }

// A test run, driven through --listen: no update checks, and nothing reported (a test stopped by force would look like a crash)
int RaceUpdate_Tested(void) { return strstr(GetCommandLineA(), "--listen") != NULL; }

// The game started again with the player's folder (--user-dir), told the choice is made (LBRA_PLAYER_CHOSEN: no "who is playing" page)
int RaceUpdate_Relaunch(const char *userDirUtf8) {
    wchar_t dir[MAX_PATH * 4], exe[MAX_PATH * 4];
    if (!Wide(userDirUtf8, dir, MAX_PATH * 4)) return 0;
    if (!GetModuleFileNameW(NULL, exe, MAX_PATH * 4)) return 0;
    static wchar_t cmd[MAX_PATH * 12];
    // (the command line as it is, a --user-dir of it and its value taken out)
    wchar_t *line = GetCommandLineW();
    wchar_t *at = wcsstr(line, L"--user-dir");
    size_t keep = at ? (size_t)(at - line) : wcslen(line);
    wchar_t rest[MAX_PATH * 6];
    rest[0] = 0;
    if (at) {
        wchar_t *p = at + 10;
        while (*p == L' ' || *p == L'=') p++;
        if (*p == L'"') { p++; while (*p && *p != L'"') p++; if (*p) p++; }
        else while (*p && *p != L' ') p++;
        wcsncpy(rest, p, sizeof(rest) / sizeof(rest[0]) - 1);
        rest[sizeof(rest) / sizeof(rest[0]) - 1] = 0;
    }
    wchar_t head[MAX_PATH * 6];
    if (keep >= sizeof(head) / sizeof(head[0])) return 0;
    wcsncpy(head, line, keep);
    head[keep] = 0;
    swprintf(cmd, sizeof(cmd) / sizeof(cmd[0]), L"%ls --user-dir \"%ls\"%ls", head, dir, rest);
    SetEnvironmentVariableW(L"LBRA_PLAYER_CHOSEN", L"1");
    wchar_t work[MAX_PATH * 4];
    wcscpy(work, exe);
    wchar_t *slash = wcsrchr(work, L'\\');
    if (slash) *slash = 0;
    STARTUPINFOW si;
    ZeroMemory(&si, sizeof(si));
    si.cb = sizeof(si);
    PROCESS_INFORMATION pi;
    ZeroMemory(&pi, sizeof(pi));
    if (!CreateProcessW(exe, cmd, NULL, NULL, FALSE, 0, NULL, slash ? work : NULL, &si, &pi)) {
        Log_Warn("[racegame] the game could not be started again for the player's folder: error %lu", (unsigned long)GetLastError());
        return 0;
    }
    CloseHandle(pi.hThread);
    CloseHandle(pi.hProcess);
    Log_Info("[racegame] the game started again (pid %lu) for the player's folder %s", (unsigned long)pi.dwProcessId, userDirUtf8);
    return 1;
}

int RaceUpdate_Exists(const char *pathUtf8) {
    wchar_t path[MAX_PATH * 4];
    if (!Wide(pathUtf8, path, MAX_PATH * 4)) return 0;
    const DWORD attr = GetFileAttributesW(path);
    return attr != INVALID_FILE_ATTRIBUTES && !(attr & FILE_ATTRIBUTE_DIRECTORY);
}

int RaceUpdate_Spawn(const char *exeUtf8, const char *installDirUtf8, int manual) {
    wchar_t exe[MAX_PATH * 4], dir[MAX_PATH * 4], work[MAX_PATH * 4];
    if (!Wide(exeUtf8, exe, MAX_PATH * 4) || !Wide(installDirUtf8, dir, MAX_PATH * 4)) return 0;
    const DWORD attr = GetFileAttributesW(exe);
    if (attr == INVALID_FILE_ATTRIBUTES || (attr & FILE_ATTRIBUTE_DIRECTORY)) return 0;
    wcscpy(work, exe);
    wchar_t *slash = wcsrchr(work, L'\\');
    if (slash) *slash = 0;
    static wchar_t cmd[MAX_PATH * 10];
    swprintf(cmd, sizeof(cmd) / sizeof(cmd[0]), L"\"%ls\" --check-update \"%ls\" --wait-pid %lu%ls", exe, dir, (unsigned long)GetCurrentProcessId(),
             manual ? L" --manual" : L"");
    // (no STARTF_USESHOWWINDOW/SW_HIDE: the updater has no window of its own, and a hidden show state would hide the first one it opens --
    // its "Install it now?" question)
    STARTUPINFOW si;
    ZeroMemory(&si, sizeof(si));
    si.cb = sizeof(si);
    PROCESS_INFORMATION pi;
    ZeroMemory(&pi, sizeof(pi));
    TellLanguage();
    // (no handles handed down, no window, a process group of its own: it outlives the game, which it waits for)
    if (!CreateProcessW(exe, cmd, NULL, NULL, FALSE, CREATE_NO_WINDOW | CREATE_NEW_PROCESS_GROUP, NULL, slash ? work : NULL, &si, &pi)) {
        Log_Warn("[racegame] the updater could not be started (%s): error %lu", exeUtf8, (unsigned long)GetLastError());
        return 0;
    }
    CloseHandle(pi.hThread);
    CloseHandle(pi.hProcess);
    Log_Info("[racegame] the updater started (pid %lu): %s --check-update%s", (unsigned long)pi.dwProcessId, exeUtf8, manual ? " --manual" : "");
    return 1;
}

int RaceUpdate_Tool(const char *exeUtf8, const char *what, const char *folderUtf8) {
    wchar_t exe[MAX_PATH * 4], folder[MAX_PATH * 4], work[MAX_PATH * 4], verb[64];
    if (!Wide(exeUtf8, exe, MAX_PATH * 4) || !Wide(folderUtf8, folder, MAX_PATH * 4)) return 0;
    if (!MultiByteToWideChar(CP_UTF8, 0, what, -1, verb, 64)) return 0;
    const DWORD attr = GetFileAttributesW(exe);
    if (attr == INVALID_FILE_ATTRIBUTES || (attr & FILE_ATTRIBUTE_DIRECTORY)) return 0;
    wcscpy(work, exe);
    wchar_t *slash = wcsrchr(work, L'\\');
    if (slash) *slash = 0;
    static wchar_t cmd[MAX_PATH * 10];
    swprintf(cmd, sizeof(cmd) / sizeof(cmd[0]), L"\"%ls\" %ls \"%ls\"", exe, verb, folder);
    STARTUPINFOW si;
    ZeroMemory(&si, sizeof(si));
    si.cb = sizeof(si);
    PROCESS_INFORMATION pi;
    ZeroMemory(&pi, sizeof(pi));
    TellLanguage();
    if (!CreateProcessW(exe, cmd, NULL, NULL, FALSE, CREATE_NEW_PROCESS_GROUP, NULL, slash ? work : NULL, &si, &pi)) {
        Log_Warn("[racegame] %s %s could not be started: error %lu", exeUtf8, what, (unsigned long)GetLastError());
        return 0;
    }
    // (its window brought in front of the game's: started by the program in front, it may take the foreground)
    AllowSetForegroundWindow(pi.dwProcessId);
    CloseHandle(pi.hThread);
    CloseHandle(pi.hProcess);
    Log_Info("[racegame] %s %s started (pid %lu)", exeUtf8, what, (unsigned long)pi.dwProcessId);
    return 1;
}

// Tests: the console's window beside the game's (LBA2_CONSOLE_POS="x,y"), on the screen the tests are watched on. Under Windows Terminal the
// console's own window is a hidden stand-in: the terminal's is the one on the screen, its title the program's path.
static char s_exePath[MAX_PATH];
static int s_placeX, s_placeY;
static BOOL CALLBACK PlaceTerminal(HWND window, LPARAM) {
    char kind[64], title[MAX_PATH];
    GetClassNameA(window, kind, sizeof(kind));
    GetWindowTextA(window, title, sizeof(title));
    if (!strcmp(kind, "CASCADIA_HOSTING_WINDOW_CLASS") && strstr(title, s_exePath)) SetWindowPos(window, NULL, s_placeX, s_placeY, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
    return TRUE;
}

void RaceUpdate_PlaceConsole(void) {
    const char *placed = getenv("LBA2_CONSOLE_POS");
    if (!placed || sscanf(placed, "%d,%d", &s_placeX, &s_placeY) != 2) return;
    HWND console = GetConsoleWindow();
    if (console) SetWindowPos(console, NULL, s_placeX, s_placeY, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
    if (GetModuleFileNameA(NULL, s_exePath, sizeof(s_exePath))) EnumWindows(PlaceTerminal, 0);
}

int RaceUpdate_ClipboardImage(const unsigned char *rgb, int w, int h, const char *pngUtf8) {
    if (!rgb || w <= 0 || h <= 0) return 0;
    // (tests: LBA2_NO_CLIPBOARD set -- the clipboard is the person's at the machine; the PNG is saved all the same)
    const char *no = getenv("LBA2_NO_CLIPBOARD");
    if (no && *no && *no != '0') { Log_Info("[raceupdate] clipboard: a %d x %d picture -- left off it (LBA2_NO_CLIPBOARD)", w, h); return 1; }
    // (a window of its own to own it: with none EmptyClipboard leaves the clipboard no owner, and SetClipboardData is documented to fail
    // then; and another program may be holding it for a moment)
    static HWND owner = NULL;
    if (!owner) owner = CreateWindowExW(0, L"STATIC", L"", 0, 0, 0, 0, 0, HWND_MESSAGE, NULL, NULL, NULL);
    BOOL opened = FALSE;
    for (int tries = 0; tries < 20 && !opened; tries++) {
        opened = OpenClipboard(owner);
        if (!opened) Sleep(25);
    }
    if (!opened) { Log_Warn("[raceupdate] clipboard: it wouldn't open (error %lu)", (unsigned long)GetLastError()); return 0; }
    EmptyClipboard();
    int ok = 0;
    // the DIB: bottom row first, BGR, rows padded to four bytes
    const int stride = (w * 3 + 3) & ~3;
    HGLOBAL dib = GlobalAlloc(GMEM_MOVEABLE, sizeof(BITMAPINFOHEADER) + (SIZE_T)stride * h);
    if (dib) {
        BITMAPINFOHEADER *bi = (BITMAPINFOHEADER *)GlobalLock(dib);
        ZeroMemory(bi, sizeof(*bi));
        bi->biSize = sizeof(*bi); bi->biWidth = w; bi->biHeight = h; bi->biPlanes = 1; bi->biBitCount = 24; bi->biCompression = BI_RGB;
        bi->biSizeImage = (DWORD)stride * h;
        unsigned char *px = (unsigned char *)(bi + 1);
        for (int y = 0; y < h; y++) {
            const unsigned char *src = rgb + (size_t)(h - 1 - y) * w * 3;
            unsigned char *dst = px + (size_t)y * stride;
            for (int x = 0; x < w; x++) { dst[x * 3] = src[x * 3 + 2]; dst[x * 3 + 1] = src[x * 3 + 1]; dst[x * 3 + 2] = src[x * 3]; }
        }
        GlobalUnlock(dib);
        if (SetClipboardData(CF_DIB, dib)) ok = 1;
        else { Log_Warn("[raceupdate] clipboard: it refused the picture (error %lu)", (unsigned long)GetLastError()); GlobalFree(dib); }
    }
    // the PNG as it was saved
    wchar_t path[MAX_PATH * 4];
    if (pngUtf8 && pngUtf8[0] && Wide(pngUtf8, path, MAX_PATH * 4)) {
        HANDLE f = CreateFileW(path, GENERIC_READ, FILE_SHARE_READ, NULL, OPEN_EXISTING, 0, NULL);
        if (f != INVALID_HANDLE_VALUE) {
            const DWORD size = GetFileSize(f, NULL);
            HGLOBAL png = size != INVALID_FILE_SIZE && size > 0 ? GlobalAlloc(GMEM_MOVEABLE, size) : NULL;
            if (png) {
                DWORD got = 0;
                void *p = GlobalLock(png);
                const BOOL read = ReadFile(f, p, size, &got, NULL);
                GlobalUnlock(png);
                const UINT format = RegisterClipboardFormatW(L"PNG");
                if (!read || got != size || !format || !SetClipboardData(format, png)) GlobalFree(png);
            }
            CloseHandle(f);
        }
    }
    CloseClipboard();
    Log_Info("[raceupdate] clipboard: a %d x %d picture%s", w, h, ok ? "" : " -- not put there");
    return ok;
}

#else
int RaceUpdate_Relaunch(const char *) { return 0; }

void RaceUpdate_PlaceConsole(void) {}

int RaceUpdate_Tested(void) { return 0; }

int RaceUpdate_OneCopy(const char *userDirUtf8) {
    (void)userDirUtf8;
    return 1;
}

int RaceUpdate_Beside(void) { return 0; }

int RaceUpdate_ClipboardImage(const unsigned char *rgb, int w, int h, const char *pngUtf8) {
    (void)rgb; (void)w; (void)h; (void)pngUtf8;
    return 0;
}

int RaceUpdate_Exists(const char *pathUtf8) {
    (void)pathUtf8;
    return 0;
}

int RaceUpdate_Spawn(const char *exeUtf8, const char *installDirUtf8, int manual) {
    (void)exeUtf8;
    (void)installDirUtf8;
    (void)manual;
    return 0;
}

int RaceUpdate_Tool(const char *exeUtf8, const char *what, const char *folderUtf8) {
    (void)exeUtf8;
    (void)what;
    (void)folderUtf8;
    return 0;
}

#endif
