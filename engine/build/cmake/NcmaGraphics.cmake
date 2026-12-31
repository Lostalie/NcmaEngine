# The editor remains DX11. Additional Player backends are isolated targets, never
# optional imports of the DX11 DLL. See scripts/Build-M14Windows.ps1 for the offline cook.
option(NCMA_BUILD_VULKAN_PLAYER "Build a Vulkan 1.2 renderer for the Windows Player" OFF)
option(NCMA_BUILD_OPENGL_PLAYER "Build an OpenGL 4.6 renderer for the Windows Player" OFF)
set(NCMA_GRAPHICS_SDK "$ENV{NCMA_GRAPHICS_SDK}" CACHE PATH "Pinned offline graphics SDK")
set(NCMA_PORTABLE_SHADER_ROOT "" CACHE PATH "Backend-specific Shader Cook output parent")
function(ncma_player_renderer api)
    string(TOUPPER "${api}" tag)
    string(TOLOWER "${api}" dir)
    set(target NcmaRenderer${api})
    set(root "${CMAKE_SOURCE_DIR}/engine/source/plugins")
    set(out "${CMAKE_BINARY_DIR}/m2/backends/${api}")
    set(approval "${NCMA_PORTABLE_SHADER_ROOT}/${api}/approval")
    if(NOT EXISTS "${approval}/PortablePrograms.h")
        message(FATAL_ERROR "Cook the ${api} program set first: ${approval}")
    endif()
    add_library(${target} SHARED
        "${root}/portable/Renderer.cpp" "${root}/renderer/EnvironmentCookKernel.cpp"
        "${root}/portable/${dir}/Device.cpp" "${root}/portable/${dir}/Resources.cpp"
        "${root}/portable/${dir}/Pipeline.cpp" "${approval}/PortablePrograms.h")
    target_include_directories(${target} PRIVATE "${root}" "${approval}" "${NCMA_GRAPHICS_SDK}/Include")
    target_compile_definitions(${target} PRIVATE NCMA_PORTABLE_${tag} NCMA_RENDERER_EXPORTS NOMINMAX WIN32_LEAN_AND_MEAN GLFW_INCLUDE_NONE)
    target_compile_options(${target} PRIVATE /W4 /WX /permissive- /utf-8)
    target_link_libraries(${target} PRIVATE NcmaPlatform glfw Ncma::Eigen advapi32 bcrypt)
    set_target_properties(${target} PROPERTIES OUTPUT_NAME NcmaRenderer RUNTIME_OUTPUT_DIRECTORY "${out}"
        ARCHIVE_OUTPUT_DIRECTORY "${out}" PDB_OUTPUT_DIRECTORY "${out}"
        MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")
    if(api STREQUAL "Vulkan")
        target_sources(${target} PRIVATE "${root}/portable/vulkan/Win32Surface.cpp")
        target_link_libraries(${target} PRIVATE "${NCMA_GRAPHICS_SDK}/Lib/vulkan-1.lib")
        foreach(item IN ITEMS vulkan-1.dll VulkanRT-License.txt)
            add_custom_command(TARGET ${target} POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different
                "${NCMA_GRAPHICS_SDK}/Bin/${item}" "$<TARGET_FILE_DIR:${target}>/${item}" VERBATIM)
        endforeach()
    endif()
endfunction()
if(NCMA_BUILD_VULKAN_PLAYER)
    ncma_player_renderer(Vulkan)
endif()
if(NCMA_BUILD_OPENGL_PLAYER)
    ncma_player_renderer(OpenGL)
endif()
