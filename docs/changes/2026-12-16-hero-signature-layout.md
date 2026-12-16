# Hero signature layout update — 2026-12-16

## Summary
The hero signature is now part of the hero copy flow, directly after the call-to-action buttons. A top separator and spacing distinguish it from the buttons. The signature block is aligned toward the opposite side of the RTL content area, while the AE brand stamp remains independently positioned on the other side.

## User-visible content retained
- Arabic signature: **معك خطوة بخطوة نحو التميز**
- English signature: **LEARN · PRACTICE · ACHIEVE**
- AE mark and the adjacent **ENGLISH LEARNING PLATFORM** label

No copy or brand asset was deleted or replaced.

## Files changed
| File | Change |
| --- | --- |
| `frontend/src/app/page.tsx` | Moved `.hero-signature` into `.hero-copy` immediately after `.hero-actions`; formatted its three child elements and marked the decorative accent line as hidden from assistive technology. |
| `frontend/src/app/globals.css` | Replaced bottom-anchored signature positioning with an in-flow block, separator border, spacing, and RTL-aware alignment. Added mobile-specific width, spacing, and typography behavior. Increased mobile hero minimum height and bottom padding to keep the signature clear of the independently positioned brand stamp. |
| `docs/CHANGELOG.md` | Added a dated entry describing this user-visible change. |
| `docs/changes/2026-12-16-hero-signature-layout.md` | Added this detailed change record. |

## Removed or superseded behavior
- Removed absolute bottom/left positioning from `.hero-signature`; it now follows the action buttons in document flow.
- Removed the obsolete `.hero-index` font selector and style rule. The corresponding index element was not present in the current Hero markup.
- No application routes, API contracts, authentication behavior, or environment settings were changed.

## Responsive behavior
- Desktop/tablet: signature block has a constrained width and uses logical RTL alignment to sit opposite the primary copy edge; the brand stamp remains separately positioned.
- Mobile: signature block becomes fluid-width and stays in the content flow; extra hero space prevents collision with the brand stamp.
- Reduced-motion settings remain unchanged.

## Contribution trace
- Tracking issue: [#30](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/issues/30)
- Working branch: `ui/hero-brand-separator-documentation`
- Commits:
  - `refactor(hero): place signature beneath actions`
  - `style(hero): add separator and responsive signature block`
  - `fix(hero): align signature on opposite side in RTL`
- Pull request: [#31](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/pull/31) (merged into `main`).
- Merge commit: [`bca8957171a07f0ad6bd465f57215681b6265757`](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/commit/bca8957171a07f0ad6bd465f57215681b6265757).
- Source diff review: completed; no unrelated files or backend changes are included.
- CI run [#52](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/actions/runs/49719876454): passed frontend dependency installation, lint, production build, backend restore/build, and production Docker image build.

## Validation record
- Source-level diff review: completed before merge.
- Frontend lint: passed in CI run #52.
- Frontend production build: passed in CI run #52.
- Visual/browser and real-device checks: not performed. Do not interpret a successful build as visual verification.
- Backend restore/build and production Docker image build: passed in CI run #52.

## Rollback
Revert the commits in this PR to restore the previous absolute-positioned signature layout. No data migration or configuration rollback is required.
