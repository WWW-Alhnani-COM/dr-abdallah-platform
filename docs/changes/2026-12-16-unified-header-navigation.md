# Unified header navigation — 2026-12-16

## Context
The landing page had two navigation surfaces: section links in the desktop header and a second horizontal section bar directly below it. On mobile and tablet, the standalone bar remained visible below the hamburger header even though the menu already provided the same destinations.

## Changes
- Removed the standalone section-navigation element from the landing-page markup.
- Consolidated the About, Courses, Features, Learning Path, and Honor Roll anchors into the desktop header.
- Kept login and registration actions in the desktop header.
- Retained the hamburger menu for tablet and mobile, with section links and authentication actions inside its dropdown.
- Added restrained hover/focus underline treatment and spacing behavior for desktop navigation.
- Preserved all landing-page content, section IDs, and destinations.

## Files
- `frontend/src/app/page.tsx`
- `frontend/src/app/globals.css`
- `docs/CHANGELOG.md`
- `docs/changes/2026-12-16-unified-header-navigation.md`

## Validation
- Pending frontend lint and production build.
- Pending viewport verification at desktop, tablet, and mobile widths, including RTL layout, menu open/close behavior, and keyboard focus.
