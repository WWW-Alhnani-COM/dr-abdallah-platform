# Role-aware authentication and routing

## Role contract

The authenticated identity endpoint `GET /api/v1/auth/me` returns the user's persisted ASP.NET Identity role names in the `roles` array. The frontend must use this server-provided value; it must not infer privileges from the email, URL, profile, or client-side state.

## Workspace access matrix

| Session | `/` and student sign-in | `/student/**` | `/admin/**` | Doctor sign-in |
|---|---|---|---|---|
| Anonymous | Show student sign-in | Redirect to `/auth/login` | Redirect to `/admin-access/login` | Show doctor sign-in |
| Student | Redirect to `/student` | Allow | Redirect to `/student` | Reject |
| Doctor | Redirect to `/admin/dashboard` | Redirect to `/admin/dashboard` | Allow | Allow |
| No recognized role | Show an access error; do not grant workspace access | Redirect to sign-in | Redirect to sign-in | Reject |

A Doctor role takes precedence if an account is accidentally assigned both roles. API authorization remains authoritative; the frontend guard is a navigation and rendering boundary, not a replacement for server-side authorization.

## Security and behavior notes

- Student endpoints remain protected by the `Student` role policy.
- Administration endpoints remain protected by the `Doctor` role policy and course ownership filters.
- The shared navigation shell verifies the current session and role before rendering any `/student/**` or `/admin/**` page.
- Network or server errors during identity verification show a retry state instead of silently rendering a protected page or treating the user as anonymous.
- Sign-in redirects are selected from the authenticated `/me` response after login succeeds.
- This change does not modify production users, roles, passwords, database data, or hosting environment variables.

## Verification checklist

1. Sign in as Student and open `/student/courses`; verify the course list loads and `/admin/dashboard` redirects to the student workspace.
2. Sign in as Doctor and open `/admin/dashboard`; verify administration works and every `/student/**` URL redirects to the doctor dashboard.
3. Open either workspace in a private browser session; verify the matching sign-in route appears.
4. Verify the `/api/v1/auth/me` response contains the correct `roles` array.
5. Verify direct API calls from the opposite role receive HTTP 403.
