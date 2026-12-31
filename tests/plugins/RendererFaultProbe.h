#pragma once
#ifndef NCMA_GRAPHICS_PROBE
#error "Test-only graphics probes must never be included in a production renderer."
#endif
#include <cstdint>

// One-shot, owner-thread-only faults. No configuration, environment or command
// line option in the Player can enable these in a production DLL.
namespace Ncma::FaultProbe {
inline thread_local uint32_t next{};
constexpr uint32_t Diagnostic=101, WrongBackend=102, MissingFeature=103;
constexpr uint32_t StaleAcquire=104, StalePresent=105, Suboptimal=106, NoQueue=107;
inline bool take(uint32_t point) noexcept {
    if(next!=point)return false;
    next=0;
    return true;
}
}
