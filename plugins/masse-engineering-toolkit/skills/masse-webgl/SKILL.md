---
name: masse-webgl
description: Implement, review, and debug browser WebGL rendering, including shaders, GPU resources, context lifecycle, responsive canvases, and measured performance while preserving the application's graphics stack.
---

# WebGL

Use this skill for browser WebGL rendering and its lifecycle. It covers WebGL 1 and 2 as supported by the consuming application; it does not select a graphics library or require a framework migration.

## Scope and preparation

- Read repository instructions and inspect the existing renderer, shaders, build setup, browser targets, dependencies, and tests. Preserve the chosen WebGL version, graphics libraries, language, and public rendering behavior.
- Determine which rendering path owns the canvas, context, animation loop, resources, and resize behavior before changing it. Check whether a framework or library already handles those responsibilities.
- Follow the [technology guide](../masse-softwarearchitecture/TECHNOLOGYGUIDE.md) for the TypeScript recommendation, respecting explicit repository exceptions; do not convert existing JavaScript without an agreed migration. Use [React/Vite](../masse-reactvite/SKILL.md) for React-specific lifecycle, or [Blazor](../masse-blazor/SKILL.md) for Blazor interop and render modes when applicable.
- Use [Software Testing](../masse-softwaretesting/SKILL.md) for test design and [Playwright](../masse-playwright/SKILL.md) for an existing, authorized browser suite. Do not add a renderer, test framework, or dependency merely to follow an example.

## Context and resource lifecycle

- Request the context and attributes required by the existing app; handle unavailable contexts and missing required extensions explicitly. Feature-detect capabilities and limits rather than assuming WebGL 2, particular extensions, or identical hardware support. Only use a fallback that preserves the product's intended behavior.
- Check shader compilation and program linking, surface actionable diagnostics, and avoid treating a blank canvas as success. Validate resource creation and framebuffer completeness where relevant; do not suppress WebGL errors.
- Make ownership of shaders, programs, buffers, textures, framebuffers, listeners, and animation handles explicit. Release application-owned resources when replaced or disposed and avoid leaking duplicate loops on reinitialization. Respect library ownership; do not delete resources it controls.
- Handle context loss without continuing to use invalid GPU objects. Where restoration is supported, rebuild required resources and state after the browser restores the context; report unavailable recovery rather than silently presenting stale output.
- Keep logical canvas dimensions separate from drawing-buffer dimensions. Update the buffer and viewport when layout or device-pixel ratio changes; account for transform and pointer-coordinate conversions. Apply practical size limits supported by the current device.

## Rendering, interaction, and performance

- Keep the frame loop separate from domain state; cancel it when the owning view is disposed and avoid accumulating listeners. Handle visibility, pauses, and resumed timing according to the application's contract.
- Preserve semantic controls, keyboard interaction, focus, and accessible alternatives for information conveyed only by a canvas. Use stable, unambiguous locators for changed controls and existing local UI checks.
- Respect texture origin, cross-origin and pixel-readback restrictions. Treat externally supplied shader code and assets as untrusted; do not weaken security policy or expose secrets in browser code.
- Profile the actual workload and target devices before optimizing. Minimize unnecessary allocations and state changes where measured, bound GPU memory and rendering resolution, and avoid synchronous GPU readbacks in hot paths unless required. Do not promise hardware-independent frame rates.

## Verification

1. Cover rendering-independent calculations and state transitions with the existing test runner. Test failure and cleanup paths at their owning boundaries.
2. With available browser tooling, exercise initialization, resize, interaction, teardown, and context loss/restoration where supported. Verify observable output and relevant errors, not only that calls completed.
3. Check supported viewport and device scenarios and record measured performance conditions. Report unsupported hardware, browser, accessibility, and GPU checks rather than claiming coverage that did not run.

## References

- [MDN WebGL best practices](https://developer.mozilla.org/docs/Web/API/WebGL_API/WebGL_best_practices)
- [MDN WebGL context lost event](https://developer.mozilla.org/docs/Web/API/HTMLCanvasElement/webglcontextlost_event)

Use documentation appropriate to the browser and WebGL version being targeted.
