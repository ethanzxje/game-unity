# Sea1 and LampRoom — coastal sunset, 2026-12-16

The Sea1 route and room use the same 12.5° sun at azimuth 135° in the bay and 270° in the
local tower frame. Relit clouds have one visible sun, not a photographed double; stars,
moon props and night-only mooring lights are not active. Scene-local sky, two harbour
cubemaps and one offline room cubemap match the sunset. The room remains bluer in
shadow, and the wick illuminates nearby glass and brass without recolouring the entire ocean.
The Intro, offshore swells and shallow cove, rowing, one distant dolphin, birds and signed
night build were retained.

The cylinder/spot art and runtime mirror share the same directional-light transform.
The actual imported Window_Glass intersects the incident ray 1.60 m toward the sun from
the mirror, at approximately (-1.98, 1.45, 0.93) in the room. The mirror still uses its
original left/right grip path, optical tolerance and two-second continuous dwell.
No aim, touch or callback was added to make the wick light automatically. Separate lens
pieces and final lens orientation still gate the main lighthouse beacon.

## Evidence and verification

Local evidence lives in `Builds/sea1-sunset-2026-12-16`. The static views and motion were
captured in the Meta XR Simulator on the Mobile renderer, not on a physical Quest.
`SunsetMirrorInteractionTests` sends actual grip and hand rotations through the controller's
input gateway and the real scene's HandGrabber: parked wrong aim cannot ignite, an interrupted
near-complete dwell resets, completed alignment really lights the flame, and the main beacon remains
gated. The earlier night preview used callback triggers as visual evidence; do not use it to verify
the new sunset interaction. No on-device performance, stereo brightness or comfort claim is made.
