cmake_minimum_required(VERSION 3.25)

project(NcmaEngine VERSION 0.2.0 LANGUAGES C CXX)

# VS installations with only the Chinese CL resources ignore VSLANG=1033. Some
# CMake probes decode that localized prefix incorrectly; Ninja then loses header deps.
# Match the verified resource fallback, not the user console language.
if(MSVC)
    get_filename_component(_ncma_cl_directory "${CMAKE_CXX_COMPILER}" DIRECTORY)
    file(GLOB _ncma_cl_resources "${_ncma_cl_directory}/*/clui.dll")
    list(LENGTH _ncma_cl_resources _ncma_cl_resource_count)
    # Regeneration need not inherit the original VSLANG environment. With exactly
    # one installed language resource the actual compiler fallback is unambiguous.
    if(_ncma_cl_resource_count EQUAL 1 AND EXISTS "${_ncma_cl_directory}/2052/clui.dll")
        set(CMAKE_CL_SHOWINCLUDES_PREFIX "注意: 包含文件:  ")
    endif()
endif()

include(engine/build/cmake/NcmaDependencyTracking.cmake)

if(WIN32)
    enable_language(RC)
endif()

option(NCMA_BUILD_TESTS "Build Ncma architecture tests" ON)
option(NCMA_BUILD_M87_SCOPED_TESTS "Register explicit M8.7 supplemental coverage (never replaces original tests)" OFF)
option(NCMA_BUILD_MANAGED "Expose the managed build target when dotnet is available" ON)
option(NCMA_VERIFY_MODULE_WORKER "Verify the optional local Python worker (requires explicitly prepared locked dependencies)" ON)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_EXPORT_COMPILE_COMMANDS ON)

# Vendored native dependencies; native configure/build never downloads these SDKs.
# Optional managed gRPC uses its separate locked NuGet restore, not a native dependency.
add_library(NcmaUfbx STATIC engine/sdk/ufbx/ufbx.c)
target_include_directories(NcmaUfbx SYSTEM PUBLIC engine/sdk/ufbx)
set_target_properties(NcmaUfbx PROPERTIES POSITION_INDEPENDENT_CODE ON)

add_library(NcmaEigen INTERFACE)
target_include_directories(NcmaEigen SYSTEM INTERFACE engine/sdk/eigen)
add_library(Ncma::Eigen ALIAS NcmaEigen)

set(GLFW_BUILD_EXAMPLES OFF CACHE BOOL "" FORCE)
set(GLFW_BUILD_TESTS OFF CACHE BOOL "" FORCE)
set(GLFW_BUILD_DOCS OFF CACHE BOOL "" FORCE)
set(GLFW_INSTALL OFF CACHE BOOL "" FORCE)
set(GLFW_LIBRARY_TYPE SHARED CACHE STRING "" FORCE)
set(GLFW_BUILD_WIN32 ON CACHE BOOL "" FORCE)
# Windows game exports must not depend on a machine-wide VC++ redistributable.
# Use the vendored library switches for GLFW and Jolt as well as /MT for their peers.
set(USE_MSVC_RUNTIME_LIBRARY_DLL OFF CACHE BOOL "" FORCE)
add_subdirectory(engine/sdk/glfw EXCLUDE_FROM_ALL)

set(SPDLOG_BUILD_EXAMPLE OFF CACHE BOOL "" FORCE)
set(SPDLOG_BUILD_TESTS OFF CACHE BOOL "" FORCE)
set(SPDLOG_BUILD_BENCH OFF CACHE BOOL "" FORCE)
set(SPDLOG_INSTALL OFF CACHE BOOL "" FORCE)
set(SPDLOG_USE_STD_FORMAT ON CACHE BOOL "" FORCE)
add_subdirectory(engine/sdk/spdlog EXCLUDE_FROM_ALL)

set(BOX2D_SAMPLES OFF CACHE BOOL "" FORCE)
set(BOX2D_BENCHMARKS OFF CACHE BOOL "" FORCE)
set(BOX2D_DOCS OFF CACHE BOOL "" FORCE)
set(BOX2D_UNIT_TESTS OFF CACHE BOOL "" FORCE)
set(BOX2D_VALIDATE OFF CACHE BOOL "" FORCE)
set(BOX2D_COMPILE_WARNING_AS_ERROR OFF CACHE BOOL "" FORCE)
add_subdirectory(engine/sdk/box2d EXCLUDE_FROM_ALL)

set(USE_ASSERTS OFF CACHE BOOL "" FORCE)
set(OVERRIDE_CXX_FLAGS OFF CACHE BOOL "" FORCE)
set(INTERPROCEDURAL_OPTIMIZATION OFF CACHE BOOL "" FORCE)
set(FLOATING_POINT_EXCEPTIONS_ENABLED OFF CACHE BOOL "" FORCE)
set(ENABLE_ALL_WARNINGS OFF CACHE BOOL "" FORCE)
set(DEBUG_RENDERER_IN_DEBUG_AND_RELEASE OFF CACHE BOOL "" FORCE)
set(PROFILER_IN_DEBUG_AND_RELEASE OFF CACHE BOOL "" FORCE)
set(ENABLE_INSTALL OFF CACHE BOOL "" FORCE)
set(USE_STATIC_MSVC_RUNTIME_LIBRARY ON CACHE BOOL "" FORCE)
add_subdirectory(engine/sdk/JoltPhysics/Build EXCLUDE_FROM_ALL)

# Single numerical physics owner, shared by the transitional C++ callers and new C ABI.
add_library(NcmaPhysics SHARED
    engine/source/plugins/physics/PhysicsPlugin.cpp
    engine/source/runtime/physics/runtime/PhysicsWorld2D.cpp
    engine/source/runtime/physics/runtime/PhysicsWorld3D.cpp)
target_include_directories(NcmaPhysics PRIVATE engine/source/plugins engine/source/runtime)
target_compile_definitions(NcmaPhysics PRIVATE NCMA_PHYSICS_EXPORTS)
target_link_libraries(NcmaPhysics PRIVATE Ncma::Eigen box2d Jolt)
if(MSVC)
    target_compile_options(NcmaPhysics PRIVATE /W4 /WX /permissive- /utf-8)
else()
    target_compile_options(NcmaPhysics PRIVATE -Wall -Wextra -Wpedantic -Werror)
endif()
add_custom_command(TARGET NcmaPhysics POST_BUILD
    COMMAND "${CMAKE_COMMAND}" -E make_directory "${CMAKE_BINARY_DIR}/m2/plugins"
    COMMAND "${CMAKE_COMMAND}" -E copy_if_different $<TARGET_FILE:NcmaPhysics> "${CMAKE_BINARY_DIR}/m2/plugins/"
    COMMAND "${CMAKE_COMMAND}" -E make_directory "${CMAKE_BINARY_DIR}/bin"
    COMMAND "${CMAKE_COMMAND}" -E copy_if_different $<TARGET_FILE:NcmaPhysics> "${CMAKE_BINARY_DIR}/bin/")

