add_executable(test_save_writer test_save_writer.cpp
    ${CMAKE_SOURCE_DIR}/SOURCES/SAVEWRITER.CPP)

target_include_directories(test_save_writer PRIVATE
    ${CMAKE_SOURCE_DIR}/SOURCES
    ${CMAKE_SOURCE_DIR}/LIB386/H
)

target_link_libraries(test_save_writer PRIVATE sys SDL3::SDL3)

set_target_properties(test_save_writer PROPERTIES CXX_STANDARD 11)

add_test(NAME test_save_writer COMMAND test_save_writer)

register_host_test(test_save_writer)
