# Dr Abdallah Platform — Software Requirements Specification

**Document ID:** DR-ABD-SRS  
**Version:** 0.1  
**Status:** Draft for review — not approved for implementation  
**Last updated:** 2026-12-16  
**Languages:** Arabic (default, RTL) and English (LTR)

> This document consolidates product decisions captured so far and organizes the proposed platform scope. Items explicitly marked **Open decision** or **Proposed** are not approved requirements. The reference website is a product/feature reference only; this project must use its own branding, content, design, and implementation.

## 1. Purpose and scope

Dr Abdallah is a responsive web-based English-learning platform for first-, second-, and third-year secondary-school students. It supports public course discovery, student self-service accounts, paid learning access, video lessons, PDF resources, quizzes, homework, progress tracking, notifications, support tickets, achievements, a public leaderboard, and a single-doctor administration area.

The platform is a website, not a separate native mobile application in the initial scope.

### 1.1 Goals

- Deliver a complete online learning experience for the three secondary grades.
- Let students register, purchase courses or subscriptions, and learn online.
- Give the doctor one central administration interface for academic and operational work.
- Track student progress and assessment outcomes.
- Provide reliable, secure video delivery and payment approval workflows.
- Support Arabic and English interfaces across mobile, tablet, and desktop.

### 1.2 Out of scope unless later approved

- Additional teachers or administrative staff accounts.
- Direct student-to-doctor chat.
- A points-based gamification economy.
- Native Android/iOS applications.
- Automated online payment gateway integration; the approved initial payment workflow is manual transfer review.
- A guarantee that screen recording or screenshots can be prevented.

## 2. Stakeholders and roles

### 2.1 Doctor / Administrator

There is one administrative account, owned by the doctor. The doctor manages students, academic content, video, assessments, payments, subscriptions, notifications, support tickets, and reports. No staff or additional teacher roles are included.

### 2.2 Student

Students self-register and manage their profile, purchase access, view authorized lessons and resources, take quizzes, submit homework, track progress, receive notifications, and open support tickets.

### 2.3 Public visitor

Unauthenticated visitors can browse public pages and the public leaderboard. They cannot access protected course content or private student information.

## 3. Public website and navigation

The public website is expected to include:

- Home page and platform introduction.
- Doctor profile/about page.
- Grade pages for first, second, and third secondary.
- Course listing and course details.
- Featured courses and promotional offers.
- Pricing and subscription information.
- FAQ and contact information.
- Public leaderboard and public achiever profiles.
- Registration, login, and password recovery pages.

The final sitemap and exact page composition are to be established during UX/UI design.

## 4. Identity, registration, and account security

### 4.1 Student registration

Students can create their own account using email and password. The registration flow collects a full name, email address, and password. The system must reject duplicate email addresses and validate input.

### 4.2 Email verification

- Send a unique verification link to the submitted email address.
- Activate the account only after successful link verification.
- Keep unverified accounts from accessing protected learning content.
- Allow the student to request a new verification email.
- Verification tokens must expire and be single-use.

### 4.3 Google sign-in

Support account registration and sign-in through Google. Account linking must verify control of the email address and avoid duplicate student identities. Production OAuth credentials must be stored securely and never committed to the repository.

### 4.4 Password recovery

Provide a “Forgot password” flow using a time-limited, single-use email reset link. Avoid revealing whether an email address is registered through public responses.

### 4.5 Email change

Students may change their email address from account settings. The new address becomes active only after verification. The existing address should remain authoritative until the new address is verified.

### 4.6 Sessions and devices

- Permit simultaneous sign-in on multiple devices.
- Show active/recent sessions with device/browser information and last activity where available.
- Allow revoking one selected session or all other sessions.
- Do not impose a fixed device-count limit or automatic account-sharing ban.
- Retain ordinary account security controls and server-side authorization.

## 5. Student profile

Students may view and edit their personal profile, including:

- Full name.
- Email address (subject to verification).
- Phone number.
- Date of birth.
- Governorate.
- Profile image.
- Password.

Support uploading, previewing, replacing, and removing a profile image. Use a generated initials avatar when no image exists. Validate file type and size, and process uploaded images safely.

## 6. Academic structure and course management

### 6.1 Grades

The system contains three grade levels: first secondary, second secondary, and third secondary.

### 6.2 Courses

