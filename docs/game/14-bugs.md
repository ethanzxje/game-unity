# Bugs

Severity: **S1** crash, blocker, data loss, comfort-breaking, store-check fail · **S2** major feature broken, no
workaround · **S3** minor or has a workaround · **S4** cosmetic. Status: `open` → `fixed` (commit) → `verified`
(test/scenario name) | `wontfix` (reason). A fix adds the test or check that would have caught the bug.
Gates count open bugs by severity (`tools/pipeline/status.py`).

| ID | Title | Severity | Status | Found (date, build, who) | Repro / evidence | Fix |
|---|---|---|---|---|---|---|
| B1 | Water surface shows inside the open hull, over the floor and the paddle in its holder | S2 | fixed (HullMeshTests, WaterMaterialTests.WaterMaterials_DrawAfterTheBoatWaterMask) | 2026-12-12, editor, user | RowingPool, seated view: `docs/captures/boat-water-mask/before.png` | Depth-only lid at the gunwale (`MyVrGame/BoatWaterMask`, queue 2440; opaque water 2490): `docs/captures/boat-water-mask/after.png` |
