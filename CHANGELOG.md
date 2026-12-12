# HdrRender changelog

## 1.5.1 — 2026-12-12

- Build the DX11 code into the plugin assembly instead of a separate `*.Dx11.dll`. Pulsar compiles one assembly per hub entry, so PluginHub installs never received the satellite; DX11 hub users now get the full DX11 path. The DX11 code is reached only by reflection after Anomaly commits DX11, so Vulkan sessions never load SharpDX or `VRage.Render11`.
- Declare `[assembly: SEVulkan.DualRenderer]` so SE-Vulkan accepts the plugin's DX11 references. Deploy removes a satellite left by an older build.
- Align the source (PluginHub) and MSBuild assembly versions with the release version.

## 1.5.0 — 2026-12-09

- Show Keen auto-exposure in the HDR status on DX11 and Vulkan.
- Declare Anomaly owned-product demand (velocity, depth, Hi-Z, history, reactive mask) while enabled and release it on disposal, so Anomaly can skip producers nobody needs; older Anomaly hosts keep their existing behavior.

## 1.4.1 — 2026-11-01

- Keep the HDR toggle usable on Vulkan and show Windows HDR guidance in Pulsar and Rich HUD instead of hiding or reverting the control.
- Read Windows HDR support through Anomaly's portable display information and cache native display queries for 500 ms to avoid per-update render-worker stalls.
- Forward LDR billboard intensity through Anomaly's optional SetHdrBillboards API on Vulkan, restoring neutral gain when HDR is disabled while preserving DX11 companion behavior.
- Align core, DX11 companion and Pulsar source-build assembly versions.

## 1.4.0 — 2026-10-24

- On Vulkan, register the Display pack and write its uniforms through Anomaly's
  portable TonemapInputs, RenderClock and FullscreenPassRegistry facades. The
  renderer grades it at the tone position into FP16 on an HDR swapchain.
- Apply paper white, UI brightness, UI shoulder and peak to the Vulkan HUD
  through DisplayServices.SetHdrUi, and clear the transform when HDR is disabled.
- On Vulkan, request AllowTearing and LowLatencyMode from the renderer (applied
  live), keep F4 screenshots as EXR beside the paper-white SDR PNG, and show the
  monitor's peak/full-frame luminance, bit depth and Windows HDR state in the
  status.

## 1.3.2 — 2026-10-23

- Honor DisabledAfterCrash on the Vulkan presentation request and release that request on disposal.
- Identify Vulkan as presentation-only while grading/UI controls remain blocked on Anomaly's shared display contract; record the missing capabilities for later host work.

## 1.3.1 — 2026-10-14

- Load the DX11 companion against the live Pulsar core identity and reset the resolver during disposal.
- Keep companion calls behind the operational renderer route and expose readable initialization failures and active-renderer status.
- Build/deploy matched companions with separate intermediates and valid game access grants; remove unnecessary Publicizer use from the core.
- Register diagnostics independently on a dedicated Status page and keep renderer checks on the correct shared identity.

## 1.3.0 — previous release

Release 1.3.0 Vulkan FP16 display path

Version: 1.2.1 -> 1.3.0 (minor).

Changelog:
- Move the DX11 AfterUpscale grade into HdrOutput.Dx11.dll.
- The Pulsar plugin requests an FP16 swapchain through Anomaly display services when the route is Vulkan.
- Shared-bus registration stays on the core assembly.

Co-authored-by: Cursor <cursoragent@cursor.com>