The doctor can create, edit, publish, unpublish, and archive courses. Course information includes title, description, grade association, cover image, price, publication state, and course lessons/resources. Support featured-course presentation and promotional pricing where configured.

Students can browse public course details. Access to paid course content requires an active entitlement.

### 6.3 Lessons

A course consists of an ordered list of lessons. The approved content model is lesson-based, not an obligatory weekly or unit-based hierarchy. A lesson may be associated with:

- A video lecture.
- One or more PDF resources.
- A quiz.
- A homework assignment.

Lesson data includes title, description, display order, publication state, and associated resources/assessments.

## 7. Video upload, processing, storage, and playback

### 7.1 Approved product requirements

- The doctor uploads videos manually from the administration interface using a phone or computer.
- Students watch authorized videos inside the website.
- The system checks course/subscription entitlement before playback.
- Do not expose a student-facing download button; reduce unauthorized direct access.
- Use FFmpeg to produce 360p, 480p, 720p, and 1080p renditions.
- Retain the original source and all four processed qualities.
- Use HLS playback and a player that allows manual quality selection.
- Support chunked uploads, progress reporting, resumable uploads, chunk integrity checks, and background processing.
- Allow a lesson video to be replaced without creating a new lesson or breaking its quiz/homework associations.
- Lesson deletion supports recoverable archive/hide and a separately confirmed permanent deletion, with an audit record.

### 7.2 Storage decision and engineering constraint

The selected direction is PostgreSQL binary storage using BYTEA. The implementation must not assume that an arbitrarily large video can safely be stored as one ordinary BYTEA value or transferred through a single in-memory request. The engineering design must evaluate chunk records, streaming reads, database/TOAST behavior, transaction size, connection occupancy, disk growth, replication, backup/restore duration, and operational cost.

**Open design decision:** specify exactly how HLS manifests and media segments, originals, and transcoded renditions are persisted and streamed while honoring the selected PostgreSQL storage direction. No implementation approach is implied by this SRS draft.

“No fixed application-level upload limit” does not mean storage, database, network, processing time, or backup capacity is unlimited. Capacity safeguards and transparent failure handling are required.

### 7.3 Video replacement and deletion

The lesson identity and its academic associations must remain stable when replacing a video. **Open decision:** define whether prior video versions are retained for rollback or permanently removed after successful replacement. Permanent deletion must remove all dependent binary data and derived assets according to a documented retention policy.

### 7.4 Security limitation

The platform can authorize playback and make casual downloading harder, but cannot guarantee prevention of screen capture, external recording, or all forms of copying.

## 8. PDF and learning resources

The doctor can upload PDF learning materials and associate them with courses or lessons. The platform must validate file type and size, enforce access authorization, provide an appropriate in-browser viewing experience, and support replacement/version handling. **Open design decision:** select the production file-storage provider and define retention/backup behavior.

## 9. Quizzes and assessment

### 9.1 Quiz configuration

The doctor can create quizzes associated with a lesson or course and configure:

- Title and description.
- Question count and question scores.
- Start/end availability.
- Time limit.
- Attempt limit.
- Passing score.
- Question ordering and randomization.
- Whether answers/solutions are shown after submission.
- Review availability and result visibility.

### 9.2 Question types

Support multiple choice, true/false, short answer, and question types requiring manual grading. The exact supported auto-grading rules must be specified per type.

### 9.3 Grading and review

- Automatically grade supported objective questions.
- Allow the doctor to manually grade free-response questions.
- Allow authorized score correction with an audit trail.
- Preserve submitted answers and grading history.
- Show results and answer review according to quiz settings.

### 9.4 Reporting

Provide student results, pass rates, average scores, question-level performance, and longitudinal performance views.

## 10. Homework

The doctor can create homework linked to lessons or courses, configure deadlines, attempt limits, late-submission rules, and grading approach.

Students can submit text and supported files, including images and PDFs. The doctor can grade submissions, add feedback, return work for revision, and track status.

Suggested statuses: not started, submitted, late, awaiting grading, graded, and revision requested. Final status transitions and deadline edge cases must be specified in acceptance criteria.

## 11. Purchases, manual payments, and subscriptions

### 11.1 Commercial models

Support individual course purchases and monthly/yearly subscription plans.

### 11.2 Approved manual payment methods

- InstaPay.
- Vodafone Cash.

### 11.3 Payment workflow

