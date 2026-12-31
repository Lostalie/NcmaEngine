cmake_minimum_required(VERSION 3.20)
project(NcmaAndroidPhysics LANGUAGES CXX)
if(NOT ANDROID OR NOT ANDROID_ABI MATCHES "^(arm64-v8a|x86_64)$")
    message(FATAL_ERROR "Use the Android NDK for arm64-v8a or x86_64")
endif()

# Build the same 3D solver and ABI as the Jolt-only Windows Player. No desktop
# tooling, sample apps, Box2D, AVX or host-specific CPU tuning in this library.
set(root "${CMAKE_CURRENT_SOURCE_DIR}/../../..")
set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_POSITION_INDEPENDENT_CODE ON)
set(CMAKE_CXX_VISIBILITY_PRESET hidden)
set(CMAKE_VISIBILITY_INLINES_HIDDEN ON)
foreach(flag BUILD_SHARED_LIBS USE_ASSERTS GENERATE_DEBUG_SYMBOLS OVERRIDE_CXX_FLAGS
        INTERPROCEDURAL_OPTIMIZATION FLOATING_POINT_EXCEPTIONS_ENABLED ENABLE_ALL_WARNINGS
        DEBUG_RENDERER_IN_DEBUG_AND_RELEASE PROFILER_IN_DEBUG_AND_RELEASE ENABLE_INSTALL
        USE_SSE4_1 USE_SSE4_2 USE_AVX USE_AVX2 USE_AVX512 USE_F16C USE_FMADD USE_LZCNT USE_TZCNT)
    set(${flag} OFF CACHE BOOL "" FORCE)
endforeach()
add_subdirectory("${root}/engine/sdk/JoltPhysics/Build" Jolt EXCLUDE_FROM_ALL)
add_library(NcmaPhysics SHARED
    "${root}/engine/source/plugins/physics/PhysicsPlugin.cpp"
    "${root}/engine/source/runtime/physics/runtime/PhysicsWorld3D.cpp")
target_include_directories(NcmaPhysics PRIVATE
    "${root}/engine/source/plugins" "${root}/engine/source/runtime")
target_include_directories(NcmaPhysics SYSTEM PRIVATE "${root}/engine/sdk/eigen")
target_compile_definitions(NcmaPhysics PRIVATE NCMA_PHYSICS_PLAYER_VARIANT NCMA_SOLVER_MASK=2)
target_compile_features(NcmaPhysics PRIVATE cxx_std_20)
target_compile_options(NcmaPhysics PRIVATE -fexceptions)
target_link_libraries(NcmaPhysics PRIVATE Jolt)
target_link_options(NcmaPhysics PRIVATE -Wl,--no-undefined -Wl,-z,max-page-size=16384 -Wl,--exclude-libs,ALL -Wl,-s)

# Same pose ABI used by the desktop character player, separate from the solver.
add_library(NcmaAnimationKernel SHARED "${root}/engine/source/plugins/animation/PoseKernel.cpp")
target_include_directories(NcmaAnimationKernel PRIVATE "${root}/engine/source/plugins")
target_include_directories(NcmaAnimationKernel SYSTEM PRIVATE "${root}/engine/sdk/eigen")
target_compile_definitions(NcmaAnimationKernel PRIVATE NCMA_POSE_EXPORTS)
target_compile_features(NcmaAnimationKernel PRIVATE cxx_std_20)
target_compile_options(NcmaAnimationKernel PRIVATE -fexceptions)
target_link_options(NcmaAnimationKernel PRIVATE -Wl,--no-undefined -Wl,-z,max-page-size=16384 -Wl,--exclude-libs,ALL -Wl,-s)
