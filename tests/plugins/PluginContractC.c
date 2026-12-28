#include "NcmaPlugin.h"
#include "NcmaGui.h"
#include "NcmaPlatform.h"
_Static_assert(sizeof(NcmaPlatformApiV1)==120 && sizeof(NcmaPlatformApiV1_1)==144 && sizeof(NcmaPlatformApiV1_2)==152, "platform original table layouts retained");
_Static_assert(sizeof(NcmaPlatformApiV1_3)==160 && offsetof(NcmaPlatformApiV1_3,cancel_close)==152, "platform close acknowledgement additive table");
_Static_assert(sizeof(NcmaPlatformApiV1_4)==168 && offsetof(NcmaPlatformApiV1_4,create_maximized_window)==160, "platform maximized creation additive table");
_Static_assert(sizeof(NcmaGuiApiV1)==104 && sizeof(NcmaGuiApiV1_4)==112, "scoped toolbar additive table");
_Static_assert(sizeof(NcmaGuiApiV1_8)==128 && sizeof(NcmaGuiApiV1_9)==136 && offsetof(NcmaGuiApiV1_9,render_scene_grid)==128,"GUI scene grid additive table");
_Static_assert(sizeof(NcmaGuiSceneGridV1)==112 && offsetof(NcmaGuiSceneGridV1,view_projection)==32 && offsetof(NcmaGuiSceneGridV1,camera_position)==96,"GUI scene grid camera packet");
_Static_assert(sizeof(NcmaGuiSceneGridRegionV1)==128 && offsetof(NcmaGuiSceneGridRegionV1,viewport)==112,"GUI scene grid camera region");
#include "NcmaPhysics.h"
#include "NcmaRenderer.h"
#include "NcmaRendererFrame.h"
#include "NcmaRendererFault.h"
_Static_assert(sizeof(NcmaRendererFaultV1)==48 && sizeof(NcmaRendererFaultApiV1)==24,"copied renderer diagnostic ABI");
_Static_assert(offsetof(NcmaRendererFaultV1,generation)==16 && offsetof(NcmaRendererFaultV1,native_code)==36,"renderer diagnostic field offsets");
_Static_assert(sizeof(NcmaRendererFrameApiV1)==32 && sizeof(NcmaRendererFrameStateV1)==40,"optional renderer frame lifetime POD");
_Static_assert(offsetof(NcmaRendererFrameApiV1, read)==16 && offsetof(NcmaRendererFrameStateV1, generation)==16,"renderer frame callback/state offsets");
#include "NcmaEnvironmentGpu.h"
#include "NcmaEnvironmentScene.h"
#include "NcmaPostProcess.h"
_Static_assert(sizeof(NcmaPostApiV1)==40&&sizeof(NcmaPostDescriptionV1)==56&&sizeof(NcmaPostProgramV1)==40,"post API/description/program");
_Static_assert(sizeof(NcmaPostPassV1)==32&&sizeof(NcmaPostTargetV1)==16&&sizeof(NcmaPostStatsV1)==72,"post fixed POD");
_Static_assert(sizeof(NcmaEnvironmentBindingV1)==40,"environment binding");
_Static_assert(sizeof(NcmaEnvironmentSceneApiV1)==56,"environment scene API");
_Static_assert(sizeof(NcmaEnvironmentGpuDescriptionV1)==40,"environment GPU description");
_Static_assert(sizeof(NcmaEnvironmentGpuStatsV1)==64,"environment GPU stats");
_Static_assert(sizeof(NcmaEnvironmentGpuApiV1)==56,"environment GPU API");
#include "NcmaResourceRender.h"
#include "NcmaScenePipeline.h"
#include "NcmaSkin.h"
#include "NcmaUiRender.h"
#include "NcmaUiTarget.h"
_Static_assert(sizeof(NcmaUiTargetApiV1)==72 && sizeof(NcmaUiTargetFrameV1)==72 && sizeof(NcmaUiTargetStatsV1)==56,"UI target/lease additive contract");
#include "NcmaText.h"
_Static_assert(sizeof(NcmaTextRequestV1)==48 && sizeof(NcmaTextMetricsV1)==32 && sizeof(NcmaTextApiV1)==88, "Text numerical layout");
_Static_assert(sizeof(NcmaUiVertexV1)==52 && sizeof(NcmaUiBatchV1)==40, "UI vertices/batches");
_Static_assert(sizeof(NcmaUiApiV1)==64 && sizeof(NcmaUiStatsV1)==64 && sizeof(NcmaUiFrameV1)==48, "UI table/stats/frame");
_Static_assert(sizeof(NcmaSkinMeshV5)==56 && sizeof(NcmaSkinPaletteV5)==128 && sizeof(NcmaSkinRequestV5)==24, "skin numerical layout");
_Static_assert(sizeof(NcmaSkinBatchV5)==32 && sizeof(NcmaSkinStatsV5)==96 && sizeof(NcmaSkinApiV5)==56, "skin table/counters");
#include "NcmaPose.h"
#include "NcmaPoseBlend.h"
#include "NcmaPoseLayer.h"
_Static_assert(sizeof(NcmaPoseLayerRequestV1)==40 && sizeof(NcmaPoseLayerStatsV1)==24 && sizeof(NcmaPoseLayerApiV1)==32,"independent pose layer layouts");
_Static_assert(sizeof(NcmaPoseBlendRequestV1)==32 && sizeof(NcmaPoseBlendStatsV1)==24 && sizeof(NcmaPoseBlendApiV1)==32,"independent pose blend layouts");
_Static_assert(sizeof(NcmaPoseTrsV1)==40 && sizeof(NcmaPoseKeyV1)==48 && sizeof(NcmaPoseBoneV1)==44,"pose TRS/key/bone layout");
_Static_assert(sizeof(NcmaPoseRequestV1)==40 && sizeof(NcmaPoseMatrixV1)==64 && sizeof(NcmaPoseApiV1)==72,"pose batch/table layout");
_Static_assert(sizeof(NcmaScenePipelineDescriptionV4) == 16, "scene pipeline description");
_Static_assert(sizeof(NcmaScenePassV4) == 16, "scene stage POD");
_Static_assert(sizeof(NcmaSceneDrawV4) == 256, "scene draw POD");
_Static_assert(sizeof(NcmaSceneFrameV4) == 240, "scene frame POD");
_Static_assert(sizeof(NcmaScenePipelineStatsV4) == 72, "scene pipeline counters");
_Static_assert(sizeof(NcmaScenePipelineApiV4) == 48, "scene pipeline table");
_Static_assert(offsetof(NcmaSceneFrameV4, light_view_projection) == 160, "light projection offset");
#include "NcmaImage.h"
_Static_assert(sizeof(NcmaImageInfoV1) == 32, "image info");
_Static_assert(sizeof(NcmaTextureDescriptionV3) == 48, "texture description");
_Static_assert(sizeof(NcmaMaterialDescriptionV3) == 160, "material description");
_Static_assert(sizeof(NcmaResourceDrawV3) == 240, "typed draw");
_Static_assert(sizeof(NcmaResourceFrameV3) == 136, "typed frame");
_Static_assert(sizeof(NcmaResourceStatsV3) == 72, "resource counters");
_Static_assert(sizeof(NcmaResourceRenderApiV3) == 72, "resource table");
_Static_assert(sizeof(NcmaRendererApiV1) == 136, "renderer original table");
_Static_assert(sizeof(NcmaRendererApiV1_1) == 144, "renderer reference 1.1 table");
_Static_assert(sizeof(NcmaRendererApiV1_2) == 152, "renderer additive 1.2 table");
_Static_assert(offsetof(NcmaRendererApiV1_2, query_scene_render) == 144, "renderer scene query offset");
_Static_assert(sizeof(NcmaSceneRenderApiV1) == 48, "scene render service");
_Static_assert(sizeof(NcmaSceneRenderApiV2) == 56, "bind-pose service");
_Static_assert(offsetof(NcmaSceneRenderApiV2, create_bind_pose_mesh) == 48, "bind-pose operation offset");
_Static_assert(sizeof(NcmaBindPoseMeshDescriptionV2) == 64, "bind-pose descriptor");
_Static_assert(sizeof(NcmaMeshDescriptionV1) == 48, "static mesh description");
_Static_assert(sizeof(NcmaGpuMeshV1) == 16, "GPU handle and generation");
_Static_assert(sizeof(NcmaMeshDrawV1) == 112, "static draw");
_Static_assert(sizeof(NcmaMeshFrameV1) == 64, "static frame");
_Static_assert(sizeof(NcmaSceneRenderStatsV1) == 56, "static counters");
_Static_assert(sizeof(NcmaPhysicsApiV1) == 144, "physics function table");
_Static_assert(sizeof(NcmaPhysicsApiV1_1) == 152, "physics 1.1 table");
_Static_assert(sizeof(NcmaPhysicsApiV1_2) == 160, "physics 1.2 table");
_Static_assert(sizeof(NcmaCharacterApiV1) == 80, "character table");
_Static_assert(sizeof(NcmaCapsuleDescriptionV1) == 72 && sizeof(NcmaCollisionBoxV1) == 72, "character descriptions");
_Static_assert(sizeof(NcmaCharacterVelocityV1) == 40 && sizeof(NcmaCharacterStateV1) == 104, "character state");
_Static_assert(sizeof(NcmaCharacterContactV1) == 64 && sizeof(NcmaCharacterStepReceiptV1) == 16, "character contacts");
_Static_assert(sizeof(NcmaPhysicsRayV1) == 40 && sizeof(NcmaPhysicsCapsuleSweepV1) == 64 && sizeof(NcmaPhysicsQueryHitV1) == 64, "numeric queries");
_Static_assert(sizeof(NcmaPhysicsCountersV1) == 72, "physics counters");
_Static_assert(sizeof(NcmaPhysicsStatsV1) == 88, "physics stats");
_Static_assert(sizeof(NcmaPhysicsBodyState3DV1) == 64, "physics state3");
_Static_assert(sizeof(NcmaErrorV1) == 528, "error layout");
_Static_assert(sizeof(NcmaModuleStatusV1) == 32, "status layout");
_Static_assert(sizeof(NcmaModuleApiV1) == 56, "x64 API layout");
_Static_assert(offsetof(NcmaModuleApiV1, initialize) == 24, "API offset");
#include "NcmaRendererTiming.h"
_Static_assert(sizeof(NcmaGpuSampleV1)==72, "GPU sample POD");
_Static_assert(sizeof(NcmaRendererTimingApiV1)==24, "GPU timing table");
_Static_assert(sizeof(NcmaGpuWorkSampleV1)==88 && sizeof(NcmaRendererWorkTimingApiV1)==24, "GPU work timing layout");
_Static_assert(offsetof(NcmaGpuSampleV1, generation)==16 && offsetof(NcmaGpuSampleV1, milliseconds)==56, "GPU timing offsets");
int main(void) { return NCMA_MODULE_ABI_MAJOR != 1; }
