add_subdirectory(3DEXT)

# Windows resource file: icon + VERSIONINFO. Generated under
# ${CMAKE_BINARY_DIR}/packaging/ by configure_file in the root CMakeLists.txt.
if(WIN32)
    enable_language(RC)
endif()

set(EMBEDDED_LBA2_CFG_CPP ${CMAKE_BINARY_DIR}/SOURCES/embedded_lba2_cfg_data.cpp)
add_custom_command(
    OUTPUT ${EMBEDDED_LBA2_CFG_CPP}
    COMMAND ${CMAKE_COMMAND} "-DINPUT=${CMAKE_SOURCE_DIR}/SOURCES/LBA2.CFG"
            "-DOUTPUT=${EMBEDDED_LBA2_CFG_CPP}" -P
            ${CMAKE_SOURCE_DIR}/cmake/embed_lba2_cfg.cmake
    DEPENDS ${CMAKE_SOURCE_DIR}/SOURCES/LBA2.CFG ${CMAKE_SOURCE_DIR}/cmake/embed_lba2_cfg.cmake
    COMMENT "Embedding SOURCES/LBA2.CFG for default config fallback"
)

# General sources
set(SOURCES_FILES AMBIANCE.CPP BOOT_EXIT.CPP DISTRIB.CPP AUDIO_BALANCE.CPP AUDIO_CONSOLE.CPP ANIMTEX.CPP BEZIER.CPP BUILD_INFO.CPP BUGGY.CPP CHEATCOD.CPP CLI_ARGS.CPP COMPORTE.CPP CONFIG.CPP CONTROL.CPP CONTROL_PROTO.CPP CONTROL_SERVER.CPP CREDITS.CPP CREDITS_PARSE.CPP
        CONFIG_FILE.CPP CONFIG_OVERLAY.CPP CUTAWAY.CPP DART.CPP DEMO_SEED.CPP DIRECTORIES.CPP DISKFUNC.CPP EMBEDDED_CFG_WRITE.CPP EXIT_SCREEN.CPP EXTFOV.CPP EXTFUNC.CPP EXTRA.CPP FICHE.CPP FLOW.CPP FOCUS_PAUSE.CPP FOLLOWCAM.CPP FOLLOWCAM_COVER.CPP GAMEMENU.CPP GAMEMENU_MOUSE.CPP MOUSE_CAPTURE.CPP MENU_INPUT.CPP MENU_KEYNAV.CPP MENU_LABELS.CPP GERELIFE.CPP
        GERETRAK.CPP GLOBAL.CPP GRILLE.CPP HOLOBODY.CPP HOLOGLOB.CPP HOLOPLAN.CPP IMPACT.CPP INCRUST.CPP INITADEL.C
        INPUT.CPP INPUT_BINDINGS.CPP INTEXT.CPP INVENT.CPP ISOVIEW.CPP JOYSTICK.CPP LZSS.CPP MEM.CPP MESSAGE.CPP MUSIC.CPP OBJECT.CPP EDITOR_OVERLAY.CPP ARCADE.CPP POPTERM.CPP RACEMOD.CPP RACESKATE.CPP RACEGLIDE.CPP RACEAIM.CPP RACEDANCE.CPP RACEHENS.CPP RACESTEAM.CPP TALKTEST.CPP RACEGAME.CPP RACEUPDATE.CPP RACETX.CPP NETRACE.CPP NETUPNP.CPP FRAMEDUMP.CPP MAPPACK.CPP PATCH.CPP IMAGE_LOAD.CPP PERFTRACE.CPP PERSO.CPP
        RES_CATALOG.CPP RES_DISCOVERY.CPP RES_MENU.CPP RES_PICKER.CPP RES_SWITCH.CPP RENDER_SWITCH.CPP
        NEXTDOOR.CPP PLAYACF.CPP POF.CPP RAIN.CPP SNOW.CPP RECORD.CPP RECORD_FORMAT.CPP SCRIPT_BREAKPOINT.CPP SETTINGS.CPP SAVEGAME.CPP SAVEGAME_WIRE.CPP SAVEGAME_LOAD_BOUNDS.CPP SAVENAME_VALIDATION.CPP SAVEWRITER.CPP SCAN.CPP SCENEKEEP.CPP SORT.CPP TOUCH_INPUT.CPP VALIDPOS.CPP VERSION.CPP WAGON.CPP ZV.CPP)
