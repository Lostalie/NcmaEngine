@{
    SchemaVersion = 1
    OriginalPolicy = 'M8_6-TestGroups.psd1'
    OriginalCount = 180
    CMakeOption = 'NCMA_BUILD_M87_SCOPED_TESTS'
    DefaultEnabled = $false
    ExpectedSupplementalCount = 17
    # These entries do NOT replace/disable an original or reopen a deferred gate.
    Supplemental = @(
        @{Name='NcmaPlayerTests.NonApphost';Original='NcmaPlayerTests';Switch='--non-apphost-tests';Timeout=120;Role='retained-cases'}
        @{Name='NcmaPlayerTests.ApphostPartitionContracts';Original='NcmaPlayerTests';Switch='--apphost-partition-contract-tests';Timeout=30;Role='partition-controls'}
        @{Name='NcmaRenderingTests.NonApphost';Original='NcmaRenderingTests';Switch='--non-apphost-tests';Profile='Main';Timeout=240;Role='retained-cases'}
        @{Name='NcmaRenderingTests.SceneUiHosts.NonApphost';Original='NcmaRenderingTests.SceneUiHosts';Switch='--non-apphost-tests';Profile='SceneUiHosts';Timeout=180;Role='retained-cases'}
        @{Name='NcmaRenderingTests.SceneUiPublicationProducts.NonApphost';Original='NcmaRenderingTests.SceneUiPublicationProducts';Switch='--non-apphost-tests';Profile='Publication';Timeout=180;Role='retained-cases'}
        @{Name='NcmaRenderingTests.SceneUiJointProducts.NonApphost';Original='NcmaRenderingTests.SceneUiJointProducts';Switch='--non-apphost-tests';Profile='Joint';Timeout=300;Role='retained-cases'}
        @{Name='NcmaRenderingTests.ShadowJointProducts.NonApphost';Original='NcmaRenderingTests.ShadowJointProducts';Switch='--non-apphost-tests';Profile='ShadowJoint';Timeout=300;Role='retained-cases'}
        @{Name='NcmaRenderingTests.GraphicsRecoveryJoint.NonApphost';Original='NcmaRenderingTests.GraphicsRecoveryJoint';Switch='--non-apphost-tests';Profile='Recovery';Timeout=300;Role='retained-cases'}
        @{Name='NcmaRenderingTests.GraphicsRecoveryJointOff.NonApphost';Original='NcmaRenderingTests.GraphicsRecoveryJointOff';Switch='--non-apphost-tests';Profile='RecoveryOff';Timeout=300;Role='retained-cases'}
        @{Name='NcmaRenderingTests.GraphicsRecoveryJointLow.NonApphost';Original='NcmaRenderingTests.GraphicsRecoveryJointLow';Switch='--non-apphost-tests';Profile='RecoveryLow';Timeout=300;Role='retained-cases'}
        @{Name='NcmaRenderingTests.GraphicsRecoveryJointMedium.NonApphost';Original='NcmaRenderingTests.GraphicsRecoveryJointMedium';Switch='--non-apphost-tests';Profile='RecoveryMedium';Timeout=300;Role='retained-cases'}
        @{Name='NcmaRenderingTests.ApphostPartitionContracts';Original='NcmaRenderingTests';Switch='--rendering-apphost-partition-contract-tests';Timeout=30;Role='partition-controls'}
        @{Name='NcmaRenderingTests.SceneUiRelocatedInteraction.NonApphost';Original='NcmaRenderingTests.SceneUiRelocatedInteraction';Switch='--non-apphost-tests';Profile='RelocatedInteraction';Timeout=180;Role='retained-cases'}
        @{Name='NcmaModuleTests.NoPythonProducts.NonApphost';Original='NcmaModuleTests.NoPythonProducts';Switch='--no-python-products-non-apphost';Timeout=180;Role='retained-cases'}
        @{Name='NcmaModuleTests.ApphostPartitionContracts';Original='NcmaModuleTests.NoPythonProducts';Switch='--no-python-apphost-partition-contract-tests';Timeout=30;Role='partition-controls'}
        @{Name='NcmaSceneRenderingTests.NonApphost';Original='NcmaSceneRenderingTests';Switch='--non-apphost-tests';Timeout=60;Role='retained-cases'}
        @{Name='NcmaSceneRenderingTests.ApphostPartitionContracts';Original='NcmaSceneRenderingTests';Switch='--scene-apphost-partition-contract-tests';Timeout=30;Role='partition-controls'}
    )
    # Code coverage routing implemented; real retained-case acceptance still pending.
    OtherMixedEntriesPending = @()
}
