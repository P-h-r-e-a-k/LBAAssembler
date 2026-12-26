add_executable(test_film_picture test_film_picture.cpp ${CMAKE_SOURCE_DIR}/SOURCES/FILM_PICTURE.CPP)

target_include_directories(test_film_picture PRIVATE
    ${CMAKE_SOURCE_DIR}/SOURCES
)

set_target_properties(test_film_picture PROPERTIES CXX_STANDARD 11)

add_test(NAME test_film_picture COMMAND test_film_picture)

register_host_test(test_film_picture)