# set(SOURCES_FILES_ASM COMPRESS.ASM FIRE.ASM FLOW_A.ASM FUNC.ASM GRILLE_A.ASM PLASMA.ASM)
#set(SOURCES_FILES_ASM_EXCLUDED COPY.ASM)
set(SOURCES_FILES_ASM COMPRESS.CPP FIRE.CPP FLOW_A.CPP FUNC.CPP GRILLE_A.CPP PLASMA.CPP)

# Online races: netkit, C++11 for its <chrono>, the engine being C++98
add_library(netkit STATIC NET/netkit.cpp)
set_target_properties(netkit PROPERTIES CXX_STANDARD 11 CXX_STANDARD_REQUIRED ON)
if (WIN32)
    target_link_libraries(netkit PUBLIC ws2_32)
endif()

# The arcade's Encounter HD (Mickael "Dbug" Pointier's Oric game, ported natively with his permission): C++17 for its thread; the
# engine talks to it through ENCOUNTER/ENCAPI.H alone. Never part of any upstream contribution.
# (each module's file joins the list once it is ported and checked against his original)
set(ENCOUNTER_SOURCES ENCOUNTER/ENCAPI.CPP ENCOUNTER/ENCMACHINE.CPP ENCOUNTER/ENCSCREEN.CPP ENCOUNTER/ENCRUN.CPP ENCOUNTER/ENCKERNEL.CPP
    ENCOUNTER/ENCGAME.CPP ENCOUNTER/ENCSTREAM.CPP ENCOUNTER/ENCDISPLAY.CPP ENCOUNTER/ENCAUDIO.CPP ENCOUNTER/ENCKING.CPP
    ENCOUNTER/ENCSPLASH.CPP ENCOUNTER/ENCINTRO.CPP ENCOUNTER/ENCOUTRO.CPP)
add_library(encounter STATIC ${ENCOUNTER_SOURCES})
set_target_properties(encounter PROPERTIES CXX_STANDARD 17 CXX_STANDARD_REQUIRED ON)
target_include_directories(encounter PRIVATE ${CMAKE_CURRENT_SOURCE_DIR} ${CMAKE_CURRENT_SOURCE_DIR}/ENCOUNTER)
find_package(Threads REQUIRED)
target_link_libraries(encounter PUBLIC Threads::Threads)

# Popcorn (Christophe Lacaze & Frederick Raynal, LACRAL software, 1988/1997), LBA2's hidden game on Otringal's tower terminal:
# its program translated routine by routine into C++ (POPCORN/POPCODE.CPP, generated) on a PC of its own (POPMACHINE), C++17
# for its thread; the engine talks to it through POPCORN/POPAPI.H alone. Never part of any upstream contribution.
add_library(popcorn STATIC POPCORN/POPAPI.CPP POPCORN/POPMACHINE.CPP POPCORN/POPCODE.CPP POPCORN/POPTEXT.CPP
    POPCORN/POPTEXTDATA.CPP)
set_target_properties(popcorn PROPERTIES CXX_STANDARD 17 CXX_STANDARD_REQUIRED ON)
target_include_directories(popcorn PRIVATE ${CMAKE_CURRENT_SOURCE_DIR}/POPCORN)
target_link_libraries(popcorn PUBLIC Threads::Threads)

