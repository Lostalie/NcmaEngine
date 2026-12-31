#include "RendererFaultProbe.h"

extern "C" __declspec(dllexport) uint32_t __cdecl ncma_test_graphics_fault(uint32_t point) noexcept {
    const auto pending=Ncma::FaultProbe::next;
    Ncma::FaultProbe::next=point;
    return pending;
}
