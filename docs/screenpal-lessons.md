# ScreenPal lessons

## Configure a lesson

1. Open the course in the Doctor dashboard and locate the lesson.
2. Enter the ScreenPal video ID only (for example, `cOlFVMnaHL0`), not the full embed HTML or URL.
3. Save the ScreenPal source. The API accepts only 8–32 ASCII letters or digits and builds the player URL using the fixed `go.screenpal.com` host.
4. Publish the lesson when it is ready for students.

A lesson cannot use ScreenPal and an active HLS asset at the same time. Setting ScreenPal deactivates the current HLS source; publishing an HLS asset clears the ScreenPal source.

## Student access and completion

The student playback endpoint requires the Student role, a published lesson and course, and an active course entitlement. It returns a fixed ScreenPal player URL only after those checks pass.

ScreenPal does not currently provide this integration with a verified playback-progress signal. Therefore, the student sees **Mark lesson as completed** and explicitly confirms completion after watching. This is a student acknowledgement, not proof that the video was watched to the end. The API still enforces the same lesson publication and entitlement checks and only allows manual completion when the lesson is not using HLS.

HLS lessons continue using the existing server-calculated progress flow and automatic completion threshold. Manual completion is rejected for HLS lessons.

## Privacy and limitations

The player is embedded in the platform and does not expose a YouTube channel flow. The ScreenPal video ID and player URL are not a DRM boundary: an unlisted ScreenPal link may be accessible outside the platform if extracted or shared. The platform cannot guarantee prevention of screen recording or external capture.

The platform logo is an overlay in the lesson page; it may not remain visible in the provider's fullscreen player.
