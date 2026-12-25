# Blend tables for the optional texture filter: pure data in, data out, with no
# ASM counterpart, so it belongs to the host suite rather than the equivalence
# one.
add_executable(test_polyfilt
    test_polyfilt.cpp
    ${CMAKE_SOURCE_DIR}/LIB386/pol_work/POLYFILT.CPP
)

target_include_directories(test_polyfilt PRIVATE
    ${CMAKE_SOURCE_DIR}/LIB386/H
)

set_target_properties(test_polyfilt PROPERTIES CXX_STANDARD 11)

add_test(NAME test_polyfilt COMMAND test_polyfilt)

register_host_test(test_polyfilt)

# The dither on the shade row (gfx_dither), in the four fillers that have it: a light on a row stays flat, and a slope of light
# keeps its mean (upstream #500).
add_executable(test_gouraud_dither test_gouraud_dither.cpp)
target_include_directories(test_gouraud_dither PRIVATE
    ${CMAKE_SOURCE_DIR}/LIB386/H
    ${CMAKE_SOURCE_DIR}/tests
)
target_link_libraries(test_gouraud_dither PRIVATE poly svg sys)
set_target_properties(test_gouraud_dither PROPERTIES CXX_STANDARD 11)
add_test(NAME test_gouraud_dither COMMAND test_gouraud_dither)
register_host_test(test_gouraud_dither)
