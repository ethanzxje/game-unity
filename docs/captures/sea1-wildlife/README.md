# Sea1 coastal wildlife — 2026-12-16

> Historical build. The later dolphin/gallery pass removes the shoal completely; the varied gulls remain.


The wildlife is decorative, native to Sea1, and not timed to dialogue or a certain stroke. Production seeds
vary each scene load. Separate seagull and fish clocks choose weighted patterns, explicitly excluding their
immediately previous pattern. Counts, world habitats, heading, phase and spacing vary. Quiet gaps between
events last 14–61 seconds; there are no repeating calls, interactions, colliders, bright effects or camera moves.
Use two fixed seeds for reproduction only; the shipped scene has no configured replay seed.

- Blender gull: a single 688-triangle, 1.51 m wingspan viewport mesh; five individuals maximum, 3,440 visible
  wildlife triangles, no wildlife shadow casters. Actual low crossing, loose staggered group, high lifting arc
  and low windward banking trajectories; surveyed landmark height clearances. Keep the horizon readable.
- Fish: at most seven individuals in one 1.75 m surveyed patch at once, chosen from 18 charted patches in
  the home bay, near the reef, outside the keeper dock and at the offshore stacks. Patches are outside the drive
  corridor; the fish fade around the hull. No extra fish mesh, renderer, camera capture, texture, allocation per
  frame by gameplay code, or global camera depth setting. One bounded local branch evaluates the silhouettes
  along the existing per-eye refracted ray. Surface height, bed depth, spectral attenuation and Fresnel all still
  apply; all other water pixels and water physics are unchanged. Quest GPU/CPU and stereo feel pending.

## Evidence from real XR Simulator play

`Builds/sea1-wildlife-2026-12-16/final/Sea1-Hai-Au-va-Dan-Ca-Hai-Luot.mp4`: four 4.4 s excerpts
from two visits (seed 36 and 65492), at normal game timing, not a continuous chronology or headset footage.
Camera faced the same direction for both gull events, with a single natural seated glance toward each fish patch.
There are no explicitly placed or overlapped animals in the capture, and no changes to animal speed, hands, or
boat controls. It is a silent 720p clip at 30 fps, with matching per-frame evidence in the local `progress.tsv`.

| Replay | First gull sighting | First fish group |
|---|---|---|
| 36 | about 4.1 s, three low crossing gulls | about 12.8 s, five fish, starboard |
| 65492 | about 12.9 s, two higher gliding gulls | about 11.4 s, seven fish, port |

Art behavior references: Cornell Lab [Herring Gull life history](https://www.allaboutbirds.org/guide/American_Herring_Gull/lifehistory)
for loose coastal groups and gliding, and Monterey Bay Aquarium [coastal waters](https://www.montereybayaquarium.org/animals-the-ocean/ecosystems/coastal-waters)
for small coastal schooling fish. These are original stylized animals, not a representation of specific species in the fictional setting.
