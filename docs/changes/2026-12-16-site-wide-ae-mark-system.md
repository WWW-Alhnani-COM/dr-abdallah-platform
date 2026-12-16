# Site-wide AE mark system and Hero spacing

Date: 2026-12-16  
Tracking issue: #34

## Approved assets and placement decisions

| Asset | Placement | Reason |
|---|---|---|
| `ae-mark-light.svg` | Hero stamp on the dark photographic/navy background | White circular field and cyan/navy artwork remain distinct from the dark Hero. |
| `ae-mark-dark.svg` | Low-opacity CTA watermark on the navy gradient | Dark circular field and white artwork match the dark CTA surface. |
| `ae-mark-mono.svg` | Compact footer mark on the white footer | Monochrome treatment avoids introducing another competing color. |
| `ae-mark.svg` | Login, registration, forgot-password, reset-password cards, and favicon | Pale-blue circular field and navy artwork suit white/light surfaces. |

The full horizontal wordmark remains in the site header because it communicates the platform name and is more appropriate for primary navigation than an isolated symbol.

## Files changed

- `frontend/src/components/brand/ae-brand-mark.tsx`: shared, typed mark component mapping semantic variants to the four approved public SVG assets.
- `frontend/src/app/page.tsx`: Hero stamp, CTA watermark, and footer mark now use the approved assets.
- `frontend/src/components/auth/auth-panel.tsx`: login and registration use the default mark.
- `frontend/src/app/auth/forgot-password/page.tsx`: replaced the text placeholder with the default mark.
- `frontend/src/app/auth/reset-password/page.tsx`: replaced the text placeholder with the default mark.
- `frontend/src/app/layout.tsx`: favicon now points to the approved default mark.
- `frontend/src/app/globals.css`: auth/footer mark sizing and responsive Hero signature spacing.
- `docs/CHANGELOG.md`: added this user-visible change to the project log.

## Spacing change

The desktop Hero signature now uses a 64px top margin and 32px separator padding, twice the previous 32px and 16px values. Mobile uses a 52px margin and 28px padding to preserve usable vertical space.

## Validation and limitations

- Source changes are limited to brand presentation, layout spacing, and documentation; no API, OAuth, authentication flow, route behavior, or environment configuration is changed.
- Automated lint/build checks must be recorded from the pull request's CI run.
- Browser screenshots and physical-device checks are not claimed unless separately performed.

## Rollback

Revert the pull request commits. No database, secrets, or deployment configuration changes are required.
