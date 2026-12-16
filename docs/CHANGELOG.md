# Change Log

This file records user-visible and operationally significant repository changes. Each entry links to a detailed change record or pull request where available. Commit history and pull request checks remain the source of truth for individual code changes and CI events.

## 2026-12-16

### Hero signature layout and separator
- Moved the Arabic and English brand signature directly below the hero action buttons.
- Added a separator and spacing, with responsive RTL-aware placement opposite the main copy.
- Preserved the AE brand stamp and all signature text.
- Removed obsolete hero-index CSS styling that had no matching element in the current markup.
- Tracking: [Issue #30](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/issues/30).
- Detailed record: [Hero signature layout update](changes/2026-12-16-hero-signature-layout.md).
- Pull request: [#31](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/pull/31) (merged; CI run #52 passed).
- Validation status: source diff inspected; automated CI and browser/device verification remain pending.


### Site-wide AE mark system and expanded Hero spacing
- Introduced a shared `AeBrandMark` component backed by the four approved public SVG assets.
- Applied the light mark on the dark Hero, dark mark as a low-opacity watermark on the dark CTA, monochrome mark in the light footer, and the default light-surface mark on authentication pages.
- Updated the browser favicon to the approved default AE mark.
- Retained the horizontal wordmark in the site header because that location needs the full brand name, not an isolated symbol.
- Doubled the desktop Hero signature top margin and separator padding; added a proportionate mobile override.
- Tracking: [Issue #34](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/issues/34).
- Detailed record: [Site-wide AE mark system](changes/2026-12-16-site-wide-ae-mark-system.md).
- Pull request: [#35](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/pull/35) (open; validation pending).


### Responsive landing page and section navigation
- Reorganized the public landing page around the doctor/platform introduction, grade-based courses, benefits, learning path, honor roll, next-step CTA, and footer.
- Added a responsive mobile hamburger menu and horizontally scrollable section navigation.
- Preserved the approved brand identity and avoided fabricated student rankings or unverified teacher credentials.
- Tracking: [Issue #36](https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/issues/36).
- Detailed record: [Responsive landing page redesign](changes/2026-12-16-responsive-landing-page.md).
- Validation status: automated CI and deployed device verification pending.