# The arcade's own games (the maze, the shooter, the mine game, the whack game): C++17, the engine talks to them through ARCGAMES/ARCGAME.H alone
# (ARCGAMES/HOST is their test program, built on its own). Never part of any upstream contribution.
file(GLOB ARCGAMES_SOURCES CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/ARCGAMES/*.CPP)
add_library(arcgames STATIC ${ARCGAMES_SOURCES})
set_target_properties(arcgames PROPERTIES CXX_STANDARD 17 CXX_STANDARD_REQUIRED ON)
target_include_directories(arcgames PRIVATE ${CMAKE_CURRENT_SOURCE_DIR}/ARCGAMES)
target_link_libraries(arcgames PUBLIC Threads::Threads)

# Windows specific sources (JOYSTICK.CPP moved to general sources — SDL3 gamepad API is portable)
set(SOURCES_FILES_WIN)

# DOS specific sources
set(SOURCES_FILES_DOS CRITICAL.CPP HERCULE.CPP)
set(SOURCES_FILES_ASM_DOS DEC_XCF.ASM HERCUL_A.ASM KEYB.ASM)

list(APPEND SOURCES_FILES CONSOLE/CONSOLE_CMD.CPP)
list(APPEND SOURCES_FILES ASSET_PREFLIGHT.CPP)
if(WIN32)
    list(APPEND SOURCES_FILES_WIN ${CMAKE_BINARY_DIR}/packaging/lba2cc.rc)
endif()

# On macOS, the .icns icon goes inside the .app's Contents/Resources/ via
# the MACOSX_PACKAGE_LOCATION property below. Adding it to the source list
# makes CMake aware of the dependency so the .app rebuilds when the icon
# is regenerated.
set(SOURCES_FILES_MACOS "")
if(APPLE)
    list(APPEND SOURCES_FILES_MACOS
         ${CMAKE_BINARY_DIR}/packaging/${LBA2_DESKTOP_ID}.icns)
endif()

# Renderer host support library. It carries the engine/resource runtime used by
# the renderer but deliberately excludes PERSO.CPP and the playable main loop.
set(RENDERER_ENGINE_SOURCES ${SOURCES_FILES} RENDERER_STUBS.CPP RENDERER_BOOT.CPP)
list(REMOVE_ITEM RENDERER_ENGINE_SOURCES PERSO.CPP)
add_library(lba2_renderer_engine STATIC ${RENDERER_ENGINE_SOURCES} ${SOURCES_FILES_ASM} ${EMBEDDED_LBA2_CFG_CPP})
target_include_directories(lba2_renderer_engine PRIVATE ${CMAKE_BINARY_DIR} ${CMAKE_SOURCE_DIR}/CONSOLE ../LIB386/H)
target_compile_definitions(lba2_renderer_engine PRIVATE ONE_GAME_DIRECTORY LBA_GAME CDROM USE_MVIDEO_NULL USE_SOUND_NULL LBA2_RENDERER_HOST)
target_link_libraries(lba2_renderer_engine PUBLIC 3dext console 3D ail ani fio obj poly svg sys gpur gly gs3 netkit encounter arcgames popcorn)
if(TARGET lba2_renderer)
    target_link_libraries(lba2_renderer PUBLIC lba2_renderer_engine)
    add_dependencies(lba2_renderer lba2_renderer_engine)
endif()

# On Android the game is built as a shared library (.so) loaded by SDL3's Java
# Activity wrapper. On all other platforms it is a standalone executable.
if(ANDROID)
    add_library(${LBA2_EXECUTABLE_NAME} SHARED ${SOURCES_FILES} ${SOURCES_FILES_ASM} ${SOURCES_FILES_WIN} ${SOURCES_FILES_MACOS} ${EMBEDDED_LBA2_CFG_CPP})
    # The APK ships the library as libmain.so, the name SDL's activity loads, and a
    # tombstone names a library by its SONAME. Matching them lets a tombstone and
    # the engine's crash block name the same module.
    set_target_properties(${LBA2_EXECUTABLE_NAME} PROPERTIES NO_SONAME ON)
    target_link_options(${LBA2_EXECUTABLE_NAME} PRIVATE -Wl,-soname,libmain.so)
else()
    add_executable(${LBA2_EXECUTABLE_NAME} ${SOURCES_FILES} ${SOURCES_FILES_ASM} ${SOURCES_FILES_WIN} ${SOURCES_FILES_MACOS} ${EMBEDDED_LBA2_CFG_CPP})
endif()
target_sources(${LBA2_EXECUTABLE_NAME} PRIVATE $<TARGET_OBJECTS:lba2_platform_entry>)

# macOS .app bundle metadata: marks the target as a bundled .app, points
# at the configured Info.plist, and routes the .icns to Contents/Resources/.
# Without MACOSX_BUNDLE the binary would be a bare executable in
# build/SOURCES/, not a launchable .app.
#
# OUTPUT_NAME drives both the bundle directory name (<OUTPUT_NAME>.app) and
# the inner Mach-O filename. We want them to diverge: the bundle is the
# user-facing display name ("LBA2 Classic Community.app" — what Finder
# shows on disk), while the inner binary stays as the terse executable
# name ("lba2cc" — what CLI users invoke and what CFBundleExecutable points
# at). CMake has no single property that splits these, so we set
# OUTPUT_NAME to the product name and rename the inner binary back to
# LBA2_EXECUTABLE_NAME with a POST_BUILD step (ordered before codesign so
# the signature covers the final layout).
if(APPLE)
    set_target_properties(${LBA2_EXECUTABLE_NAME} PROPERTIES
        MACOSX_BUNDLE TRUE
        MACOSX_BUNDLE_INFO_PLIST ${CMAKE_BINARY_DIR}/packaging/Info.plist
        OUTPUT_NAME ${LBA2_PRODUCT_NAME})
    set_source_files_properties(
        ${CMAKE_BINARY_DIR}/packaging/${LBA2_DESKTOP_ID}.icns
        PROPERTIES MACOSX_PACKAGE_LOCATION Resources)
    add_dependencies(${LBA2_EXECUTABLE_NAME} lba2_icns)

    # Rename Contents/MacOS/<product-name> → Contents/MacOS/<exe-name>.
    # CFBundleExecutable in Info.plist already points at LBA2_EXECUTABLE_NAME,
    # so after the rename macOS launches the renamed file correctly.
    add_custom_command(TARGET ${LBA2_EXECUTABLE_NAME} POST_BUILD
        COMMAND ${CMAKE_COMMAND} -E rename
                $<TARGET_FILE:${LBA2_EXECUTABLE_NAME}>
                $<TARGET_BUNDLE_CONTENT_DIR:${LBA2_EXECUTABLE_NAME}>/MacOS/${LBA2_EXECUTABLE_NAME}
        COMMENT "Renaming inner binary to ${LBA2_EXECUTABLE_NAME}"
        VERBATIM)

    # Ad-hoc codesign the .app post-build. Apple Silicon (macOS 11+) refuses
    # to launch unsigned binaries — Gatekeeper reports the app as "damaged"
    # and offers only "Move to Bin" as a remedy, even though the binary is
    # fine. The `-` identity is an ad-hoc self-attestation (no Apple
    # Developer account required); it gets the .app past the on-load
    # signature check while we wait for real Developer ID + notarization
    # to land. --deep covers any nested frameworks (none today, but
    # future-proof for when SDL3 might ship as a bundled .dylib).
    add_custom_command(TARGET ${LBA2_EXECUTABLE_NAME} POST_BUILD
        COMMAND codesign --force --deep --sign -
                $<TARGET_BUNDLE_DIR:${LBA2_EXECUTABLE_NAME}>
        COMMENT "Ad-hoc codesigning ${LBA2_PRODUCT_NAME}.app"
        VERBATIM)

    # A Mach-O binary carries no DWARF: dsymutil collects it from the object files
    # the link read. With LTO those are temporaries the linker deletes, and the dSYM
    # comes out empty unless the linker is told to keep them.
    if(LBA2_RELEASE_SYMBOLS)
        target_link_options(${LBA2_EXECUTABLE_NAME} PRIVATE
            "-Wl,-object_path_lto,${CMAKE_CURRENT_BINARY_DIR}/${LBA2_EXECUTABLE_NAME}-lto")
    endif()
endif()
# GCC LTO mis-infers T_PLASMA::data_start size when ptrc writes into Malloc tail (see ANIMTEX.CPP plasma case).
if(CMAKE_CXX_COMPILER_ID STREQUAL "GNU")
  set_source_files_properties(ANIMTEX.CPP PROPERTIES COMPILE_OPTIONS "-Wno-stringop-overflow")
  target_link_options(${LBA2_EXECUTABLE_NAME} PRIVATE "-Wno-stringop-overflow")
endif()
add_subdirectory(CONSOLE)
target_link_libraries(${LBA2_EXECUTABLE_NAME} PRIVATE console)
target_include_directories(${LBA2_EXECUTABLE_NAME} PRIVATE ${CMAKE_CURRENT_SOURCE_DIR}/CONSOLE)
# Explicit order matters for GNU static linking: poly references RoundType/ROUND in libsys (UTILS.CPP);
# sys must follow poly. (Transitive deps from 3dext alone order sys before poly and break -m32 links.)
target_link_libraries(${LBA2_EXECUTABLE_NAME} PRIVATE 3dext 3D ail ani fio obj poly svg sys gpur gly gs3 lba2_platform netkit encounter arcgames popcorn)
# The GL renderer core is always built (DEFINES/OFF picks stubs in
# LIB386/GL/RENDER_GL.CPP), so the engine always links it. USE_GPURENDERER
# selects the parts of SOURCES that are GPU-specific (boot path, menu rows,
# terrain hook call sites) — a GPURENDERER=OFF build compiles them out and
# the runtime renderer state stays 0.
if(GPURENDERER)
    target_compile_definitions(${LBA2_EXECUTABLE_NAME} PRIVATE USE_GPURENDERER)
endif ()
if (WIN32)
    target_link_libraries(${LBA2_EXECUTABLE_NAME} PRIVATE gdi32 user32 ddraw winmm kernel32)
    if (LBA2_CONTROL_SERVER)
        # Winsock, for --listen. Only linked when the socket is compiled in, so a
        # normal Windows build keeps exactly the dependencies it had.
        target_link_libraries(${LBA2_EXECUTABLE_NAME} PRIVATE ws2_32)
    endif()
    if(LBA2_LINK_STATIC AND CMAKE_CXX_COMPILER_ID MATCHES "GNU|Clang")
        # Fold the GCC C++ runtime into the binary so the released .exe has
        # no MSYS2/MinGW DLL dependencies (libstdc++-6.dll, libgcc_s_seh-1.dll,
        # libwinpthread-1.dll). Combined with -DLBA2_LINK_STATIC=ON also
        # statically linking SDL3, the result is a single self-contained .exe.
        target_link_options(${LBA2_EXECUTABLE_NAME} PRIVATE
            -static-libstdc++ -static-libgcc -static)
    endif()
endif ()

# Optional: polygon recording support for ASM-vs-CPP testing
# (option declared in top-level CMakeLists.txt)
if(ENABLE_POLY_RECORDING)
  target_link_libraries(${LBA2_EXECUTABLE_NAME} PRIVATE snapshot)
  target_compile_definitions(${LBA2_EXECUTABLE_NAME} PRIVATE ENABLE_POLY_RECORDING)
endif()

# Ensure VERSION_GENERATED.h is up-to-date before any TU including
# BUILD_INFO.h is compiled. The lba2_version_gen target is declared in
# cmake/git_version.cmake and runs the write_version.cmake script.
add_dependencies(${LBA2_EXECUTABLE_NAME} lba2_version_gen)

# Put libsmacker before LIB386/H so <smacker.h> resolves to libsmacker on case-insensitive FS (e.g. macOS)
target_include_directories(${LBA2_EXECUTABLE_NAME} PRIVATE
        ${CMAKE_BINARY_DIR}
        $<$<STREQUAL:${MVIDEO_BACKEND},smacker>:${CMAKE_SOURCE_DIR}/LIB386/libsmacker>
        ../LIB386/H)
target_compile_definitions(${LBA2_EXECUTABLE_NAME} PRIVATE ONE_GAME_DIRECTORY LBA_GAME CDROM
        $<$<STREQUAL:${MVIDEO_BACKEND},null>:USE_MVIDEO_NULL>
        $<$<STREQUAL:${MVIDEO_BACKEND},smacker>:USE_MVIDEO_SMACKER>)
if(MVIDEO_BACKEND STREQUAL "smacker")
  target_sources(${LBA2_EXECUTABLE_NAME} PRIVATE VIDEO_SOURCE.CPP FILM_FILE.CPP FILM_PICTURE.CPP)
  target_link_libraries(${LBA2_EXECUTABLE_NAME} PRIVATE libsmacker plmpeg video_audio_resample)
  # A 1920x1080 film's pictures are scaled and coloured here, 15 to 30 a second, in a debug build too.
  if(NOT MSVC)
    set_source_files_properties(FILM_PICTURE.CPP PROPERTIES COMPILE_OPTIONS -O3)
  endif()
endif()

# Configure all ASM files to be recognized as such (workaround for bug where .ASM uppercase extension is not recognized)
# foreach (FILE_ASM IN LISTS SOURCES_FILES_ASM SOURCES_FILES_ASM_DOS)
#     set_source_files_properties(${FILE_ASM} PROPERTIES LANGUAGE ASM_MASM)
# endforeach ()

# Source files in folder but not used on CMakeScript:
# - DEC.ASM
# - MESSTWIN.CPP (Commented on source file "GERELIFE.CPP")
