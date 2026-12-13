# PROGRESS - world-camp-ruins-study
1. 2026-12-13 ~12:35 AM CT: script written; first build 65/65 pieces, 12 had non-manifold welds from exactly touching parts.
2. ~12:45 AM CT: added the pre-join micro-scale guard; build QC 0 failures; first renders. Broken door top batten floated; fixed (battens at 0.4/0.9 m). First run log archived in _old/build-full-run1.log.
3. ~12:55 AM CT: final build, render, 512 px bake and export done.
4. ~1:00 AM CT: re-import verification of 136 files: all zero (degenerate, sliver, non-manifold, inward, UV, texture, violet, blue-white).
5. 1:24 AM CT: QC PASS WITH CONDITIONS (F1-F7). Pre-fix files archived to _old/pre-F1-F7/.
6. ~1:25-2:10 AM CT: F1-F6 seating fixes (targeted 1 mm step seating, ground fixes, rivet rule) and F7 bump boost; 4 fix builds (intermediate logs in _old/pre-F1-F7/).
7. Final: build QC 0 failures; re-import of 136 files clean; 12 F pieces 0 floating islands; all 65 normal maps pass. Next: QC re-check (-v2 report) via Wesley.

## 2026-12-13 - C1 (QC v2) fixed
1. The study-chest-open-empty bottom board and feet are inset 2 mm. The piece was re-baked and re-exported along with the study-alchemy and master showcases (.glb/.fbx).
2. Verified: 0 coplanar same-facing overlap pairs (down from 32 pairs / 138.48 cm2), 0 floating parts, and every mesh check at 0. The normal map has 54.08% of pixels >10 levels off flat and 8.45 deg mean tilt. There is 0% violet and 0% blue-white.
3. Re-rendered contact-sheet-04 plus a chest close-up and inspected both. Ready for QC re-check (draft; nothing has been sent).
