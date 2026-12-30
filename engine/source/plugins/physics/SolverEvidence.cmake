# Inspect the actual MSVC map. Only digests leave the build tree.
if(NOT ((MASK STREQUAL "1" AND SOLVER STREQUAL "box2d" AND WORLD STREQUAL "2") OR
        (MASK STREQUAL "2" AND SOLVER STREQUAL "Jolt" AND WORLD STREQUAL "3")))
    message(FATAL_ERROR "Invalid standalone solver recipe")
endif()
file(READ "${MAP}" contents)
string(TOLOWER "${contents}" lower)
if(MASK STREQUAL "1")
    set(forbidden "jolt")
    set(other "3")
else()
    set(forbidden "box2d")
    set(other "2")
endif()
get_filename_component(library "${LIB}" NAME_WE)
string(TOLOWER "${library}" wanted)
if(NOT lower MATCHES "physicsworld${WORLD}d[.](cpp[.])?obj" OR
   NOT lower MATCHES "${wanted}([.]lib)?:[^ \r\n]+[.]obj" OR
   lower MATCHES "physicsworld${other}d[.](cpp[.])?obj" OR
   lower MATCHES "${forbidden}d?([.]lib)?:[^ \r\n]+[.]obj")
    message(FATAL_ERROR "Wrong numerical objects in ${MAP}")
endif()
foreach(key IN ITEMS DLL MAP LIB ENTRY IMPLEMENTATION)
    file(SHA256 "${${key}}" "${key}_hash")
endforeach()
set(proof "{\"Schema\":1,\"Mask\":${MASK},\"Abi\":1,\"Minor\":${MINOR},\"Solver\":\"${SOLVER}\",\"Implementation\":\"PhysicsWorld${WORLD}D.cpp\",\"Compiler\":\"${COMPILER}\",\"Configuration\":\"${CONFIG}\",\"PluginSha256\":\"${ENTRY_hash}\",\"WorldSha256\":\"${IMPLEMENTATION_hash}\",\"LibrarySha256\":\"${LIB_hash}\",\"MapSha256\":\"${MAP_hash}\",\"Sha256\":\"${DLL_hash}\"}")
file(WRITE "${OUTPUT}" "${proof}")