1. Student selects a course or subscription.
2. The platform displays the configured payment instructions.
3. Student completes the transfer externally.
4. Student submits transfer evidence.
5. Doctor reviews the request.
6. Doctor approves or rejects it.
7. On approval, the system grants the relevant course/subscription entitlement.
8. The student receives a status notification.

Payment account details have not yet been supplied and must be configured securely by the owner. Payment evidence must be access-controlled.

### 11.4 Entitlements and subscription lifecycle

Record purchase, approval, activation, start/end dates, status, renewal history, and the courses covered. Expired or revoked entitlements must no longer authorize protected content. **Open decision:** define renewal, grace-period, refund, cancellation, and overlapping-entitlement rules.

## 12. Student dashboard and progress

The student dashboard provides:

- Active courses and subscriptions.
- Progress percentage per course.
- Completed and remaining lessons.
- Quiz attempts, scores, and results.
- Homework submissions and grading status.
- Payment and subscription history.
- Recent notifications and learning activity.
- Achievement badges.
- Support tickets.

Progress calculations must be deterministic and documented. The UX design phase will define dashboard layout and mobile behavior.

## 13. Notifications

### 13.1 In-app notifications

Provide an unread counter, notification list/history, read/unread state, and links to relevant platform pages.

### 13.2 Push notifications

Support browser/web push notifications on compatible devices after the student grants permission. Delivery is best-effort and must not be treated as guaranteed.

### 13.3 Notification events

Include new lessons, new/upcoming quizzes, results, homework reminders and grading, payment approval/rejection, entitlement activation/expiry reminders, support replies/status updates, and doctor announcements.

**Open design decision:** select the email delivery provider and define which events also send email.

## 14. Support ticket system

The platform uses ticket-based support only; no direct live chat is included.

Students can create tickets with a category, description, and supported attachments. Each ticket has a reference number, status, timestamps, and a threaded history. The doctor can reply and update ticket status.

Suggested categories: technical issue, payment, subscription, lessons, quizzes, and other.

Statuses: new, under review, awaiting student, replied, and closed. Notify students when a reply or status update occurs. No ticket satisfaction rating is required.

## 15. Achievements and badges

Provide badges for course completion, quiz excellence, lesson engagement, homework completion, and learning consistency. Display earned badges on the student dashboard/profile and notify the student when a badge is earned.

There is no points system. Badge award rules must be explicit, measurable, and resistant to duplicate or invalid awards.

## 16. Public leaderboard and achiever profiles

### 16.1 Visibility and presentation

The leaderboard is public and accessible without login. The approved display includes the student's full name and profile image. Public pages must not expose email, phone, date of birth, payment data, or other private account information.

### 16.2 Approved categories

1. Top students in each grade.
2. Top students in each course.
3. Highest quiz results.
4. Strongest lesson/homework completion and consistency.
5. Overall platform achievers.

Rankings are calculated automatically; the doctor does not manually edit or reorder them. The platform must document deterministic calculation rules, tie handling, eligibility windows, and minimum comparable assessment requirements before implementation.

### 16.3 Public student achiever page

Each featured student may have a public profile page showing name, profile image, grade, badges, selected achievements, notable results, and leaderboard placements. Only explicitly approved public fields may be shown.

**Open decision / compliance requirement:** obtain and record appropriate consent before publishing identifiable student names and photographs, particularly for students who may be minors. Provide a process to withdraw public display consent without deleting the student's learning account.

## 17. Doctor administration dashboard

The single-doctor dashboard includes:

1. Overview dashboard.
2. Student management.
3. Grade management.
4. Course management.
5. Lesson management.
6. Video upload/processing/replacement/archive.
7. PDF/resource management.
8. Quiz and question management.
9. Homework management and grading.
10. Payment evidence review.
11. Subscription and entitlement management.
12. In-app/push announcements and notifications.
13. Support ticket management.
14. Academic and operational reports.
15. Administrative audit log.

No additional staff accounts or permission tiers are included.

## 18. Reports and analytics

Provide operational and academic reports including student totals and activity, new registrations, course enrollment, course completion, lesson progress, quiz performance, pending homework grading, pending payment requests, active/expired subscriptions, and achievement/leaderboard summaries.

Reports must respect access control and avoid exposing private student data to public pages.

## 19. Localization and visual identity

- Arabic is the default language and uses RTL layout.
- English uses LTR layout.
- Persist the student's language preference.
- Responsive support for mobile, tablet, and desktop browsers.
- Independent Dr Abdallah identity; do not copy the reference site's protected visual assets or source code.

