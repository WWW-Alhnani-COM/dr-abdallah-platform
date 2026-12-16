# Dr. Abdallah visual identity

## Brand tokens
- Primary sky: `#00A8E8`
- Light sky: `#62C6F2`
- Pale blue: `#E6F6FD` and `#EBF7FD`
- Deep navy: `#0B2239`
- Near black: `#070B0E`
- White: `#FFFFFF`

The frontend tokens live in `frontend/src/app/globals.css` under `:root`. Arabic UI uses IBM Plex Sans Arabic; English labels use Inter. The application shell is Arabic RTL; English labels and identifiers use `dir="ltr"`.

## Logo assets
- `frontend/public/ae-mark.svg`: circular AE mark.
- `frontend/public/ae-horizontal.svg`: horizontal lockup.
- `frontend/public/ae-mark-dark.svg`: dark background version.
- `frontend/public/ae-mark-light.svg`: light background version.
- `frontend/public/ae-mark-mono.svg`: monochrome version.
- `frontend/public/favicon.svg`: browser/app icon.
- React component: `frontend/src/components/brand/ae-logo.tsx` supports `variant="mark" | "horizontal"` and `inverse`.

## Hero banner image
Place the final image without embedded copy or buttons at:

`frontend/public/images/hero-banner.jpg`

The landing page loads it at `/images/hero-banner.jpg`. If the image has not yet been uploaded, the deep-blue CSS background remains as a fallback. Recommended source image: landscape 16:9 or wider, high resolution (at least 1600 × 900), with enough negative space behind the text on the left side. Keep all headlines and CTA buttons as real HTML elements for accessibility and responsive behavior.

## Run locally
```bash
cd frontend
npm install
npm run dev
```

Production validation:
```bash
npm run lint
npm run build
```
