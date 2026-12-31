#ifndef NCMA_RENDERER_DEVICE_H
#define NCMA_RENDERER_DEVICE_H
#include "NcmaPlugin.h"
/* Query 25/v1. The table identifies the compiled module before window creation.
   read() requires a live device handle. All strings are copied NUL-terminated UTF-8.
   These wire numbers are independent of any engine-internal/backend enums. */
typedef enum NcmaDeviceBackendV1 {
    NCMA_DEVICE_DX11=1, NCMA_DEVICE_VULKAN=2, NCMA_DEVICE_OPENGL=3
} NcmaDeviceBackendV1;
typedef enum NcmaDeviceFeatureV1 {
    NCMA_FEATURE_RGBA8=1, NCMA_FEATURE_SRGB=2, NCMA_FEATURE_HDR16=4,
    NCMA_FEATURE_DEPTH32=8, NCMA_FEATURE_COMPUTE=16, NCMA_FEATURE_SYNC=32,
    NCMA_FEATURE_TIMESTAMPS=64, NCMA_FEATURE_VALIDATION=128,
    NCMA_FEATURE_SYNC_VALIDATION=256, NCMA_FEATURE_RESET_NOTIFICATION=512,
    NCMA_FEATURE_CUBE=1024, NCMA_FEATURE_LINEAR=2048, NCMA_FEATURE_READBACK=4096
} NcmaDeviceFeatureV1;
typedef struct NcmaRendererDeviceV1 {
    uint32_t struct_size,version,backend,pure_ui;
    uint64_t generation,features;
    uint32_t api_major,api_minor,api_patch,max_dimension;
    uint32_t vendor_id,device_id,samples,reserved;
    char adapter[256],driver[128];
} NcmaRendererDeviceV1;
typedef uint32_t (NCMA_CALL *NcmaReadRendererDeviceV1)(uint64_t,uint64_t,NcmaRendererDeviceV1*,NcmaErrorV1*);
typedef struct NcmaRendererDeviceApiV1 {
    uint32_t struct_size,version,backend,reserved;
    NcmaReadRendererDeviceV1 read;
} NcmaRendererDeviceApiV1;
#ifdef __cplusplus
static_assert(sizeof(NcmaRendererDeviceV1)==448 && sizeof(NcmaRendererDeviceApiV1)==24);
#endif
#endif