Approved palette:
- Sky blue: `#55BFEF`
- Pale blue-white: `#EAF6FC`
- White: `#FFFFFF`
- Near-black: `#111111`

## 20. Technical architecture baseline

The current proposed/approved baseline from project discussions is:

- Frontend: Next.js, React, TypeScript.
- Backend: ASP.NET Core Web API, C# / .NET 10.
- Database: PostgreSQL.
- ORM: Entity Framework Core.
- Authentication: ASP.NET Core Identity.
- Architecture: Modular Monolith.
- Background jobs: Hangfire.
- Realtime: SignalR.
- Push: Web Push.
- Video processing: FFmpeg.
- Video playback: HLS.

The final hosting provider, object/file storage decision, email provider, production OAuth configuration, and video segment persistence design remain open.

## 21. Non-functional requirements

### 21.1 Security

- HTTPS for all production traffic.
- Secure password hashing and token lifecycle.
- Server-side authorization for every protected resource.
- Rate limiting and abuse protection for authentication and public endpoints.
- Secure upload validation and malware/content inspection strategy where appropriate.
- Private payment evidence and student records.
- Audit logging for sensitive administrative actions.
- Secrets stored outside source control.
- Privacy-aware public profiles and leaderboard.

### 21.2 Performance and scalability

- Paginate large lists.
- Optimize database queries and indexes.
- Process video asynchronously.
- Stream video without loading entire media files into application memory.
- Define measurable performance targets during architecture and test planning.

### 21.3 Availability, backup, and recovery

- Scheduled database and media backups.
- Documented retention policy.
- Tested restore procedures.
- Monitoring and structured error logging.
- Resumable upload and recoverable background processing.
- Define recovery point and recovery time objectives before production.

### 21.4 Compatibility and accessibility

Support current major browsers on Android, iOS, Windows, and macOS. Ensure responsive layouts, keyboard accessibility, readable contrast, and appropriate labels for forms and controls.

## 22. Delivery phases

1. SRS completion and architecture decisions.
2. UX/UI design system and approved page flows.
3. Backend foundation, authentication, database, and migrations.
4. Grades, courses, lessons, and learning resources.
5. Video upload, processing, storage, and playback.
6. Purchases, manual payment review, and subscriptions.
7. Quizzes, homework, and grading.
8. Student dashboard, progress, and achievements.
9. Notifications, support tickets, and leaderboard.
10. Doctor dashboard and reports.
11. Security, performance, accessibility, deployment, and launch.

## 23. Acceptance and change control

A feature is not complete until its acceptance criteria are documented, implementation is reviewed, relevant automated tests pass, the application builds successfully, and responsive/security checks are recorded.

Repository workflow:
- Create a focused issue for each meaningful unit of work.
- Use a dedicated branch.
- Make meaningful commits.
- Open a pull request with scope, test results, and risks.
- Conduct code review before merge.
- Do not merge without explicit owner approval.

## 24. Open decisions register

The following items require design-level resolution before the affected feature is implemented:

| ID | Topic | Required decision |
|---|---|---|
| OD-01 | Video persistence | Exact PostgreSQL chunk schema and HLS segment/manifest storage and streaming strategy |
| OD-02 | Video replacement | Retain prior versions for rollback or permanently delete after successful replacement |
| OD-03 | Email | Transactional email provider and sender configuration |
| OD-04 | OAuth | Production Google OAuth application and credential handling |
| OD-05 | Hosting | Final frontend, API, database, and media deployment topology |
| OD-06 | File storage | PDF/image storage provider and backup/retention policy |
| OD-07 | Leaderboard | Exact formulas, eligibility, tie-breaking, time windows, and minimum comparable data |
| OD-08 | Student privacy | Consent workflow and public display/withdrawal policy for names and photos |
| OD-09 | Commerce | Currency, tax, invoices, refund/cancellation, renewal, and grace-period rules |
| OD-10 | Limits | Upload, attachment, request, and rate limits based on tested capacity |
| OD-11 | Progress | Exact lesson completion and course progress calculation rules |
| OD-12 | Assessment | Detailed quiz question formats, grading rules, and result release policy |

## 25. Document status

This version is a consolidated draft for review. It is not a declaration that all features are implemented, nor does it resolve the open decisions above. Approval of this SRS should occur only after review of scope, edge cases, privacy, architecture, and acceptance criteria.
