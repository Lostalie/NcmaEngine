# Explicit supplements, never substitutes for or disables the original entries.
set(_ncma_scoped_render_dll "${CMAKE_SOURCE_DIR}/managed/Ncma.Rendering.Tests/bin/$<IF:$<CONFIG:Debug>,Debug,Release>/net8.0/Ncma.Rendering.Tests.dll")
foreach(_spec IN ITEMS
    "NcmaRenderingTests|Main|main|none"
    "NcmaRenderingTests.SceneUiHosts|SceneUiHosts|--scene-ui-host-tests|none"
    "NcmaRenderingTests.SceneUiRelocatedInteraction|RelocatedInteraction|--scene-ui-relocated-interaction-tests|none"
    "NcmaRenderingTests.SceneUiPublicationProducts|Publication|--scene-ui-publication-products-tests|none"
    "NcmaRenderingTests.SceneUiJointProducts|Joint|--scene-ui-joint-products-tests|none"
    "NcmaRenderingTests.ShadowJointProducts|ShadowJoint|--shadow-joint-products-tests|none"
    "NcmaRenderingTests.GraphicsRecoveryJoint|Recovery|--graphics-recovery-joint-tests|none"
    "NcmaRenderingTests.GraphicsRecoveryJointOff|RecoveryOff|--graphics-recovery-joint-tests|Off"
    "NcmaRenderingTests.GraphicsRecoveryJointLow|RecoveryLow|--graphics-recovery-joint-tests|Low"
    "NcmaRenderingTests.GraphicsRecoveryJointMedium|RecoveryMedium|--graphics-recovery-joint-tests|Medium")
    string(REPLACE "|" ";" _parts "${_spec}")
    list(GET _parts 0 _original)
    list(GET _parts 1 _profile)
    list(GET _parts 2 _switch)
    list(GET _parts 3 _quality)
    get_property(_timeout TEST "${_original}" PROPERTY TIMEOUT)
    if(NOT _timeout)
        message(FATAL_ERROR "Missing original scoped rendering timeout: ${_original}")
    endif()
    set(_output "${CMAKE_SOURCE_DIR}/out/verification/m8-7/scoped-${_profile}-$<IF:$<CONFIG:Debug>,Debug,Release>")
    if(_profile STREQUAL "Main")
        set(_args "${CMAKE_BINARY_DIR}/m2/plugins"
            "${CMAKE_SOURCE_DIR}/out/verification/m2-8/kernel-$<IF:$<CONFIG:Debug>,Debug,Release>/reference.rgba"
            "${_output}" "${CMAKE_SOURCE_DIR}/tests/assets/m2/render-legacy-reference.json"
            "${CMAKE_SOURCE_DIR}" "$<TARGET_FILE:NcmaImportKernel>")
    else()
        set(_args "${_switch}" "${CMAKE_BINARY_DIR}/m2/plugins" "${_output}")
        if(NOT _quality STREQUAL "none")
            list(APPEND _args "${_quality}")
        endif()
    endif()
    add_test(NAME "${_original}.NonApphost" COMMAND "${DOTNET_EXECUTABLE}" "${_ncma_scoped_render_dll}"
        --non-apphost-tests "${_profile}" ${_args})
    set_tests_properties("${_original}.NonApphost" PROPERTIES TIMEOUT "${_timeout}" LABELS "m87-supplemental;non-apphost")
    if(_profile STREQUAL "Main")
        set_tests_properties("${_original}.NonApphost" PROPERTIES FIXTURES_REQUIRED kernel_reference_image)
    endif()
endforeach()
add_test(NAME NcmaRenderingTests.ApphostPartitionContracts COMMAND "${DOTNET_EXECUTABLE}" "${_ncma_scoped_render_dll}" --rendering-apphost-partition-contract-tests)
set_tests_properties(NcmaRenderingTests.ApphostPartitionContracts PROPERTIES TIMEOUT 30 LABELS "m87-supplemental;contracts")
