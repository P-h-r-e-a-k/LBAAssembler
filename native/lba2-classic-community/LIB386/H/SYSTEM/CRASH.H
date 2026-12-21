#ifndef LIB_SYSTEM_CRASH
#define LIB_SYSTEM_CRASH

#include <SYSTEM/ADELINE_TYPES.H>

#ifdef __cplusplus
extern "C" {
#endif

/* Native crash reports. When the process dies on a fatal signal or an unhandled
 * exception, a block of lines starting with "CRASH " is appended to the log: the
 * signal, the build, the registers, the game state registered below, and the
 * frames as module+offset with each module's build identity. A maintainer turns
 * the offsets into function names with the matching build's symbols.
 *
 * The report never changes how the process dies. Its handler hands the signal or
 * exception back to whatever was installed before it, so the exit status, the
 * platform's own crash report, sanitizer reports and debuggers see the crash as
 * if the handler were not there. */

/* Installs the handler for this process. logPath is the log the block is appended
 * to, opened once here; version and commit name the build. Call once, after the
 * log exists. A crash before this writes nothing. */
void Crash_Install(const char *logPath, const char *version, const char *commit);

/* Gives the calling thread an alternate signal stack, so a stack overflow on it
 * still writes a block: a handler cannot run on a stack that has no room left. Call
 * at the top of a thread the engine runs code on, or on each entry to a callback
 * a library thread runs; after the first call on a thread it costs a thread-local
 * read. The stack is freed when the thread exits, and a thread that already has
 * one, from a sanitizer or the C library, keeps it. */
void Crash_PrepareThread(void);

/* The hang watch (Windows; elsewhere this does nothing). The event pump calls this each time round on the main thread
 * (SYSTEM/EVENTS.CPP ManageEvents). When it has not come for 8 seconds -- Windows calls the window "not responding" after 5 --
 * a block of "CRASH" lines titled "==== hang ====" is appended to the log: the main thread's frames, then every other
 * thread's, each taken with that thread stopped for a moment. Windows' own report of a hung program names none of it.
 * Once more at 30 seconds, the main thread alone (a wait stays put, a loop moves), and "CRASH answered again after" when
 * the pump comes round again. Off with LBA2_HANG_WATCH=0, and while a debugger is attached. (The user's game froze under
 * the parade driver's line, LBRA #36, 2026-12-15: Windows logged "stopped interacting with Windows and was closed", the
 * game's log nothing.) */
void Crash_Heartbeat(void);

/* Adds one field to the block's state lines: size bytes (1, 2, 4 or 8) read at
 * address when the block is written, printed as name=value. Fields added one after
 * another under the same name print as one, name=a,b,c. The handler reads the
 * bytes and follows no pointer, so address must stay valid for the whole run, as a
 * global does, and name must be a string that lives as long. Call from the thread
 * that installed, before a crash can matter; there is no removal. */
void Crash_AddState(const char *name, const void *address, U32 size, S32 isSigned);

/* Adds a trail to the block: a ring of `slots` texts of slotSize bytes each, in
 * buffer, whose writer counts every text it starts in *head (the next goes to
 * slot *head % slots). The block prints the filled slots oldest first, one
 * "CRASH trail <name> <n> <text>" line each, n counting from the first text ever
 * written. Each text is read up to its NUL or slotSize bytes, whichever comes
 * first, and no pointer in it is followed, so a half-written text prints as
 * whatever bytes are there. A trail whose *head is 0 prints nothing. Like a state
 * field, buffer and head must stay valid for the whole run. (The OpenGL
 * renderer's last operations and its driver: GL/RENDER_GL.CPP.) */
void Crash_AddTrail(const char *name, const char *buffer, U32 slotSize, U32 slots, const volatile U32 *head);

#ifdef __cplusplus
}
#endif

#endif /* LIB_SYSTEM_CRASH */
