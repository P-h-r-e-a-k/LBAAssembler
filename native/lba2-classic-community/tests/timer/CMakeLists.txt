add_executable(test_timer_lock_window test_timer_lock_window.cpp
    ${CMAKE_SOURCE_DIR}/LIB386/SYSTEM/TIMER.CPP)

target_include_directories(test_timer_lock_window PRIVATE
    ${CMAKE_SOURCE_DIR}/LIB386/H
)

target_link_libraries(test_timer_lock_window PRIVATE lba2_platform SDL3::SDL3)

set_target_properties(test_timer_lock_window PROPERTIES CXX_STANDARD 11)

add_test(NAME test_timer_lock_window COMMAND test_timer_lock_window)

register_host_test(test_timer_lock_window)

# Fixed simulation-timestep scheduler (issue #358).
add_executable(test_fixed_step test_fixed_step.cpp
    ${CMAKE_SOURCE_DIR}/LIB386/SYSTEM/TIMER.CPP)

target_include_directories(test_fixed_step PRIVATE
    ${CMAKE_SOURCE_DIR}/LIB386/H
)

target_link_libraries(test_fixed_step PRIVATE lba2_platform SDL3::SDL3)

set_target_properties(test_fixed_step PROPERTIES CXX_STANDARD 11)

add_test(NAME test_fixed_step COMMAND test_fixed_step)

register_host_test(test_fixed_step)

# The game clock while the window is in the background: paused (dropping the time away) or kept running.
add_executable(test_focus_pause test_focus_pause.cpp
    ${CMAKE_SOURCE_DIR}/LIB386/SYSTEM/TIMER.CPP)

target_include_directories(test_focus_pause PRIVATE
    ${CMAKE_SOURCE_DIR}/LIB386/H
)

target_link_libraries(test_focus_pause PRIVATE lba2_platform SDL3::SDL3)

set_target_properties(test_focus_pause PROPERTIES CXX_STANDARD 11)

add_test(NAME test_focus_pause COMMAND test_focus_pause)

register_host_test(test_focus_pause)

# The game clock while a script is paused at a breakpoint: held still, the paused time dropped on the run.
add_executable(test_breakpoint_clock test_breakpoint_clock.cpp
    ${CMAKE_SOURCE_DIR}/SOURCES/SCRIPT_BREAKPOINT.CPP
    ${CMAKE_SOURCE_DIR}/LIB386/SYSTEM/TIMER.CPP
    ${CMAKE_SOURCE_DIR}/LIB386/SYSTEM/LOG.CPP
    ${CMAKE_SOURCE_DIR}/LIB386/PLATFORM/PLATFORM.CPP)

target_include_directories(test_breakpoint_clock PRIVATE
    ${CMAKE_SOURCE_DIR}/LIB386/H
    ${CMAKE_SOURCE_DIR}/SOURCES
)

# The breakpoint's log lines go through the structured log core (LOG.CPP), without the SDL_Log spine.
target_compile_definitions(test_breakpoint_clock PRIVATE LBA_LOG_NO_PLATFORM)

target_link_libraries(test_breakpoint_clock PRIVATE lba2_platform SDL3::SDL3)

set_target_properties(test_breakpoint_clock PROPERTIES CXX_STANDARD 11)

add_test(NAME test_breakpoint_clock COMMAND test_breakpoint_clock)

register_host_test(test_breakpoint_clock)

# The game clock over a stalled machine: one long gap banked in part, the rest dropped and counted.
add_executable(test_stall test_stall.cpp
    ${CMAKE_SOURCE_DIR}/LIB386/SYSTEM/TIMER.CPP)

target_include_directories(test_stall PRIVATE
    ${CMAKE_SOURCE_DIR}/LIB386/H
)

target_link_libraries(test_stall PRIVATE lba2_platform SDL3::SDL3)

set_target_properties(test_stall PROPERTIES CXX_STANDARD 11)

add_test(NAME test_stall COMMAND test_stall)

register_host_test(test_stall)
