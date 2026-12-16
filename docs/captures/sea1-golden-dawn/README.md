# Sea1 — golden dawn and live coastal wildlife, 2026-12-16

A low warm-yellow dawn sun, pale blue upper sky and gold horizon/glint replace the pink sunset. The
shoreward optical bed, jade shallow water, visible wave shape and wash are unchanged. Separate authored
sky, harbour and gallery cubemaps exactly follow the local dawn look. The existing Intro and voice lines
were kept; a prerecorded puzzle hint still mentions the evening.

The gallery uses the same valid vector as the earlier tested sunset. The visual shaft intersects the
imported glazing 1.60 m toward the sun from the mirror. A held physical swivel aligns the real ray with
the wick; a miss or interruption resets the 2-second continuous dwell. The local flame stays off until
alignment; completing the lens still gates the tower beam. The Simulator take does not call a lighting
callback: scripted grip and wrist pose go through the existing input gateway and player grabber.

Sea1 uses four original coastal forms: soft broad-winged gull, pointed fork-tailed tern, a long-necked
low-flying cormorant, and one dolphin at a time. No fish shoals. Pooled animals have no rigidbody,
collider or gameplay response. After initial sightings, farther encounters can be selected as the boat
advances. A seeded head-and-bow view gate keeps targets in a useful part of the player's view, only at
distance and outside shoreline exclusions. No gaze forcing. Loose intervals, independent flock members
and alternating preferred sides keep most visits different. Perching uses two actual rock tops at
(5.936, 5.516, -35.450) and (-6.667, 6.869, 40.258), checking a 22 cm stance against both LODs, not
legacy colliders. Tern/cormorant/gull landing meshes are 444/532/588 triangles. The one dolphin has
1,188 triangles and produces short entry/re-entry effects at the true wave height. At most three
breaches per visit; the game skips them if it cannot place a safe visible arc.

Private visual and test artifacts are in `Builds/sea1-golden-dawn-2026-12-16`. A physical Quest was not
attached; the real game uses the Meta XR Simulator here. A simulated hand or scenario stroke does not
measure on-device frame pacing or comfort.
