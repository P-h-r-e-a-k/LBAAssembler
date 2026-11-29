# X87REAL.H's rounding under each x87 control word mode, built as LIB386/3D and LIB386/pol_work are
# (-fno-math-errno: lrintl emitted as one fistp in line). Header only, no retail data, no SDL.
add_executable(test_x87_round_mode test_x87_round_mode.cpp)

target_include_directories(test_x87_round_mode PRIVATE
    ${CMAKE_SOURCE_DIR}/LIB386/H
    ${CMAKE_SOURCE_DIR}/tests
)

target_compile_options(test_x87_round_mode PRIVATE $<$<CXX_COMPILER_ID:GNU,Clang,AppleClang>:-fno-math-errno>)

set_target_properties(test_x87_round_mode PROPERTIES CXX_STANDARD 11)

add_test(NAME test_x87_round_mode COMMAND test_x87_round_mode)

register_host_test(test_x87_round_mode)
