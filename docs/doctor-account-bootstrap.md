# Initial Doctor account bootstrap

The API supports an optional startup-time bootstrap for the first Doctor account. It uses ASP.NET Core Identity's `UserManager`; it does not expose a public registration or role-assignment endpoint and does not write credentials into the repository.

## Enable for the initial deployment

In the **Render API service** environment settings, configure these variables only when you are ready to create the first Doctor account:

| Environment variable | Required | Purpose |
| --- | --- | --- |
| `Bootstrap__Doctor__Enabled` | Yes | Set to `true` to enable this startup operation. It is disabled when absent or false. |
| `Bootstrap__Doctor__Email` | Yes | Email address for the initial Doctor account, e.g. `admin@admin.com`. |
| `Bootstrap__Doctor__Password` | Yes | A unique, strong temporary password that meets the application's Identity password policy. Store it only as a Render secret. |
| `Bootstrap__Doctor__FullName` | No | Display name; defaults to the configured email. |

The API must be able to connect to PostgreSQL and the existing `Doctor` Identity role must be present. The bootstrap runs after the optional database migration step during API startup.

## Safety behavior

- The operation is disabled by default.
- If the configured email does not exist, the API creates it through `UserManager`, confirms the email (the application does not require email confirmation), and assigns the existing `Doctor` role.
- If the account already exists with the `Doctor` role, the operation is a no-op. It never resets that account's password.
- If the email already belongs to an account without the `Doctor` role, startup fails closed. It will not promote an existing student or another account.
- If role assignment fails after account creation, the newly created account is deleted before startup fails.
- Passwords and other secret values are never logged.

## Disable after successful creation

After the first successful deployment and verification of the Doctor login, remove all four `Bootstrap__Doctor__*` variables from the Render API service and redeploy. Do not leave the bootstrap credentials configured longer than needed. Removing the variables is an operational step and is intentionally not automated by the application.

No production account is created by merging this code alone. The bootstrap requires the explicit Render environment configuration above.