# Offline SDK alternatives, never loaded alongside the shared editor physics owner.
if(WIN32 AND MSVC)
    option(NCMA_BUILD_SOLVER_VARIANTS "Build independently linked Player solvers" ON)
    if(NCMA_BUILD_SOLVER_VARIANTS)
        function(ncma_solver_variant target solver mask world minor)
            set(entry "engine/source/plugins/physics/PhysicsPlugin.cpp")
            set(implementation "engine/source/runtime/physics/runtime/PhysicsWorld${world}D.cpp")
            set(script "${CMAKE_SOURCE_DIR}/engine/source/plugins/physics/SolverEvidence.cmake")
            set(folder "${CMAKE_BINARY_DIR}/m2/solvers/${solver}")
            add_library(${target} SHARED "${entry}" "${implementation}")
            target_include_directories(${target} PRIVATE engine/source/plugins engine/source/runtime)
            target_compile_definitions(${target} PRIVATE NCMA_PHYSICS_PLAYER_VARIANT NCMA_SOLVER_MASK=${mask})
            target_link_libraries(${target} PRIVATE Ncma::Eigen ${solver})
            target_compile_options(${target} PRIVATE /W4 /WX /permissive- /utf-8)
            # Incremental MSVC links pad the read-only .ncmask section and retain old
            # object slots. Require a full link for the exact 12-byte capability marker.
            target_link_options(${target} PRIVATE /INCREMENTAL:NO "/MAP:$<TARGET_FILE_DIR:${target}>/link.map")
            set_target_properties(${target} PROPERTIES
                OUTPUT_NAME NcmaPhysics RUNTIME_OUTPUT_DIRECTORY "${folder}"
                ARCHIVE_OUTPUT_DIRECTORY "${folder}" PDB_OUTPUT_DIRECTORY "${folder}"
                COMPILE_PDB_NAME "${target}-objects" COMPILE_PDB_OUTPUT_DIRECTORY "${folder}"
                MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>" LINK_DEPENDS "${script}")
            add_custom_command(TARGET ${target} POST_BUILD
                COMMAND "${CMAKE_COMMAND}" "-DDLL=$<TARGET_FILE:${target}>"
                "-DMAP=$<TARGET_FILE_DIR:${target}>/link.map" "-DLIB=$<TARGET_FILE:${solver}>"
                "-DSOLVER=${solver}" "-DMASK=${mask}" "-DWORLD=${world}" "-DMINOR=${minor}"
                "-DENTRY=${CMAKE_SOURCE_DIR}/${entry}" "-DIMPLEMENTATION=${CMAKE_SOURCE_DIR}/${implementation}"
                "-DCOMPILER=${CMAKE_CXX_COMPILER_ID}-${CMAKE_CXX_COMPILER_VERSION}" "-DCONFIG=$<CONFIG>"
                "-DOUTPUT=$<TARGET_FILE_DIR:${target}>/solver.json" -P "${script}" VERBATIM)
        endfunction()
        ncma_solver_variant(NcmaPhysicsBox2D box2d 1 2 1)
        ncma_solver_variant(NcmaPhysicsJolt Jolt 2 3 2)
    endif()
endif()

add_library(NcmaCore STATIC
    engine/source/runtime/assets/FbxCharacterImporter.cpp
    engine/source/runtime/ai/AgentCapabilityRegistry.cpp
    engine/source/runtime/animation/AnimationRuntime.cpp
    engine/source/runtime/animation/ActionDemoLibrary.cpp
    engine/source/runtime/animation/ActionAnimationWorkspace.cpp
    engine/source/runtime/renderer/rhi/RenderBackendRegistry.cpp
    engine/source/runtime/renderer/rhi/RhiResources.cpp
    engine/source/runtime/renderer/rendergraph/RenderGraph.cpp
    engine/source/runtime/renderer/rhi/vulkan/VulkanRuntimeProbe.cpp
    engine/source/runtime/scene/SceneUuid.cpp
    engine/source/runtime/script/runtime/ScriptRuntimeRegistry.cpp
    engine/source/runtime/core/log/Log.cpp
)

if(WIN32)
    target_sources(NcmaCore PRIVATE
        engine/source/runtime/renderer/rhi/d3d11/D3D11RenderBackend.cpp
    )
    target_link_libraries(NcmaCore PUBLIC d3d11 dxgi d3dcompiler advapi32)
endif()


target_include_directories(NcmaCore PUBLIC engine/source/runtime)
target_link_libraries(NcmaCore PUBLIC Ncma::Eigen spdlog::spdlog NcmaPhysics PRIVATE NcmaUfbx)
target_compile_features(NcmaCore PUBLIC cxx_std_20)
set_target_properties(NcmaCore PROPERTIES POSITION_INDEPENDENT_CODE ON)

if(MSVC)
    target_compile_options(NcmaCore PRIVATE /W4 /permissive- /utf-8)
else()
    target_compile_options(NcmaCore PRIVATE -Wall -Wextra -Wpedantic)
endif()

add_library(NcmaNative SHARED
    engine/source/runtime/core/log/NativeDiagnostics.cpp
    engine/source/runtime/interop/NcmaNativeApi.cpp
    engine/source/runtime/interop/NcmaAnimationApi.cpp
    engine/source/runtime/interop/NcmaCharacterApi.cpp
)

# Independent numerical import context: no NcmaCore, physics, renderer, GUI or global Character ABI registry.
add_library(NcmaAnimationKernel SHARED engine/source/plugins/animation/PoseKernel.cpp)
target_include_directories(NcmaAnimationKernel PRIVATE engine/source/plugins)
target_compile_definitions(NcmaAnimationKernel PRIVATE NCMA_POSE_EXPORTS)
target_link_libraries(NcmaAnimationKernel PRIVATE Ncma::Eigen)
if(MSVC)
    target_compile_options(NcmaAnimationKernel PRIVATE /W4 /WX /permissive- /utf-8)
else()
    target_compile_options(NcmaAnimationKernel PRIVATE -Wall -Wextra -Wpedantic -Werror)
endif()

# Keep the original library location for ABI consumers, but make the plugin
# runtime closure available to direct CMake builds as well as Build.ps1.
add_custom_command(TARGET NcmaAnimationKernel POST_BUILD
    COMMAND "${CMAKE_COMMAND}" -E make_directory "${CMAKE_BINARY_DIR}/m2/plugins"
    COMMAND "${CMAKE_COMMAND}" -E copy_if_different "$<TARGET_FILE:NcmaAnimationKernel>" "${CMAKE_BINARY_DIR}/m2/plugins/"
    VERBATIM)

add_library(NcmaImportKernel SHARED
    engine/source/plugins/import/ImportKernel.cpp
    engine/source/plugins/import/ImageDecode.cpp
    engine/source/runtime/assets/FbxCharacterImporter.cpp
    engine/source/runtime/animation/AnimationRuntime.cpp
    engine/source/runtime/scene/SceneUuid.cpp)
target_include_directories(NcmaImportKernel PRIVATE engine/source/plugins engine/source/runtime)
target_compile_definitions(NcmaImportKernel PRIVATE NCMA_IMPORT_EXPORTS)
target_link_libraries(NcmaImportKernel PRIVATE Ncma::Eigen NcmaUfbx)
if(WIN32)
    target_compile_definitions(NcmaImportKernel PRIVATE NOMINMAX WIN32_LEAN_AND_MEAN)
    target_link_libraries(NcmaImportKernel PRIVATE windowscodecs ole32)
endif()
if(MSVC)
    target_compile_options(NcmaImportKernel PRIVATE /W4 /WX /permissive- /utf-8)
else()
    target_compile_options(NcmaImportKernel PRIVATE -Wall -Wextra -Wpedantic -Werror)
endif()
target_link_libraries(NcmaNative PRIVATE NcmaCore)
target_include_directories(NcmaNative PUBLIC engine/source/runtime)
target_compile_definitions(NcmaNative PRIVATE NCMA_NATIVE_EXPORTS)
if(MSVC)
    target_compile_options(NcmaNative PRIVATE /W4 /permissive- /utf-8)
endif()

if(WIN32)
    add_library(NcmaText SHARED engine/source/plugins/text/TextPlugin.cpp)
    target_include_directories(NcmaText PRIVATE engine/source/plugins)
    target_compile_definitions(NcmaText PRIVATE NOMINMAX WIN32_LEAN_AND_MEAN)
    target_compile_options(NcmaText PRIVATE /W4 /WX /permissive- /utf-8)
    target_link_libraries(NcmaText PRIVATE dwrite d2d1 windowscodecs ole32 advapi32)
    set_target_properties(NcmaText PROPERTIES RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/m2/plugins")
    add_library(NcmaPlatform SHARED engine/source/plugins/platform/PlatformPlugin.cpp)
    target_include_directories(NcmaPlatform PRIVATE engine/source/plugins)
    target_compile_definitions(NcmaPlatform PRIVATE NCMA_PLATFORM_EXPORTS NOMINMAX WIN32_LEAN_AND_MEAN)
    target_link_libraries(NcmaPlatform PRIVATE glfw user32 advapi32)
    target_compile_options(NcmaPlatform PRIVATE /W4 /WX /permissive- /utf-8)
    set_target_properties(NcmaPlatform PROPERTIES RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/m2/plugins")

    add_library(NcmaRenderer SHARED
        engine/source/plugins/renderer/RendererPlugin.cpp
        engine/source/plugins/renderer/EnvironmentCookKernel.cpp
        engine/source/plugins/renderer/StaticMeshKernel.cpp
        engine/source/plugins/renderer/ResourceKernel.cpp
        engine/source/plugins/renderer/ScenePipelineKernel.cpp
        engine/source/plugins/renderer/PostProcessKernel.cpp
        engine/source/plugins/renderer/SkinKernel.cpp
        engine/source/plugins/renderer/UiKernel.cpp
        engine/source/plugins/renderer/ReferenceKernel.cpp
        engine/source/runtime/renderer/rhi/d3d11/D3D11RenderBackend.cpp
        engine/source/runtime/renderer/rhi/RhiResources.cpp)
    target_include_directories(NcmaRenderer PRIVATE engine/source/plugins engine/source/runtime)
    target_compile_definitions(NcmaRenderer PRIVATE NCMA_RENDERER_EXPORTS NOMINMAX WIN32_LEAN_AND_MEAN GLFW_INCLUDE_NONE)
    target_link_libraries(NcmaRenderer PRIVATE NcmaPlatform glfw Ncma::Eigen d3d11 dxgi d3dcompiler advapi32)
    target_compile_options(NcmaRenderer PRIVATE /W4 /WX /permissive- /utf-8)
    set_target_properties(NcmaRenderer PROPERTIES RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/m2/plugins")

    if(MSVC)
        # Only the shipping DLLs and their static dependencies. Each module retains
        # ownership of allocations; don't change the editor, tools or test hosts.
        set_target_properties(glfw NcmaPlatform NcmaText NcmaRenderer NcmaAnimationKernel
            NcmaPhysics box2d Jolt PROPERTIES
            MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")
    endif()

    include(engine/build/cmake/NcmaGraphics.cmake)

    # Closed contract references compile from the same source as runtime source APIs.
    # Input shader reflection/shape validation remains mandatory on every admission.
    add_executable(NcmaClosedShaderCompiler tools/renderer-shaders/CompileClosedReferences.cpp)
    target_include_directories(NcmaClosedShaderCompiler PRIVATE engine/source/plugins)
    target_link_libraries(NcmaClosedShaderCompiler PRIVATE d3dcompiler)
    target_compile_definitions(NcmaClosedShaderCompiler PRIVATE NOMINMAX WIN32_LEAN_AND_MEAN)
    target_compile_options(NcmaClosedShaderCompiler PRIVATE /W4 /WX /permissive- /utf-8)
    set(_ncma_closed_shader_generated "${CMAKE_CURRENT_BINARY_DIR}/generated/renderer")
    add_custom_command(OUTPUT "${_ncma_closed_shader_generated}/NcmaClosedShaderBytes.h"
        COMMAND "${CMAKE_COMMAND}" -E make_directory "${_ncma_closed_shader_generated}"
        COMMAND NcmaClosedShaderCompiler "${_ncma_closed_shader_generated}/NcmaClosedShaderBytes.h"
        DEPENDS NcmaClosedShaderCompiler
            engine/source/plugins/renderer/ClosedShaderSources.h
            engine/source/plugins/renderer/ClosedShaderDefinitions.h
        VERBATIM)
    add_custom_target(NcmaClosedShaders DEPENDS "${_ncma_closed_shader_generated}/NcmaClosedShaderBytes.h")
    target_include_directories(NcmaRenderer PRIVATE "${_ncma_closed_shader_generated}")
    add_dependencies(NcmaRenderer NcmaClosedShaders)
    include(engine/build/cmake/NcmaGraphicsProbes.cmake)

    # Fixed GUI shaders compile on the build host, not inside a presented frame.
    # Generated bytes are embedded in the DLL; no deployed HLSL/cache fallback.
    add_executable(NcmaGuiShaderCompiler tools/gui-shaders/CompileGuiShaders.cpp)
    target_link_libraries(NcmaGuiShaderCompiler PRIVATE d3dcompiler)
    target_compile_definitions(NcmaGuiShaderCompiler PRIVATE NOMINMAX WIN32_LEAN_AND_MEAN)
    target_compile_options(NcmaGuiShaderCompiler PRIVATE /W4 /WX /permissive- /utf-8)
    set(_ncma_gui_shader_source "${CMAKE_CURRENT_SOURCE_DIR}/engine/source/plugins/gui/shaders")
    set(_ncma_gui_shader_generated "${CMAKE_CURRENT_BINARY_DIR}/generated/gui")
    add_custom_command(OUTPUT "${_ncma_gui_shader_generated}/NcmaGuiDx11Shaders.h"
        COMMAND "${CMAKE_COMMAND}" -E make_directory "${_ncma_gui_shader_generated}"
        COMMAND NcmaGuiShaderCompiler "${_ncma_gui_shader_source}"
            "${_ncma_gui_shader_generated}/NcmaGuiDx11Shaders.h"
        DEPENDS NcmaGuiShaderCompiler
            "${_ncma_gui_shader_source}/GuiVertex.hlsl"
            "${_ncma_gui_shader_source}/GuiImage.hlsl"
            "${_ncma_gui_shader_source}/GuiSceneGrid.hlsl"
        VERBATIM)
    add_custom_target(NcmaGuiShaders DEPENDS "${_ncma_gui_shader_generated}/NcmaGuiDx11Shaders.h")
    add_library(NcmaGuiCore STATIC
        engine/sdk/imgui/imgui.cpp engine/sdk/imgui/imgui_draw.cpp
        engine/sdk/imgui/imgui_tables.cpp engine/sdk/imgui/imgui_widgets.cpp
        engine/sdk/imgui/backends/imgui_impl_glfw.cpp
        engine/sdk/imgui/backends/imgui_impl_dx11.cpp)
    target_include_directories(NcmaGuiCore PUBLIC engine/sdk/imgui engine/sdk/imgui/backends)
    target_include_directories(NcmaGuiCore PUBLIC "${_ncma_gui_shader_generated}")
    add_dependencies(NcmaGuiCore NcmaGuiShaders)
    target_link_libraries(NcmaGuiCore PRIVATE glfw d3d11 dxgi)
    target_compile_definitions(NcmaGuiCore PRIVATE GLFW_INCLUDE_NONE)
    add_library(NcmaGui SHARED engine/source/plugins/gui/GuiPlugin.cpp)
    target_include_directories(NcmaGui PRIVATE engine/source/plugins engine/sdk/imgui engine/sdk/imgui/backends)
    target_compile_definitions(NcmaGui PRIVATE NOMINMAX WIN32_LEAN_AND_MEAN GLFW_INCLUDE_NONE)
    target_link_libraries(NcmaGui PRIVATE NcmaGuiCore NcmaPlatform NcmaRenderer glfw dwmapi advapi32)
    # Third-party ImGui sources keep their own warnings; strict /WX applies to our adapter.
    set_source_files_properties(engine/source/plugins/gui/GuiPlugin.cpp PROPERTIES COMPILE_OPTIONS "/W4;/WX;/permissive-;/utf-8")
    set_target_properties(NcmaGui PROPERTIES RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/m2/plugins")
    add_custom_command(TARGET NcmaPlatform POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different
        "$<TARGET_FILE:glfw>" "${CMAKE_BINARY_DIR}/m2/plugins/$<TARGET_FILE_NAME:glfw>")
endif()

if(WIN32 AND NCMA_BUILD_TESTS)
    add_executable(NcmaPresentationNativeTests tests/plugins/PresentationNativeTests.cpp)
    add_dependencies(NcmaPresentationNativeTests NcmaGuiShaders)
    target_link_libraries(NcmaPresentationNativeTests PRIVATE NcmaGuiCore NcmaPlatform NcmaRenderer glfw user32 dwmapi advapi32 d3dcompiler)
    target_compile_definitions(NcmaPresentationNativeTests PRIVATE NOMINMAX WIN32_LEAN_AND_MEAN)
    target_compile_options(NcmaPresentationNativeTests PRIVATE /W4 /WX "/FI${CMAKE_CURRENT_SOURCE_DIR}/tests/TestAssertions.h" /permissive- /utf-8)
    set_target_properties(NcmaPresentationNativeTests PROPERTIES RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/m2/plugins")
    add_executable(NcmaPlatformPixelWindowTests tests/plugins/PlatformPixelWindowTests.cpp)
    target_compile_definitions(NcmaPlatformPixelWindowTests PRIVATE NCMA_PLATFORM_EXPORTS NOMINMAX WIN32_LEAN_AND_MEAN)
    target_compile_options(NcmaPlatformPixelWindowTests PRIVATE /W4 /WX /permissive- /utf-8)
    target_link_libraries(NcmaPlatformPixelWindowTests PRIVATE glfw user32 advapi32)
    add_dependencies(NcmaPlatformPixelWindowTests NcmaPlatform)
    set_target_properties(NcmaPlatformPixelWindowTests PROPERTIES RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/m2/plugins")
    add_executable(NcmaPhysicsNativeTests tests/plugins/PhysicsNativeTests.cpp)
    target_include_directories(NcmaPhysicsNativeTests PRIVATE engine/source/plugins engine/source/runtime)
    target_link_libraries(NcmaPhysicsNativeTests PRIVATE NcmaPhysics Ncma::Eigen)
    target_compile_options(NcmaPhysicsNativeTests PRIVATE /W4 /WX /permissive- /utf-8)
    set_target_properties(NcmaPhysicsNativeTests PROPERTIES RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/m2/plugins")
    add_executable(NcmaCharacterNativeTests tests/plugins/CharacterNativeTests.cpp)
    target_include_directories(NcmaCharacterNativeTests PRIVATE engine/source/plugins engine/source/runtime)
    target_link_libraries(NcmaCharacterNativeTests PRIVATE NcmaPhysics Ncma::Eigen)
    target_compile_options(NcmaCharacterNativeTests PRIVATE /W4 /WX /permissive- /utf-8)
    set_target_properties(NcmaCharacterNativeTests PROPERTIES RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/m2/plugins")
    add_executable(NcmaRendererNativeTests tests/plugins/RendererNativeTests.cpp
        engine/source/plugins/renderer/EnvironmentCookKernel.cpp
        engine/source/plugins/renderer/UiKernel.cpp
        engine/source/plugins/renderer/SkinKernel.cpp
        engine/source/plugins/renderer/StaticMeshKernel.cpp
        engine/source/plugins/renderer/ResourceKernel.cpp
        engine/source/plugins/renderer/ScenePipelineKernel.cpp
        engine/source/plugins/renderer/PostProcessKernel.cpp
        engine/source/plugins/renderer/ReferenceKernel.cpp engine/source/runtime/renderer/rhi/d3d11/D3D11RenderBackend.cpp engine/source/runtime/renderer/rhi/RhiResources.cpp)
    target_include_directories(NcmaRendererNativeTests PRIVATE engine/source/runtime engine/source/plugins)
    target_include_directories(NcmaRendererNativeTests PRIVATE "${_ncma_closed_shader_generated}")
    add_dependencies(NcmaRendererNativeTests NcmaClosedShaders)
    target_compile_definitions(NcmaRendererNativeTests PRIVATE NCMA_RENDERER_EXPORTS NOMINMAX WIN32_LEAN_AND_MEAN GLFW_INCLUDE_NONE NCMA_PLUGIN_HANDLE_TEST NCMA_GPU_TIMING_TEST)
    target_compile_options(NcmaRendererNativeTests PRIVATE /W4 /WX /permissive- /utf-8)
    target_link_libraries(NcmaRendererNativeTests PRIVATE NcmaPlatform glfw Ncma::Eigen d3d11 dxgi d3dcompiler advapi32)
    set_target_properties(NcmaRendererNativeTests PROPERTIES RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/m2/plugins")
    add_executable(NcmaGraphicsReloadTests tests/plugins/GraphicsReloadTests.cpp)
    target_include_directories(NcmaGraphicsReloadTests PRIVATE engine/source/plugins)
    target_compile_definitions(NcmaGraphicsReloadTests PRIVATE NOMINMAX WIN32_LEAN_AND_MEAN)
    target_compile_options(NcmaGraphicsReloadTests PRIVATE /W4 /WX /permissive- /utf-8)
    set_target_properties(NcmaGraphicsReloadTests PROPERTIES RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/m2/plugins")
    add_executable(NcmaKernelReferenceCapture tests/plugins/KernelReferenceCapture.cpp
        engine/source/plugins/renderer/ReferenceKernel.cpp
        engine/source/runtime/renderer/rhi/d3d11/D3D11RenderBackend.cpp
        engine/source/runtime/renderer/rhi/RhiResources.cpp)
    target_include_directories(NcmaKernelReferenceCapture PRIVATE engine/source/runtime engine/source/plugins)
    target_compile_definitions(NcmaKernelReferenceCapture PRIVATE NOMINMAX WIN32_LEAN_AND_MEAN GLFW_INCLUDE_NONE)
    target_compile_options(NcmaKernelReferenceCapture PRIVATE /W4 /WX /permissive- /utf-8)
    target_link_libraries(NcmaKernelReferenceCapture PRIVATE glfw Ncma::Eigen d3d11 dxgi d3dcompiler)
    set_target_properties(NcmaKernelReferenceCapture PROPERTIES RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/bin")
    add_custom_command(TARGET NcmaKernelReferenceCapture POST_BUILD
        COMMAND "${CMAKE_COMMAND}" -E copy_if_different "$<TARGET_FILE:glfw>" "$<TARGET_FILE_DIR:NcmaKernelReferenceCapture>/$<TARGET_FILE_NAME:glfw>"
        VERBATIM)
    add_executable(NcmaRendererValidationProbe tests/plugins/RendererValidationProbe.cpp)
    target_link_libraries(NcmaRendererValidationProbe PRIVATE d3d11)
    target_compile_options(NcmaRendererValidationProbe PRIVATE /W4 /WX /permissive- /utf-8)
    add_executable(NcmaPluginAbiTests tests/plugins/PluginAbiTests.cpp)
    target_include_directories(NcmaPluginAbiTests PRIVATE engine/source/plugins/contracts)
    target_compile_definitions(NcmaPluginAbiTests PRIVATE NOMINMAX WIN32_LEAN_AND_MEAN)
    target_compile_options(NcmaPluginAbiTests PRIVATE /W4 /WX "/FI${CMAKE_CURRENT_SOURCE_DIR}/tests/TestAssertions.h" /permissive- /utf-8)
    add_executable(NcmaPluginContractC tests/plugins/PluginContractC.c)
    set_target_properties(NcmaPluginContractC PROPERTIES C_STANDARD 11 C_STANDARD_REQUIRED ON)
    target_include_directories(NcmaPluginContractC PRIVATE engine/source/plugins/contracts)
    foreach(_fixture IN ITEMS Good WrongMajor Short Fail Timeout Missing)
        if(_fixture STREQUAL "Good")
            set(_mode 0)
        elseif(_fixture STREQUAL "WrongMajor")
            set(_mode 1)
        elseif(_fixture STREQUAL "Short")
            set(_mode 2)
        elseif(_fixture STREQUAL "Fail")
            set(_mode 3)
        elseif(_fixture STREQUAL "Timeout")
            set(_mode 4)
        else()
            set(_mode 6)
        endif()
        add_library(NcmaFixture${_fixture} SHARED tests/plugins/Fixture.cpp)
        target_include_directories(NcmaFixture${_fixture} PRIVATE engine/source/plugins)
        target_compile_definitions(NcmaFixture${_fixture} PRIVATE NCMA_FIXTURE_MODE=${_mode})
        target_compile_options(NcmaFixture${_fixture} PRIVATE /W4 /WX /permissive- /utf-8)
        set_target_properties(NcmaFixture${_fixture} PROPERTIES RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/m2/fixtures")
    endforeach()
endif()

if(NCMA_BUILD_MANAGED)
    find_program(DOTNET_EXECUTABLE dotnet)
    if(DOTNET_EXECUTABLE)
        # A distinct build-time product, never staged over the default Editor.
        # Explicit target only: no test execution, deployment, model or Python startup.
        # CTest entries below remain registered even when this target was not built;
        # missing optional verification binaries must fail, not silently skip.
        if(WIN32 AND NCMA_BUILD_TESTS)
            add_custom_target(NcmaManagedAiVerification
                COMMAND powershell.exe -NoLogo -NoProfile
                    -File "${CMAKE_SOURCE_DIR}/scripts/Prepare-AiVerification.ps1"
                    -Configuration $<IF:$<CONFIG:Debug>,Debug,Release> -DotnetExecutable "${DOTNET_EXECUTABLE}"
                WORKING_DIRECTORY "${CMAKE_SOURCE_DIR}" VERBATIM)
        endif()
        add_custom_target(NcmaManaged
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Ui.Sample/Ncma.Ui.Sample.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Ui.Tests/Ncma.Ui.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Animation.Tests/Ncma.Animation.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Asset.Import.Tests/Ncma.Asset.Import.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Assets.Tests/Ncma.Assets.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Scene.Tests/Ncma.Scene.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Modules.Tests/Ncma.Modules.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.AI.Tests/Ncma.AI.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Modules.Grpc.Tests/Ncma.Modules.Grpc.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.CodeGen.Tests/Ncma.CodeGen.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Runtime.Tests/Ncma.Runtime.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release>
                    --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Managed/Ncma.Managed.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release>
                    --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Gameplay.Sample/Ncma.Gameplay.Sample.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release>
                    --nologo
            WORKING_DIRECTORY "${CMAKE_SOURCE_DIR}"
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Core.Tests/Ncma.Editor.Core.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Gameplay.Tests/Ncma.Gameplay.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Transport.Tests/Ncma.Editor.Transport.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Application.Tests/Ncma.Application.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Extensions.Tests/Ncma.Extensions.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Interop.Tests/Ncma.Interop.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/Ncma.Rendering.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Scene.Rendering.Tests/Ncma.Scene.Rendering.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Presentation.Tests/Ncma.Presentation.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.App/Ncma.Editor.App.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/Ncma.Editor.Services.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMAND "${DOTNET_EXECUTABLE}" build
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Physics.Tests/Ncma.Physics.Tests.csproj"
                    --configuration $<IF:$<CONFIG:Debug>,Debug,Release> --nologo
            COMMENT "Building the C# runtime, complete document editor, Play session, host, and sample"
            VERBATIM
        )
    endif()
endif()

if(NCMA_BUILD_TESTS)
    enable_testing()
    if(WIN32)
        include(engine/build/cmake/NcmaPackageVerification.cmake)
        set(_ncma_managed_runtime_args --verification-workspace "${NCMA_PACKAGE_VERIFICATION_WORKSPACE_ROOT}")
    endif()
    if(MSVC AND CMAKE_GENERATOR MATCHES "^Ninja")
        # -D cache strings trim trailing whitespace; transport exact prefix bytes
        # in an include file so this test exercises the actual production parser.
        if(CMAKE_CL_SHOWINCLUDES_PREFIX MATCHES "\\]=\\]")
            message(FATAL_ERROR "Unsupported include-prefix bracket delimiter")
        endif()
        file(WRITE "${CMAKE_CURRENT_BINARY_DIR}/NcmaDependencyPrefix.cmake"
            "set(CORRECT_PREFIX [=[${CMAKE_CL_SHOWINCLUDES_PREFIX}]=])\n")
        add_test(NAME NcmaDependencyTrackingTests COMMAND "${CMAKE_COMMAND}"
            "-DSOURCE_ROOT=${CMAKE_CURRENT_SOURCE_DIR}"
            "-DWORK_ROOT=${CMAKE_CURRENT_BINARY_DIR}/Testing/dependency-tracking"
            "-DCC=${CMAKE_C_COMPILER}"
            "-DCXX=${CMAKE_CXX_COMPILER}"
            "-DMAKE_PROGRAM=${CMAKE_MAKE_PROGRAM}"
            "-DPREFIX_FILE=${CMAKE_CURRENT_BINARY_DIR}/NcmaDependencyPrefix.cmake"
            "-DCONFIG=$<CONFIG>"
            -P "${CMAKE_CURRENT_SOURCE_DIR}/tests/build/DependencyTrackingTests.cmake")
        set_tests_properties(NcmaDependencyTrackingTests PROPERTIES TIMEOUT 300)
    endif()
    if(WIN32)
        add_test(NAME NcmaGuiShaderBuildTests COMMAND "${CMAKE_COMMAND}"
            "-DCOMPILER=$<TARGET_FILE:NcmaGuiShaderCompiler>"
            "-DSHADERS=${_ncma_gui_shader_source}"
            "-DWORK_ROOT=${CMAKE_CURRENT_BINARY_DIR}/Testing/gui-shader-build"
            -P "${CMAKE_CURRENT_SOURCE_DIR}/tests/build/GuiShaderBuildTests.cmake")
        add_test(NAME NcmaClosedShaderBuildTests COMMAND "${CMAKE_COMMAND}"
            "-DCOMPILER=$<TARGET_FILE:NcmaClosedShaderCompiler>"
            "-DSOURCE_ROOT=${CMAKE_CURRENT_SOURCE_DIR}"
            "-DWORK_ROOT=${CMAKE_CURRENT_BINARY_DIR}/Testing/closed-shader-build"
            "-DCXX=${CMAKE_CXX_COMPILER}"
            "-DMAKE_PROGRAM=${CMAKE_MAKE_PROGRAM}"
            "-DGENERATOR=${CMAKE_GENERATOR}"
            -P "${CMAKE_CURRENT_SOURCE_DIR}/tests/build/ClosedShaderBuildTests.cmake")
    endif()
    add_executable(NcmaImportKernelTests tests/plugins/ImportKernelTests.cpp)
    add_executable(NcmaPoseKernelTests tests/plugins/PoseKernelTests.cpp)
    target_include_directories(NcmaPoseKernelTests PRIVATE engine/source/plugins)
    target_link_libraries(NcmaPoseKernelTests PRIVATE NcmaAnimationKernel Ncma::Eigen)
    if(MSVC)
        target_compile_options(NcmaPoseKernelTests PRIVATE /W4 /WX /permissive- /utf-8 "/FI${CMAKE_CURRENT_SOURCE_DIR}/tests/TestAssertions.h")
    else()
        target_compile_options(NcmaPoseKernelTests PRIVATE -Wall -Wextra -Wpedantic -Werror -include "${CMAKE_CURRENT_SOURCE_DIR}/tests/TestAssertions.h")
    endif()
    add_test(NAME NcmaPoseKernelTests COMMAND NcmaPoseKernelTests)
    target_include_directories(NcmaImportKernelTests PRIVATE engine/source/plugins)
    target_link_libraries(NcmaImportKernelTests PRIVATE NcmaImportKernel NcmaCore)
    add_test(NAME NcmaImportKernelTests COMMAND NcmaImportKernelTests "${CMAKE_SOURCE_DIR}")
    set_tests_properties(NcmaImportKernelTests PROPERTIES TIMEOUT 60)
    add_executable(NcmaImportContractC tests/plugins/ImportContractC.c)
    target_include_directories(NcmaImportContractC PRIVATE engine/source/plugins)
    set_target_properties(NcmaImportContractC PROPERTIES C_STANDARD 11 C_STANDARD_REQUIRED ON)
    add_test(NAME NcmaImportContractC COMMAND NcmaImportContractC)
    if(MSVC)
        target_compile_options(NcmaImportKernelTests PRIVATE /W4 /WX /permissive- /utf-8 "/FI${CMAKE_CURRENT_SOURCE_DIR}/tests/TestAssertions.h")
        target_compile_options(NcmaImportContractC PRIVATE /W4 /WX /utf-8)
    else()
        target_compile_options(NcmaImportKernelTests PRIVATE -Wall -Wextra -Wpedantic -Werror -include "${CMAKE_CURRENT_SOURCE_DIR}/tests/TestAssertions.h")
    endif()
    if(WIN32)
        add_test(NAME NcmaPhysicsNativeTests COMMAND NcmaPhysicsNativeTests)
        set_tests_properties(NcmaPhysicsNativeTests PROPERTIES TIMEOUT 120)
        add_test(NAME NcmaCharacterNativeTests COMMAND NcmaCharacterNativeTests)
        set_tests_properties(NcmaCharacterNativeTests PROPERTIES TIMEOUT 120)
        add_test(NAME NcmaKernelReferenceCapture COMMAND NcmaKernelReferenceCapture "${CMAKE_SOURCE_DIR}" $<IF:$<CONFIG:Debug>,Debug,Release>)
        set_tests_properties(NcmaKernelReferenceCapture PROPERTIES FIXTURES_SETUP kernel_reference_image TIMEOUT 30)
        add_test(NAME NcmaRendererNativeTests COMMAND NcmaRendererNativeTests $<TARGET_FILE:NcmaPlatform>)
        set_tests_properties(NcmaRendererNativeTests PROPERTIES TIMEOUT 30)
        add_test(NAME NcmaGraphicsReloadTests COMMAND NcmaGraphicsReloadTests $<TARGET_FILE:NcmaPlatform> $<TARGET_FILE:NcmaRenderer> $<TARGET_FILE:NcmaGui> $<TARGET_FILE:NcmaText> "${CMAKE_SOURCE_DIR}/engine/sdk/imgui/misc/fonts/ProggyClean.ttf")
        set_tests_properties(NcmaGraphicsReloadTests PROPERTIES TIMEOUT 60)
        add_test(NAME NcmaPresentationNativeTests COMMAND NcmaPresentationNativeTests $<TARGET_FILE:NcmaPlatform> "${CMAKE_SOURCE_DIR}/engine/build/resources/NcmaEngine.ico")
        set_tests_properties(NcmaPresentationNativeTests PROPERTIES TIMEOUT 30)
        add_test(NAME NcmaPlatformPixelWindowTests COMMAND NcmaPlatformPixelWindowTests)
        set_tests_properties(NcmaPlatformPixelWindowTests PROPERTIES TIMEOUT 30)
        add_test(NAME NcmaPluginAbiTests COMMAND NcmaPluginAbiTests $<TARGET_FILE:NcmaFixtureGood> $<TARGET_FILE:NcmaFixtureWrongMajor>)
        add_test(NAME NcmaPluginContractC COMMAND NcmaPluginContractC)
    endif()
    add_executable(NcmaArchitectureTests tests/ArchitectureTests.cpp)
    target_link_libraries(NcmaArchitectureTests PRIVATE NcmaCore NcmaNative)
    # Keep test assertions active without conflicting /DNDEBUG and /UNDEBUG (MSVC D9025).
    if(MSVC)
        target_compile_options(NcmaArchitectureTests PRIVATE "/FI${CMAKE_CURRENT_SOURCE_DIR}/tests/TestAssertions.h")
    else()
        target_compile_options(NcmaArchitectureTests PRIVATE -include "${CMAKE_CURRENT_SOURCE_DIR}/tests/TestAssertions.h")
    endif()
    add_test(NAME NcmaArchitectureTests COMMAND NcmaArchitectureTests)
    set_tests_properties(NcmaArchitectureTests PROPERTIES TIMEOUT 30)
    if(NCMA_BUILD_MANAGED AND DOTNET_EXECUTABLE)
        add_test(NAME NcmaUiTests COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Ui.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Ui.Tests.dll" "${CMAKE_BINARY_DIR}/m2/plugins")
        set_tests_properties(NcmaUiTests PROPERTIES TIMEOUT 60)
        if(WIN32)
            add_test(NAME NcmaUiSampleSmoke COMMAND powershell.exe -NoLogo -NoProfile
                -File "${CMAKE_SOURCE_DIR}/scripts/Test-UiSamplePackage.ps1"
                -Configuration "$<IF:$<CONFIG:Debug>,Debug,Release>" -NativePluginRoot "${CMAKE_BINARY_DIR}/m2/plugins")
            set_tests_properties(NcmaUiSampleSmoke PROPERTIES TIMEOUT 60)
            add_test(NAME NcmaPhysicsTests COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Physics.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Physics.Tests.dll"
                "${CMAKE_BINARY_DIR}/m2/plugins" "${CMAKE_SOURCE_DIR}/out/verification/m2/physics-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaPhysicsTests PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                "${CMAKE_BINARY_DIR}/m2/plugins" "${CMAKE_SOURCE_DIR}/out/verification/m2-8/kernel-$<IF:$<CONFIG:Debug>,Debug,Release>/reference.rgba"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/render-$<IF:$<CONFIG:Debug>,Debug,Release>"
                "${CMAKE_SOURCE_DIR}/tests/assets/m2/render-legacy-reference.json"
                "${CMAKE_SOURCE_DIR}" "$<TARGET_FILE:NcmaImportKernel>")
            set_tests_properties(NcmaRenderingTests PROPERTIES TIMEOUT 240 FIXTURES_REQUIRED kernel_reference_image)
            add_test(NAME NcmaRenderingTests.ShippingContracts COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --shipping-contracts "${CMAKE_SOURCE_DIR}/out/verification/m9/shipping-$<CONFIG>")
            set_tests_properties(NcmaRenderingTests.ShippingContracts PROPERTIES TIMEOUT 30)
            # Keep build-time Cook/library coverage separately bounded; retain the original rendering deadline.
            # The NcmaRenderingTests prefix includes this case in Build.bat's managed test selection/exclusion.
            add_test(NAME NcmaRenderingTests.PostLibrary COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --post-library-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/post-library-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.PostLibrary PROPERTIES TIMEOUT 120)
            foreach(post_case IN ITEMS Modules Scene Hosts)
                string(TOLOWER "${post_case}" post_arg)
                if(post_case STREQUAL "Modules")
                    set(post_arg "module")
                elseif(post_case STREQUAL "Hosts")
                    set(post_arg "host")
                endif()
                add_test(NAME NcmaRenderingTests.Post${post_case} COMMAND "${DOTNET_EXECUTABLE}"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                    --post-${post_arg}-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                    "${CMAKE_SOURCE_DIR}/out/verification/m2/post-${post_arg}-$<IF:$<CONFIG:Debug>,Debug,Release>")
                set_tests_properties(NcmaRenderingTests.Post${post_case} PROPERTIES TIMEOUT 120)
            endforeach()
            add_test(NAME NcmaCandidateGraphicsSmoke COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.App/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/NcmaEngine.dll"
                --smoke-test --plugins "${CMAKE_BINARY_DIR}/m2/plugins")
            add_test(NAME NcmaRenderingTests.PostAuthorHosts COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --post-author-host-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/post-author-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.PostAuthorHosts PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.CustomizationExamples COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --customization-example-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/customization-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.CustomizationExamples PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.JointPostImages COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --joint-post-image-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/joint-post-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.JointPostImages PROPERTIES TIMEOUT 180)
            add_test(NAME NcmaRenderingTests.PipelineHosts COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --pipeline-host-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/pipeline-host-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.PipelineHosts PROPERTIES TIMEOUT 180)
            add_test(NAME NcmaRenderingTests.SceneUiHosts COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --scene-ui-host-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/scene-ui-host-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.SceneUiHosts PROPERTIES TIMEOUT 180)
            add_test(NAME NcmaRenderingTests.M9HotPaths COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --m9-hot-paths "${CMAKE_BINARY_DIR}/m2/plugins" "$<TARGET_FILE:NcmaAnimationKernel>"
                "${CMAKE_SOURCE_DIR}/out/verification/m9/hot-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.M9HotPaths PROPERTIES TIMEOUT 180 RUN_SERIAL TRUE)
            foreach(view_case IN ITEMS Flat2D SceneHud Contracts)
                add_test(NAME NcmaRenderingTests.Export${view_case} COMMAND "${DOTNET_EXECUTABLE}"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                    --export-render-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                    "${CMAKE_SOURCE_DIR}/out/verification/m9/render-${view_case}-$<IF:$<CONFIG:Debug>,Debug,Release>" "${view_case}")
                set_tests_properties(NcmaRenderingTests.Export${view_case} PROPERTIES TIMEOUT 60)
            endforeach()
            add_test(NAME NcmaRenderingTests.SceneUiSurfaces COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --scene-ui-surface-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/scene-ui-surface-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.SceneUiSurfaces PROPERTIES TIMEOUT 60)
            add_test(NAME NcmaRenderingTests.SceneUiInteraction COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --scene-ui-interaction-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/scene-ui-interaction-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.SceneUiInteraction PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.SceneUiRelocatedInteraction COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --scene-ui-relocated-interaction-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/scene-ui-relocated-interaction-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.SceneUiRelocatedInteraction PROPERTIES TIMEOUT 180)
            add_test(NAME NcmaRenderingTests.SceneUiPublication COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --scene-ui-publication-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/scene-ui-publication-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.SceneUiPublication PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.SceneUiPublicationProducts COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --scene-ui-publication-products-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/scene-ui-publication-products-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.SceneUiPublicationProducts PROPERTIES TIMEOUT 180)
            add_test(NAME NcmaRenderingTests.SceneUiJointProducts COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --scene-ui-joint-products-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/scene-ui-joint-products-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.SceneUiJointProducts PROPERTIES TIMEOUT 300)
            add_test(NAME NcmaRenderingTests.ShadowPresets COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --shadow-preset-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/shadow-presets-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.ShadowPresets PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.ShadowFilterImages COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --shadow-filter-image-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/shadow-filter-images-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.ShadowFilterImages PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.ShadowLibrary COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --shadow-library-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/shadow-library-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.ShadowLibrary PROPERTIES TIMEOUT 180)
            add_test(NAME NcmaRenderingTests.ShadowScene COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --shadow-scene-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/shadow-scene-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.ShadowScene PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.ShadowHosts COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --shadow-host-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/shadow-hosts-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.ShadowHosts PROPERTIES TIMEOUT 180)
            add_test(NAME NcmaRenderingTests.ShadowAnimation COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --shadow-animation-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/shadow-animation-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.ShadowAnimation PROPERTIES TIMEOUT 240)
            add_test(NAME NcmaRenderingTests.ShadowBoundaryImages COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --shadow-boundary-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/shadow-boundary-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.ShadowBoundaryImages PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.ShadowJointProducts COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --shadow-joint-products-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m2/shadow-joint-products-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.ShadowJointProducts PROPERTIES TIMEOUT 300)
            add_test(NAME NcmaRenderingTests.ResourceUpdateSafety COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --resource-update-safety-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-6/resource-update-safety-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.ResourceUpdateSafety PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.SceneCandidateSafety COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --scene-candidate-safety-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-6/scene-candidate-safety-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.SceneCandidateSafety PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.SceneExchangeSafety COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --scene-exchange-safety-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-6/scene-exchange-safety-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.SceneExchangeSafety PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.SceneConstructionSafety COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --scene-construction-safety-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-6/scene-construction-safety-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.SceneConstructionSafety PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.PlayerRunnerLifetime COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --player-runner-lifetime-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-6/player-runner-lifetime-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.PlayerRunnerLifetime PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.WindowSurface COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --window-surface-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-6/window-surface-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.WindowSurface PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.GpuDiagnostics COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --renderer-diagnostic-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-6/gpu-diagnostics-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.GpuDiagnostics PROPERTIES TIMEOUT 60)
            add_test(NAME NcmaRenderingTests.GpuTiming COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --gpu-timing-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-7/gpu-timing-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.GpuTiming PROPERTIES TIMEOUT 60)
            add_test(NAME NcmaRenderingTests.GpuWorkTiming COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --gpu-work-timing-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-7/gpu-work-timing-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.GpuWorkTiming PROPERTIES TIMEOUT 60)
            add_test(NAME NcmaRenderingTests.ResourceLedger COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --resource-ledger-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/ecs-e5d/resource-ledger-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.ResourceLedger PROPERTIES TIMEOUT 60)
            add_test(NAME NcmaRenderingTests.RendererMemory COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --renderer-memory-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/ecs-e5d/renderer-memory-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.RendererMemory PROPERTIES TIMEOUT 60)
            add_test(NAME NcmaRenderingTests.MemoryOperationCosts COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --memory-operation-cost-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/ecs-e5d/memory-operation-costs-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.MemoryOperationCosts PROPERTIES TIMEOUT 60)
            add_test(NAME NcmaRenderingTests.ReportSerialization COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --report-serialization-tests
                "${CMAKE_SOURCE_DIR}/out/verification/ecs-e5d/report-serialization-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.ReportSerialization PROPERTIES TIMEOUT 60)
            add_test(NAME NcmaRenderingTests.PresentationCosts COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --presentation-cost-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-7/presentation-costs-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.PresentationCosts PROPERTIES TIMEOUT 90)
            add_test(NAME NcmaRenderingTests.UiCostJoint COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --ui-cost-joint-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-7/ui-cost-joint-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.UiCostJoint PROPERTIES TIMEOUT 90)
            foreach(cost_quality IN ITEMS Off Low Medium High)
                add_test(NAME NcmaRenderingTests.SceneCostJoint${cost_quality} COMMAND "${DOTNET_EXECUTABLE}"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                    --scene-cost-joint-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                    "${CMAKE_SOURCE_DIR}/out/verification/m7-7/scene-cost-joint-${cost_quality}-$<IF:$<CONFIG:Debug>,Debug,Release>" "${cost_quality}")
                set_tests_properties(NcmaRenderingTests.SceneCostJoint${cost_quality} PROPERTIES TIMEOUT 180)
            endforeach()
            add_test(NAME NcmaRenderingTests.GraphicsRecoveryJoint COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --graphics-recovery-joint-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-6/graphics-recovery-joint-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.GraphicsRecoveryJoint PROPERTIES TIMEOUT 300)
            foreach(shadow_quality IN ITEMS Off Low Medium)
                add_test(NAME NcmaRenderingTests.GraphicsRecoveryJoint${shadow_quality} COMMAND "${DOTNET_EXECUTABLE}"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                    --graphics-recovery-joint-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                    "${CMAKE_SOURCE_DIR}/out/verification/m7-6/graphics-recovery-joint-${shadow_quality}-$<IF:$<CONFIG:Debug>,Debug,Release>" "${shadow_quality}")
                set_tests_properties(NcmaRenderingTests.GraphicsRecoveryJoint${shadow_quality} PROPERTIES TIMEOUT 300)
            endforeach()
            add_test(NAME NcmaRenderingTests.EditorLifetime COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --editor-lifetime-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-6/editor-lifetime-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.EditorLifetime PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.EditorGraphicsRecovery COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --editor-graphics-recovery-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-6/editor-graphics-recovery-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.EditorGraphicsRecovery PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.EditorRecoveryLoop COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --editor-recovery-loop-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-6/editor-recovery-loop-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.EditorRecoveryLoop PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.PresentationState COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --presentation-state-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-6/presentation-state-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.PresentationState PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.PlayGraphicsRecovery COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --play-graphics-recovery-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-6/play-graphics-recovery-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.PlayGraphicsRecovery PROPERTIES TIMEOUT 120)
            add_test(NAME NcmaRenderingTests.PlayerGraphicsRecovery COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll"
                --player-graphics-recovery-tests "${CMAKE_BINARY_DIR}/m2/plugins"
                "${CMAKE_SOURCE_DIR}/out/verification/m7-6/player-graphics-recovery-$<IF:$<CONFIG:Debug>,Debug,Release>")
            set_tests_properties(NcmaRenderingTests.PlayerGraphicsRecovery PROPERTIES TIMEOUT 120)
            set_tests_properties(NcmaCandidateGraphicsSmoke PROPERTIES TIMEOUT 60)
            add_test(NAME NcmaPresentationTests COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Presentation.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Presentation.Tests.dll" "${CMAKE_BINARY_DIR}/m2/plugins")
            set_tests_properties(NcmaPresentationTests PROPERTIES TIMEOUT 60)
            add_test(NAME NcmaCandidatePresentationSmoke COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.App/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/NcmaEngine.dll"
                --smoke-test --cpu-only --plugins "${CMAKE_BINARY_DIR}/m2/plugins")
            set_tests_properties(NcmaCandidatePresentationSmoke PROPERTIES TIMEOUT 30)
            add_test(NAME NcmaInteropTests COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Interop.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Interop.Tests.dll" "${CMAKE_BINARY_DIR}/m2/fixtures")
            set_tests_properties(NcmaInteropTests PROPERTIES TIMEOUT 30)
        endif()
        add_test(NAME NcmaApplicationServiceTests COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Application.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Application.Tests.dll" "${CMAKE_SOURCE_DIR}")
        set_tests_properties(NcmaApplicationServiceTests PROPERTIES TIMEOUT 30)
        add_test(NAME NcmaExtensionTests COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Extensions.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Extensions.Tests.dll")
        set_tests_properties(NcmaExtensionTests PROPERTIES TIMEOUT 30 WORKING_DIRECTORY "${CMAKE_SOURCE_DIR}")
        add_test(NAME NcmaEditorServiceTests.PluginManager COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Services.Tests.dll"
            "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m2/plugins" --plugin-manager-tests)
        set_tests_properties(NcmaEditorServiceTests.PluginManager PROPERTIES TIMEOUT 30)
        add_test(NAME NcmaEditorServiceTests.PluginOffline COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Services.Tests.dll"
            "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m9/plugins-offline" --plugin-offline-tests)
        set_tests_properties(NcmaEditorServiceTests.PluginOffline PROPERTIES TIMEOUT 30)
        add_test(NAME NcmaEditorServiceTests.PluginCompileContracts COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Services.Tests.dll"
            "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m9/plugin-contracts" --plugin-compile-contracts)
        set_tests_properties(NcmaEditorServiceTests.PluginCompileContracts PROPERTIES TIMEOUT 30)
        add_test(NAME NcmaEditorServiceTests.PluginCompileHost COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Services.Tests.dll"
            "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m9/plugin-host" --plugin-compile-host)
        set_tests_properties(NcmaEditorServiceTests.PluginCompileHost PROPERTIES TIMEOUT 120)
        add_test(NAME NcmaEditorServiceTests.PluginValidation COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Services.Tests.dll"
            "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m9/plugin-validation" --plugin-validation-tests)
        set_tests_properties(NcmaEditorServiceTests.PluginValidation PROPERTIES TIMEOUT 120)
        add_test(NAME NcmaEditorServiceTests.PluginInstallation COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Services.Tests.dll"
            "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m9/plugin-installation" --plugin-installation-tests)
        set_tests_properties(NcmaEditorServiceTests.PluginInstallation PROPERTIES TIMEOUT 120)
        add_test(NAME NcmaEditorServiceTests.PluginSelection COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Services.Tests.dll"
            "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m9/plugin-selection" --plugin-selection-tests)
        set_tests_properties(NcmaEditorServiceTests.PluginSelection PROPERTIES TIMEOUT 120)
        add_test(NAME NcmaEditorServiceTests.PluginWorkflows COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Services.Tests.dll"
            "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m9/plugin-workflows" --plugin-workflow-tests)
        set_tests_properties(NcmaEditorServiceTests.PluginWorkflows PROPERTIES TIMEOUT 120)
        add_test(NAME NcmaEditorServiceTests.GameExport COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Services.Tests.dll"
            "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m9/game-export" --game-export-tests)
        set_tests_properties(NcmaEditorServiceTests.GameExport PROPERTIES TIMEOUT 120)
        add_test(NAME NcmaEditorServiceTests.ColdCook COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Services.Tests.dll"
            "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m9/cold-cook" --cold-cook-tests)
        set_tests_properties(NcmaEditorServiceTests.ColdCook PROPERTIES TIMEOUT 120)
        add_test(NAME NcmaEditorServiceTests.ExportTransaction COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Services.Tests.dll"
            "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m9/transactions" --export-transaction-tests)
        set_tests_properties(NcmaEditorServiceTests.ExportTransaction PROPERTIES TIMEOUT 120)
        if(WIN32)
            # Read-only source for the allow-listed native DLLs, cooked shaders,
            # import worker and notices. These tests never deploy an Editor.
            set(NCMA_M9_RUNTIME_ASSETS "${CMAKE_SOURCE_DIR}/out/bin" CACHE PATH "Prepared runtime resources for M9 export")
            set(NCMA_M9_OFFLINE_FEED "cache" CACHE STRING "Flat offline nupkg folder or cache for M9 self-contained tests")
            option(NCMA_M9_LONG_TESTS "Run the Release one-hour relocated real player (M9 acceptance)" OFF)
            if(NCMA_M9_LONG_TESTS)
                add_test(NAME NcmaWindowsGame.Soak CONFIGURATIONS Release COMMAND "${DOTNET_EXECUTABLE}"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/Release/net8.0/Ncma.Editor.Services.Tests.dll"
                    "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m9" --windows-game-soak SelfContained ActionBoth
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Player.App/bin/Release/net8.0"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.CodeGen/bin/Release/netstandard2.0"
                    "${NCMA_M9_RUNTIME_ASSETS}" "${NCMA_M9_OFFLINE_FEED}")
                set_tests_properties(NcmaWindowsGame.Soak PROPERTIES TIMEOUT 4800 RUN_SERIAL TRUE LABELS "M9;WindowsProduct;Long")
            endif()
            set(_m9cfg "$<IF:$<CONFIG:Debug>,Debug,Release>")
            add_test(NAME NcmaEditorServiceTests.M13 COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/${_m9cfg}/net8.0/Ncma.Editor.Services.Tests.dll"
                "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m2/plugins" --m13-tests)
            set_tests_properties(NcmaEditorServiceTests.M13 PROPERTIES TIMEOUT 180 RUN_SERIAL TRUE LABELS "M13")
            # Keep performance experiments serial. Their SDK and saves are unique to the run.
            foreach(_mode IN ITEMS FrameworkDependent SelfContained)
                set(_m13samples Console Guard)
                if(NCMA_BUILD_SOLVER_VARIANTS)
                    list(APPEND _m13samples Flat FlatBox Action ActionBoth)
                endif()
                foreach(_sample IN LISTS _m13samples)
                    if(_sample MATCHES "^(Console|Guard)$")
                        set(_m13task --m13-game-tests)
                    else()
                        set(_m13task --m13-pack-tests)
                    endif()
                    set(_m13product "NcmaWindowsGame.M13.${_mode}.${_sample}")
                    add_test(NAME "${_m13product}" COMMAND "${DOTNET_EXECUTABLE}"
                        "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/${_m9cfg}/net8.0/Ncma.Editor.Services.Tests.dll"
                        "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m13" "${_m13task}" "${_mode}" "${_sample}"
                        "${CMAKE_SOURCE_DIR}/managed/Ncma.Player.App/bin/${_m9cfg}/net8.0"
                        "${CMAKE_SOURCE_DIR}/managed/Ncma.CodeGen/bin/${_m9cfg}/netstandard2.0"
                        "${NCMA_M9_RUNTIME_ASSETS}" "${NCMA_M9_OFFLINE_FEED}")
                    set_tests_properties("${_m13product}" PROPERTIES TIMEOUT 2700 RUN_SERIAL TRUE LABELS "M13;WindowsProduct")
                endforeach()
            endforeach()
            add_test(NAME NcmaEditorServiceTests.M12 COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/${_m9cfg}/net8.0/Ncma.Editor.Services.Tests.dll"
                "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m12" --m12-tests)
            set_tests_properties(NcmaEditorServiceTests.M12 PROPERTIES TIMEOUT 300 RUN_SERIAL TRUE LABELS "M12")
            add_test(NAME NcmaEditorServiceTests.M11Host COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/${_m9cfg}/net8.0/Ncma.Editor.Services.Tests.dll"
                "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m2/plugins" --m11-host-tests)
            set_tests_properties(NcmaEditorServiceTests.M11Host PROPERTIES TIMEOUT 300 RUN_SERIAL TRUE LABELS "M11;WindowsProduct")
            add_test(NAME NcmaEditorServiceTests.M11Workspace COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/${_m9cfg}/net8.0/Ncma.Editor.Services.Tests.dll"
                "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m11" --m11-workspace-tests)
            set_tests_properties(NcmaEditorServiceTests.M11Workspace PROPERTIES TIMEOUT 300 RUN_SERIAL TRUE LABELS "M11")
            add_test(NAME NcmaEditorServiceTests.M10Workspace COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/${_m9cfg}/net8.0/Ncma.Editor.Services.Tests.dll"
                "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m10" --m10-workspace-tests)
            set_tests_properties(NcmaEditorServiceTests.M10Workspace PROPERTIES TIMEOUT 900 RUN_SERIAL TRUE LABELS "M10")
            add_test(NAME NcmaEditorServiceTests.M10Host COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/${_m9cfg}/net8.0/Ncma.Editor.Services.Tests.dll"
                "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m2/plugins" --m10-host-tests)
            set_tests_properties(NcmaEditorServiceTests.M10Host PROPERTIES TIMEOUT 300 RUN_SERIAL TRUE LABELS "M10;WindowsProduct")
            foreach(_mode IN ITEMS FrameworkDependent SelfContained)
                foreach(_story IN ITEMS Console Guard)
                    set(_m12product "NcmaWindowsGame.M12.${_mode}.${_story}")
                    add_test(NAME "${_m12product}" COMMAND "${DOTNET_EXECUTABLE}"
                        "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/${_m9cfg}/net8.0/Ncma.Editor.Services.Tests.dll"
                        "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m12" --m12-game-tests "${_mode}" "${_story}"
                        "${CMAKE_SOURCE_DIR}/managed/Ncma.Player.App/bin/${_m9cfg}/net8.0"
                        "${CMAKE_SOURCE_DIR}/managed/Ncma.CodeGen/bin/${_m9cfg}/netstandard2.0"
                        "${NCMA_M9_RUNTIME_ASSETS}" "${NCMA_M9_OFFLINE_FEED}")
                    set_tests_properties("${_m12product}" PROPERTIES TIMEOUT 1500 RUN_SERIAL TRUE LABELS "M12;WindowsProduct")
                endforeach()
                set(_m11product "NcmaWindowsGame.M11.${_mode}")
                add_test(NAME "${_m11product}" COMMAND "${DOTNET_EXECUTABLE}"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/${_m9cfg}/net8.0/Ncma.Editor.Services.Tests.dll"
                    "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m11" --m11-game-tests "${_mode}" Prefabs
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Player.App/bin/${_m9cfg}/net8.0"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.CodeGen/bin/${_m9cfg}/netstandard2.0"
                    "${NCMA_M9_RUNTIME_ASSETS}" "${NCMA_M9_OFFLINE_FEED}")
                set_tests_properties("${_m11product}" PROPERTIES TIMEOUT 1200 RUN_SERIAL TRUE LABELS "M11;WindowsProduct")
                set(_m10product "NcmaWindowsGame.M10.${_mode}")
                add_test(NAME "${_m10product}" COMMAND "${DOTNET_EXECUTABLE}"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/${_m9cfg}/net8.0/Ncma.Editor.Services.Tests.dll"
                    "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m9" --m10-game-tests "${_mode}" Starter
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Player.App/bin/${_m9cfg}/net8.0"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.CodeGen/bin/${_m9cfg}/netstandard2.0"
                    "${NCMA_M9_RUNTIME_ASSETS}" "${NCMA_M9_OFFLINE_FEED}")
                set_tests_properties("${_m10product}" PROPERTIES TIMEOUT 1800 RUN_SERIAL TRUE LABELS "M10;WindowsProduct")
                # Rebuild the test game, then run only the isolated startup refusals.
                # The incompatible native fixture is never part of an SDK or shipping archive.
                set(_refusal "NcmaWindowsGame.${_mode}.Refusals")
                add_test(NAME "${_refusal}" COMMAND "${DOTNET_EXECUTABLE}"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/${_m9cfg}/net8.0/Ncma.Editor.Services.Tests.dll"
                    "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m9" --windows-game-refusals "${_mode}" Flat
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Player.App/bin/${_m9cfg}/net8.0"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.CodeGen/bin/${_m9cfg}/netstandard2.0"
                    "${NCMA_M9_RUNTIME_ASSETS}" "${NCMA_M9_OFFLINE_FEED}")
                set_tests_properties("${_refusal}" PROPERTIES TIMEOUT 900 RUN_SERIAL TRUE LABELS "M9;WindowsProduct;Negative")
                foreach(_sample IN ITEMS Flat FlatBox Action ActionBoth)
                    set(_name "NcmaWindowsGame.${_mode}.${_sample}")
                    add_test(NAME "${_name}" COMMAND "${DOTNET_EXECUTABLE}"
                        "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/${_m9cfg}/net8.0/Ncma.Editor.Services.Tests.dll"
                        "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m9" --windows-game-tests "${_mode}" "${_sample}"
                        "${CMAKE_SOURCE_DIR}/managed/Ncma.Player.App/bin/${_m9cfg}/net8.0"
                        "${CMAKE_SOURCE_DIR}/managed/Ncma.CodeGen/bin/${_m9cfg}/netstandard2.0"
                        "${NCMA_M9_RUNTIME_ASSETS}" "${NCMA_M9_OFFLINE_FEED}")
                    set_tests_properties("${_name}" PROPERTIES TIMEOUT 900 RUN_SERIAL TRUE LABELS "M9;WindowsProduct")
                endforeach()
            endforeach()
        endif()
        if(WIN32)
            foreach(_ncma_extension_variant IN ITEMS extensions ai-extensions)
                set(_ncma_extension_root "${CMAKE_BINARY_DIR}/m8-5-${_ncma_extension_variant}/bin")
                add_test(NAME "NcmaExtensionTests.Editor.${_ncma_extension_variant}" COMMAND "${DOTNET_EXECUTABLE}"
                    "${_ncma_extension_root}/Ncma.Editor.Services.Tests/$<IF:$<CONFIG:Debug>,debug,release>/Ncma.Editor.Services.Tests.dll"
                    "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m2/plugins" --extension-editor-tests)
                add_test(NAME "NcmaExtensionTests.Player.${_ncma_extension_variant}" COMMAND "${DOTNET_EXECUTABLE}"
                    "${_ncma_extension_root}/Ncma.Player.Tests/$<IF:$<CONFIG:Debug>,debug,release>/Ncma.Player.Tests.dll"
                    "${CMAKE_SOURCE_DIR}" "$<IF:$<CONFIG:Debug>,Debug,Release>" "${CMAKE_BINARY_DIR}/m2/plugins" --extension-player-tests ${_ncma_managed_runtime_args})
                set_tests_properties("NcmaExtensionTests.Editor.${_ncma_extension_variant}" "NcmaExtensionTests.Player.${_ncma_extension_variant}"
                    PROPERTIES TIMEOUT 60 RUN_SERIAL TRUE LABELS "m8.5;optional-extensions" WORKING_DIRECTORY "${CMAKE_SOURCE_DIR}")
            endforeach()
            add_test(NAME NcmaExtensionTests.PackageContracts COMMAND powershell.exe -NoLogo -NoProfile
                -File "${CMAKE_SOURCE_DIR}/scripts/Test-ExtensionPackage.ps1")
            set_tests_properties(NcmaExtensionTests.PackageContracts PROPERTIES TIMEOUT 60 RUN_SERIAL TRUE LABELS "m8.5;package")
            add_test(NAME NcmaExtensionTests.CapturedBuild COMMAND powershell.exe -NoLogo -NoProfile
                -File "${CMAKE_SOURCE_DIR}/scripts/Test-CapturedBuild.ps1")
            set_tests_properties(NcmaExtensionTests.CapturedBuild PROPERTIES TIMEOUT 60 RUN_SERIAL TRUE LABELS "m8.5;captured-build")
        endif()
        add_test(NAME NcmaPoseManagedTests COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Animation.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Animation.Tests.dll" "$<TARGET_FILE:NcmaAnimationKernel>" "${CMAKE_SOURCE_DIR}" "$<IF:$<CONFIG:Debug>,Debug,Release>")
        set_tests_properties(NcmaPoseManagedTests PROPERTIES TIMEOUT 60)
        add_test(NAME NcmaEditorServiceTests COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Services.Tests.dll" "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m2/plugins")
        # Includes bounded real-worker import + normal Editor offscreen/restart workflow.
        set_tests_properties(NcmaEditorServiceTests PROPERTIES TIMEOUT 180)
        if(WIN32)
            include(engine/build/cmake/NcmaWorkflowTests.cmake)
        endif()
        add_test(NAME NcmaEditorServiceTests.UiPackagePreparation COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Services.Tests.dll"
            "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m2/plugins" --ui-package-preparation-tests)
        set_tests_properties(NcmaEditorServiceTests.UiPackagePreparation PROPERTIES TIMEOUT 60)
        add_test(NAME NcmaEditorServiceTests.UiSelection COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Services.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Services.Tests.dll"
            "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m2/plugins" --ui-selection-tests)
        set_tests_properties(NcmaEditorServiceTests.UiSelection PROPERTIES TIMEOUT 60)
        add_test(NAME NcmaPlayerTests COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Player.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Player.Tests.dll"
            "${CMAKE_SOURCE_DIR}" "$<IF:$<CONFIG:Debug>,Debug,Release>" "${CMAKE_BINARY_DIR}/m2/plugins" ${_ncma_managed_runtime_args})
        set_tests_properties(NcmaPlayerTests PROPERTIES TIMEOUT 120)
        if(NCMA_BUILD_M87_SCOPED_TESTS)
            add_test(NAME NcmaPlayerTests.NonApphost COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Player.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Player.Tests.dll"
                "${CMAKE_SOURCE_DIR}" "$<IF:$<CONFIG:Debug>,Debug,Release>" "${CMAKE_BINARY_DIR}/m2/plugins" --non-apphost-tests ${_ncma_managed_runtime_args})
            set_tests_properties(NcmaPlayerTests.NonApphost PROPERTIES TIMEOUT 120 LABELS "m87-supplemental;non-apphost")
            add_test(NAME NcmaPlayerTests.ApphostPartitionContracts COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Player.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Player.Tests.dll"
                --apphost-partition-contract-tests)
            set_tests_properties(NcmaPlayerTests.ApphostPartitionContracts PROPERTIES TIMEOUT 30 LABELS "m87-supplemental;contracts")
            include(engine/build/cmake/NcmaM87ScopedRenderingTests.cmake)
        endif()
        if(WIN32)
            add_test(NAME NcmaEditorDeploymentTests COMMAND powershell.exe -NoLogo -NoProfile
                -File "${CMAKE_SOURCE_DIR}/scripts/Test-EditorDeployment.ps1" -Configuration "$<IF:$<CONFIG:Debug>,Debug,Release>" ${_ncma_package_binding_args})
            set_tests_properties(NcmaEditorDeploymentTests PROPERTIES TIMEOUT 120)
        endif()
        add_test(NAME NcmaModuleTests COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Modules.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Modules.Tests.dll")
        set_tests_properties(NcmaModuleTests PROPERTIES TIMEOUT 60)
        add_test(NAME NcmaModuleTests.AIContracts COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.AI.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.AI.Tests.dll")
        set_tests_properties(NcmaModuleTests.AIContracts PROPERTIES TIMEOUT 60)
        if(WIN32)
            # Four bounded entry points use the actual NCMA_AI product and the
            # existing aggregate harness. Never run these against the default DLL.
            set(_ncma_ai_test_dll "${CMAKE_BINARY_DIR}/m8-4-ai/bin/Ncma.Editor.Services.Tests/$<IF:$<CONFIG:Debug>,debug,release>/Ncma.Editor.Services.Tests.dll")
            add_test(NAME NcmaAiEditorTests.Presenter COMMAND "${DOTNET_EXECUTABLE}" "${_ncma_ai_test_dll}"
                "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m2/plugins" --ai-presenter-tests)
            add_test(NAME NcmaAiEditorTests.Credentials COMMAND "${DOTNET_EXECUTABLE}" "${_ncma_ai_test_dll}"
                "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m2/plugins" --ai-credential-tests)
            add_test(NAME NcmaAiEditorTests.HostLifetime COMMAND "${DOTNET_EXECUTABLE}" "${_ncma_ai_test_dll}"
                "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m2/plugins" --ai-host-lifetime-tests)
            add_test(NAME NcmaAiEditorTests.DomainPresenter COMMAND "${DOTNET_EXECUTABLE}" "${_ncma_ai_test_dll}"
                "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m2/plugins" --ai-domain-presenter-tests)
            set_tests_properties(NcmaAiEditorTests.Presenter NcmaAiEditorTests.Credentials
                NcmaAiEditorTests.HostLifetime NcmaAiEditorTests.DomainPresenter
                PROPERTIES TIMEOUT 60 RUN_SERIAL TRUE LABELS "m8.4;optional-ai"
                WORKING_DIRECTORY "${CMAKE_SOURCE_DIR}")
            add_test(NAME NcmaAiPackageTests.Contracts COMMAND powershell.exe -NoLogo -NoProfile
                -File "${CMAKE_SOURCE_DIR}/scripts/Test-AiCandidatePackage.ps1")
            set_tests_properties(NcmaAiPackageTests.Contracts PROPERTIES TIMEOUT 60 RUN_SERIAL TRUE LABELS "m8.4;package")
            add_test(NAME NcmaAiPackageTests.VerificationInputs COMMAND powershell.exe -NoLogo -NoProfile
                -File "${CMAKE_SOURCE_DIR}/scripts/Test-AiVerificationInputs.ps1")
            set_tests_properties(NcmaAiPackageTests.VerificationInputs PROPERTIES TIMEOUT 60 RUN_SERIAL TRUE LABELS "m8.4;package")
            foreach(_ncma_ai_relocation IN ITEMS DefaultCpu DefaultDx11 AiCpu AiDx11)
                add_test(NAME "NcmaAiPackageTests.Relocated.${_ncma_ai_relocation}" COMMAND powershell.exe -NoLogo -NoProfile
                    -File "${CMAKE_SOURCE_DIR}/scripts/Test-AiRelocatedEditor.ps1"
                    -Configuration "$<IF:$<CONFIG:Debug>,Debug,Release>" -Case "${_ncma_ai_relocation}" ${_ncma_package_binding_args})
                set_tests_properties("NcmaAiPackageTests.Relocated.${_ncma_ai_relocation}"
                    PROPERTIES TIMEOUT 60 RUN_SERIAL TRUE LABELS "m8.4;package")
            endforeach()
            add_test(NAME NcmaAiEditorTests.OfflineHost COMMAND "${DOTNET_EXECUTABLE}" "${_ncma_ai_test_dll}"
                "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}/m2/plugins" --ai-offline-host-tests)
            set_tests_properties(NcmaAiEditorTests.OfflineHost PROPERTIES TIMEOUT 60 RUN_SERIAL TRUE LABELS "m8.4;optional-ai"
                WORKING_DIRECTORY "${CMAKE_SOURCE_DIR}")
            foreach(_ncma_ai_host IN ITEMS DefaultCpu DefaultDx11 AiCpu AiDx11 AiConfiguredCpu AiConfiguredDx11)
                add_test(NAME "NcmaAiPackageTests.ProductHost.${_ncma_ai_host}" COMMAND powershell.exe -NoLogo -NoProfile
                    -File "${CMAKE_SOURCE_DIR}/scripts/Test-AiRelocatedEditor.ps1"
                    -Configuration "$<IF:$<CONFIG:Debug>,Debug,Release>" -Case "${_ncma_ai_host}" -HostProbe
                    -ProbeDll "${_ncma_package_probe_dll}" -DotnetExecutable "${DOTNET_EXECUTABLE}" ${_ncma_package_binding_args})
                set_tests_properties("NcmaAiPackageTests.ProductHost.${_ncma_ai_host}" PROPERTIES TIMEOUT 60 RUN_SERIAL TRUE LABELS "m8.4;package")
            endforeach()
            foreach(_ncma_ai_input IN ITEMS Fingerprint Index CrossShell)
                add_test(NAME "NcmaAiPackageTests.Input.${_ncma_ai_input}" COMMAND powershell.exe -NoLogo -NoProfile
                    -File "${CMAKE_SOURCE_DIR}/scripts/Test-AiCandidateInputs.ps1" -Group "${_ncma_ai_input}")
                set_tests_properties("NcmaAiPackageTests.Input.${_ncma_ai_input}" PROPERTIES TIMEOUT 60 RUN_SERIAL TRUE LABELS "m8.4;package")
            endforeach()
            add_test(NAME NcmaModuleTests.NoPythonProducts COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Modules.Grpc.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Modules.Grpc.Tests.dll"
                "${CMAKE_SOURCE_DIR}" --no-python-products "$<IF:$<CONFIG:Debug>,Debug,Release>" ${_ncma_python_runtime_args} ${_ncma_managed_runtime_args})
            set_tests_properties(NcmaModuleTests.NoPythonProducts PROPERTIES TIMEOUT 180 RUN_SERIAL TRUE)
            if(NCMA_BUILD_M87_SCOPED_TESTS)
                add_test(NAME NcmaModuleTests.NoPythonProducts.NonApphost COMMAND "${DOTNET_EXECUTABLE}"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Modules.Grpc.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Modules.Grpc.Tests.dll"
                    "${CMAKE_SOURCE_DIR}" --no-python-products-non-apphost "$<IF:$<CONFIG:Debug>,Debug,Release>" ${_ncma_python_runtime_args} ${_ncma_managed_runtime_args})
                set_tests_properties(NcmaModuleTests.NoPythonProducts.NonApphost PROPERTIES TIMEOUT 180 RUN_SERIAL TRUE LABELS "m87-supplemental;non-apphost")
                add_test(NAME NcmaModuleTests.ApphostPartitionContracts COMMAND "${DOTNET_EXECUTABLE}"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Modules.Grpc.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Modules.Grpc.Tests.dll" --no-python-apphost-partition-contract-tests)
                set_tests_properties(NcmaModuleTests.ApphostPartitionContracts PROPERTIES TIMEOUT 30 LABELS "m87-supplemental;contracts")
            endif()
            if(NCMA_VERIFY_MODULE_WORKER)
                add_test(NAME NcmaModuleTests.Grpc COMMAND "${DOTNET_EXECUTABLE}"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Modules.Grpc.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Modules.Grpc.Tests.dll"
                    "${CMAKE_SOURCE_DIR}" ${_ncma_python_runtime_args} ${_ncma_managed_runtime_args})
                set_tests_properties(NcmaModuleTests.Grpc PROPERTIES TIMEOUT 300 RUN_SERIAL TRUE)
                add_test(NAME NcmaModuleTests.RelocatedClient COMMAND "${DOTNET_EXECUTABLE}"
                    "${CMAKE_SOURCE_DIR}/managed/Ncma.Modules.Grpc.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Modules.Grpc.Tests.dll"
                    "${CMAKE_SOURCE_DIR}" --relocated-client "$<IF:$<CONFIG:Debug>,Debug,Release>" ${_ncma_python_runtime_args} ${_ncma_managed_runtime_args})
                set_tests_properties(NcmaModuleTests.RelocatedClient PROPERTIES TIMEOUT 180 RUN_SERIAL TRUE)
            endif()
        endif()
        add_test(NAME NcmaCodeGenTests COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.CodeGen.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.CodeGen.Tests.dll")
        set_tests_properties(NcmaCodeGenTests PROPERTIES TIMEOUT 60 WORKING_DIRECTORY "${CMAKE_SOURCE_DIR}")
        add_test(NAME NcmaCodeGenTests.BuildContracts COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.CodeGen.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.CodeGen.Tests.dll"
            --build-contracts "${CMAKE_SOURCE_DIR}" $<IF:$<CONFIG:Debug>,Debug,Release> "${DOTNET_EXECUTABLE}")
        add_test(NAME NcmaCodeGenTests.PublishContracts COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.CodeGen.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.CodeGen.Tests.dll"
            --publish-contracts "${CMAKE_SOURCE_DIR}" $<IF:$<CONFIG:Debug>,Debug,Release> "${DOTNET_EXECUTABLE}")
        set_tests_properties(NcmaCodeGenTests.BuildContracts NcmaCodeGenTests.PublishContracts PROPERTIES
            TIMEOUT 3600 RUN_SERIAL TRUE WORKING_DIRECTORY "${CMAKE_SOURCE_DIR}")
        add_test(NAME NcmaManagedHeadlessTests COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Runtime.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Runtime.Tests.dll")
        set_tests_properties(NcmaManagedHeadlessTests PROPERTIES TIMEOUT 30)
        add_test(NAME NcmaSceneDocumentTests COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Scene.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Scene.Tests.dll")
        set_tests_properties(NcmaSceneDocumentTests PROPERTIES TIMEOUT 30)
        add_test(NAME NcmaSceneRenderingTests COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Scene.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Scene.Rendering.Tests.dll")
        set_tests_properties(NcmaSceneRenderingTests PROPERTIES TIMEOUT 60)
        if(NCMA_BUILD_M87_SCOPED_TESTS)
            add_test(NAME NcmaSceneRenderingTests.NonApphost COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Scene.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Scene.Rendering.Tests.dll" --non-apphost-tests)
            set_tests_properties(NcmaSceneRenderingTests.NonApphost PROPERTIES TIMEOUT 60 LABELS "m87-supplemental;non-apphost")
            add_test(NAME NcmaSceneRenderingTests.ApphostPartitionContracts COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Scene.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Scene.Rendering.Tests.dll" --scene-apphost-partition-contract-tests)
            set_tests_properties(NcmaSceneRenderingTests.ApphostPartitionContracts PROPERTIES TIMEOUT 30 LABELS "m87-supplemental;contracts")
        endif()
        add_test(NAME NcmaEditorCoreTests COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Core.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Core.Tests.dll")
        set_tests_properties(NcmaEditorCoreTests PROPERTIES TIMEOUT 30)
        add_test(NAME NcmaAssetTests COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Assets.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Assets.Tests.dll")
        # Includes 64 MiB descriptor parsing and 16384 real file creations; keep all boundary assertions.
        set_tests_properties(NcmaAssetTests PROPERTIES TIMEOUT 180)
        if(WIN32)
            add_test(NAME NcmaAssetImportTests COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Asset.Import.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Asset.Import.Tests.dll"
                "${CMAKE_SOURCE_DIR}" "${CMAKE_BINARY_DIR}" $<IF:$<CONFIG:Debug>,Debug,Release> ${_ncma_managed_runtime_args})
            set_tests_properties(NcmaAssetImportTests PROPERTIES TIMEOUT 120)
        endif()
        # Independent case groups, not a larger timeout for the monolithic harness.
        # Keep every original matrix cell and workload; each process still gets 30s.
        set(ncma_gameplay_groups Core Schedule Recovery SimulationCosts IncrementalGameplay
            IncrementalCommit StructuralBatch Movement Ui Harness Baseline ReadBaseline MemoryV2
            BaselineV2 ReadBaselineV2 DenseDiagnostics ReadDiagnostics)
        foreach(joint_count IN ITEMS 100 1000 4096)
            foreach(joint_workload IN ITEMS none sparse full membership replace)
                list(APPEND ncma_gameplay_groups "Joint.${joint_count}.${joint_workload}")
            endforeach()
        endforeach()
        foreach(gameplay_group IN LISTS ncma_gameplay_groups)
            add_test(NAME "NcmaGameplayTests.${gameplay_group}" COMMAND "${DOTNET_EXECUTABLE}"
                "${CMAKE_SOURCE_DIR}/managed/Ncma.Gameplay.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Gameplay.Tests.dll"
                --group "${gameplay_group}")
            set_tests_properties("NcmaGameplayTests.${gameplay_group}" PROPERTIES TIMEOUT 30)
        endforeach()
        add_test(NAME NcmaEditorTransportTests COMMAND "${DOTNET_EXECUTABLE}"
            "${CMAKE_SOURCE_DIR}/managed/Ncma.Editor.Transport.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Editor.Transport.Tests.dll")
        set_tests_properties(NcmaEditorTransportTests PROPERTIES TIMEOUT 30 WORKING_DIRECTORY "${CMAKE_SOURCE_DIR}")
    endif()
    add_executable(NcmaAnimationTests tests/AnimationTests.cpp)
    target_link_libraries(NcmaAnimationTests PRIVATE NcmaCore NcmaNative)
    if(MSVC)
        target_compile_options(NcmaAnimationTests PRIVATE /W4 /permissive- /utf-8)
    endif()
    add_test(NAME NcmaAnimationTests COMMAND NcmaAnimationTests)
    add_executable(NcmaFbxImportTests tests/FbxImportTests.cpp)
    target_link_libraries(NcmaFbxImportTests PRIVATE NcmaCore NcmaNative NcmaUfbx)
    if(MSVC)
        target_compile_options(NcmaFbxImportTests PRIVATE /W4 /permissive- /utf-8)
    endif()
    add_test(NAME NcmaFbxImportTests COMMAND NcmaFbxImportTests
        "${CMAKE_SOURCE_DIR}/tests/assets/fbx" "${CMAKE_SOURCE_DIR}/out/tests/fbx")
endif()
