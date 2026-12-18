using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Draws what the mirror's reflected sunlight tells the player (02-gameplay.md §5 step 3, playtest 2026-12-18): the
    /// reflected beam, the light spot on the surface it lands on (warmer and brighter near the wick), the faint gold aim
    /// halo on the wick while the mirror is held, and the dwell progress ring. <see cref="LampPuzzleController"/> decides
    /// and calls <see cref="Show"/> every frame; nothing here reads input or changes the puzzle. No allocations per frame.
    /// </summary>
    public sealed class MirrorLightView : MonoBehaviour
    {
        [Tooltip("Quad of the light spot (MyVrGame/SoftSpot), faces +Z out of the surface.")]
        [SerializeField] private Renderer spot;
        [Tooltip("Visible reflected ray (root along +Z, unit length; scaled to the spot).")]
        [SerializeField] private Transform beam;
        [Tooltip("Quad of the aim halo at the wick (ring).")]
        [SerializeField] private Renderer halo;
        [Tooltip("Quad of the dwell progress ring at the wick.")]
        [SerializeField] private Renderer ring;
        [Tooltip("Aim halo colour (gold); its alpha comes from the tuning's pulse.")]
        [SerializeField] private Color haloColor = new Color(1f, 0.80f, 0.35f, 1f);
        [Tooltip("Progress ring colour.")]
        [SerializeField] private Color ringColor = new Color(1f, 0.86f, 0.50f, 0.95f);
        [Tooltip("The halo and the ring float this far in front of the wick, toward the eyes, so the burner does not hide them, m.")]
        [SerializeField] private float markerLift = 0.12f;
        [Tooltip("The spot sits this far out of the surface it lands on, m.")]
        [SerializeField] private float surfaceLift = 0.006f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ArcId = Shader.PropertyToID("_Arc");

        private static readonly int TurnId = Shader.PropertyToID("_Turn");
        private MaterialPropertyBlock block;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            SetActive(halo, false);
            SetActive(ring, false);
        }

        /// <summary>One frame of the mirror's light. Directions are unit vectors; sizes and colours come from the tuning.</summary>
        public void Show(in MirrorLightFrame f, PuzzleTuning tuning)
        {
            if (block == null)
            {
                return;
            }
            SetActive(spot, f.Lit);
            bool beamOn = f.Lit && f.BeamVisible;
            if (beam != null && beam.gameObject.activeSelf != beamOn)
            {
                beam.gameObject.SetActive(beamOn);
            }
            if (f.Lit && spot != null)
            {
                Transform t = spot.transform;
                t.SetPositionAndRotation(f.Point + f.SurfaceNormal * surfaceLift, Quaternion.LookRotation(-f.SurfaceNormal));
                // A spot on the wick grows a little as the dwell fills: the wick glows hotter.
                float size = tuning.mirrorSpotSize * (1f + 0.35f * f.Progress);
                t.localScale = new Vector3(size, size, size);
                Color c = Color.Lerp(tuning.mirrorSpotCold, tuning.mirrorSpotHot, f.Heat);
                c.a = Mathf.Clamp01(c.a * (1f + 0.5f * f.Progress));
                Paint(spot, c, 1f);
            }
            if (beamOn)
            {
                beam.SetPositionAndRotation(f.Origin, Quaternion.LookRotation(f.Point - f.Origin));
                beam.localScale = new Vector3(1f, 1f, Mathf.Max(0.01f, Vector3.Distance(f.Origin, f.Point)));
            }

            bool haloOn = f.AimHint;
            SetActive(halo, haloOn);
            if (haloOn)
            {
                Face(halo.transform, f.Wick, f.Eye, tuning.mirrorHaloSize);
                Color c = haloColor;
                c.a = MirrorAim.HaloAlpha(f.Time, tuning.mirrorHaloAlpha.x, tuning.mirrorHaloAlpha.y, tuning.mirrorHaloPeriod);
                Paint(halo, c, 1f);
            }
            bool lens = f.LensTurn != 0f;
            bool ringOn = lens || (f.Progress > 0f && f.Progress < 1f);
            SetActive(ring, ringOn);
            if (ringOn)
            {
                Face(ring.transform, f.Wick, f.Eye, lens ? 0.11f : tuning.mirrorRingSize);
                Paint(ring, ringColor, f.Progress, f.LensTurn);
            }
        }

        private void Paint(Renderer r, Color color, float arc, float turn = 0f)
        {
            block.Clear();
            block.SetColor(BaseColorId, color);
            block.SetFloat(ArcId, arc);
            block.SetFloat(TurnId, turn);
            r.SetPropertyBlock(block);
        }

        /// <summary>Turn a marker at the wick toward the player's eyes (a world object, not the camera).</summary>
        private void Face(Transform t, Vector3 at, Vector3 eye, float size)
        {
            Vector3 toEye = eye - at;
            if (toEye.sqrMagnitude < 1e-6f)
            {
                toEye = Vector3.forward;
            }
            toEye.Normalize();
            t.SetPositionAndRotation(at + toEye * markerLift, Quaternion.LookRotation(-toEye, Vector3.up));
            t.localScale = new Vector3(size, size, size);
        }

        private static void SetActive(Renderer r, bool on)
        {
            if (r != null && r.gameObject.activeSelf != on)
            {
                r.gameObject.SetActive(on);
            }
        }
    }
}
