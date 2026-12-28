// Editor viewport only. Reconstruct the XZ plane at y=0 in the existing image
// pass, so the guide never enters the world's color, picking or post processing.
struct PS_INPUT {
    float4 pos : SV_POSITION;
    float4 col : COLOR0;
    float2 uv : TEXCOORD0;
    nointerpolation uint alphaOnly : TEXCOORD1;
};
cbuffer SceneGrid : register(b0) {
    row_major float4x4 viewProjection;
    float3 eye;
    float hasDepth;
    float4 viewport;
};
SamplerState imageSampler : register(s0);
Texture2D sceneColor : register(t0);
Texture2D<float> sceneDepth : register(t1);

float lines(float2 ground, float2 footprint, float stepSize) {
    float2 pixels = abs(frac(ground / stepSize + 0.5) - 0.5) * stepSize / footprint;
    // Fade the whole subdivision together so receding squares never turn into stripes.
    float spacing = stepSize / max(footprint.x, footprint.y);
    return (1 - smoothstep(0.05, 1.0, min(pixels.x, pixels.y))) * smoothstep(4.5, 12.0, spacing);
}

float4 main(PS_INPUT input) : SV_Target {
    float4 color = sceneColor.Sample(imageSampler, input.uv) * input.col;
    // Solve clip.xy = ndc * clip.w for X and Z. Works with both perspective
    // and orthographic cameras, without unprojecting an imprecise far point.
    // SceneRenderSession truncates camera extents to whole pixels. Its depth
    // image covers just that region, while sceneColor spans the whole target.
    uint width, height;
    sceneColor.GetDimensions(width, height);
    float2 target = float2(width, height);
    float2 size = max(1.0, floor(viewport.zw * target));
    float2 uv = (input.uv - viewport.xy) * target / size;
    float2 ndc = uv * float2(2, -2) + float2(-1, 1);
    float2 a = viewProjection[0].xy - ndc * viewProjection[0].w;
    float2 b = viewProjection[2].xy - ndc * viewProjection[2].w;
    float2 c = ndc * viewProjection[3].w - viewProjection[3].xy;
    float det = a.x * b.y - a.y * b.x;
    float2 ground = float2(c.x * b.y - c.y * b.x, a.x * c.y - a.y * c.x)
        / (abs(det) > 1e-10 ? det : 1e-10);
    float2 zw = ground.x * viewProjection[0].zw + ground.y * viewProjection[2].zw + viewProjection[3].zw;
    // Evaluate derivatives before clipping the horizon or discarding occluded pixels.
    float2 dx = ddx(ground), dy = ddy(ground);
    float2 footprint = max(sqrt(dx * dx + dy * dy), 1e-6);
    if (any(uv < 0) || any(uv >= 1) || abs(det) <= 1e-10 || zw.y <= 0 || zw.x < 0 || zw.x >= zw.y) return color;
    if (hasDepth > 0) {
        float depth = sceneDepth.Load(int3(min(uv * size, size - 1), 0));
        if (zw.x > (depth + 0.000001) * zw.y) return color;
    }

    // Cross-fade adjacent decades as the projected spacing changes.
    float level = clamp(log10(max(footprint.x, footprint.y) * 10.0), -4, 4);
    float unit = pow(10.0, floor(level));
    float blend = smoothstep(0.1, 0.96, frac(level));
    float fine = lines(ground, footprint, unit);
    float medium = lines(ground, footprint, unit * 10);
    float major = lines(ground, footprint, unit * 100);
    float alpha = max(fine * 0.145 * (1 - blend),
                      max(medium * lerp(0.26, 0.145, blend), major * 0.26 * blend));
    float2 axis = 1 - smoothstep(0.22, 1.36, abs(ground) / footprint);
    float grazing = abs(eye.y) / max(length(float3(ground - eye.xz, eye.y)), 1e-6);
    if (viewProjection[3].w == 1 && all(float3(viewProjection[0].w, viewProjection[1].w, viewProjection[2].w) == 0)) {
        // The rays of an orthographic camera are parallel, independent of eye height.
        float3 ray = float3(viewProjection[0].z, viewProjection[1].z, viewProjection[2].z);
        grazing = abs(ray.y) / max(length(ray), 1e-12);
    }
    float fade = smoothstep(0.025, 0.22, grazing);
    float3 result = lerp(color.rgb, float3(0.57, 0.64, 0.73), alpha);
    result = lerp(result, float3(0.48, 0.77, 0.28), 0.65 * axis.x);
    result = lerp(result, float3(0.94, 0.29, 0.34), 0.66 * axis.y);
    return float4(lerp(color.rgb, result, fade), color.a);
}
