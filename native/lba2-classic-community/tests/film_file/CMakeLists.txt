# (the decoder is built only with the films' backend: LIB386/CMakeLists.txt)
if(NOT TARGET plmpeg)
    return()
endif()

add_executable(test_film_file test_film_file.cpp
    ${CMAKE_SOURCE_DIR}/SOURCES/FILM_FILE.CPP
    # FILES.CPP with what its reading side links to, as tests/hqfile has it.
    ${CMAKE_SOURCE_DIR}/LIB386/SYSTEM/FILES.CPP
    ${CMAKE_SOURCE_DIR}/LIB386/SYSTEM/ZIPREAD.CPP
    ${CMAKE_SOURCE_DIR}/LIB386/SYSTEM/DISCIMG.CPP
    ${CMAKE_SOURCE_DIR}/LIB386/SYSTEM/ISO9660.CPP
    ${CMAKE_SOURCE_DIR}/LIB386/SYSTEM/LOADSAVE.CPP
    ${CMAKE_SOURCE_DIR}/LIB386/SYSTEM/LOGPRINT.CPP
    ${CMAKE_SOURCE_DIR}/LIB386/SYSTEM/LOG.CPP)

target_include_directories(test_film_file PRIVATE
    ${CMAKE_SOURCE_DIR}/SOURCES
    ${CMAKE_SOURCE_DIR}/LIB386/H
)

target_link_libraries(test_film_file PRIVATE plmpeg)

target_compile_definitions(test_film_file PRIVATE
    LBA_LOG_NO_PLATFORM
    FILM_FIXTURES="${CMAKE_CURRENT_SOURCE_DIR}/"
)

set_target_properties(test_film_file PROPERTIES CXX_STANDARD 11)

add_test(NAME test_film_file COMMAND test_film_file)

register_host_test(test_film_file)
