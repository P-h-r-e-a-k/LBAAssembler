# The game's words in six languages (SOURCES/RACETX.TXT): every line the engine gives a display by name has its row, the rows have
# their six columns and the same % fields in each, and the table built into the engine is the file's (LBA Assembler's
# tools/RaceTx/racetx.py check). A line added in English only fails here.
find_package(Python3 COMPONENTS Interpreter)
if(Python3_Interpreter_FOUND AND EXISTS "${CMAKE_SOURCE_DIR}/../../tools/RaceTx/racetx.py")
    add_test(NAME test_racetx COMMAND ${Python3_EXECUTABLE} "${CMAKE_SOURCE_DIR}/../../tools/RaceTx/racetx.py" check)
endif()
