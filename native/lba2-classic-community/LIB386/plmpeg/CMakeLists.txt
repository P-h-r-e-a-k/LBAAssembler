add_library(plmpeg STATIC plmpeg.c)
target_include_directories(plmpeg PUBLIC ${CMAKE_CURRENT_SOURCE_DIR})
target_compile_definitions(plmpeg PUBLIC PLM_NO_STDIO)
# A 1920x1080 picture is decoded between two frames, in a debug build too.
if(NOT MSVC)
  target_compile_options(plmpeg PRIVATE -O3 -w)
endif()
