# PostgreSQL manual payment lifecycle integration coverage

Date: 2026-12-17
Pull request: #61

## Added scenario

The PostgreSQL-backed API integration suite now exercises a complete manual course purchase lifecycle against a real PostgreSQL schema created by `PostgresApiFactory`:

1. Configure an enabled InstaPay method and publish two purchasable test courses.
2. Create a student purchase order through the student API.
3. Submit eight concurrent payment-submission requests and verify that only one active submission persists for the order.
4. Upload a PNG-signature evidence payload through the student API.
5. Retrieve the private evidence through the Doctor administration API and verify the bytes and `private, no-store` response policy.
6. Race multiple Doctor approval requests and require successful approval/conflict outcomes.
7. Verify persisted approved states, a single active course entitlement linked to the purchase order, and one approval audit event.
8. Run a separate order through evidence upload and Doctor rejection, verifying that no entitlement is granted and a rejection audit event exists.

## Production code hardening included

Concurrent approval serialization/deadlock/unique conflicts are translated to HTTP 409 so duplicate review attempts do not surface as unhandled server errors.

## Validation

GitHub Actions run for the updated PR head: https://github.com/WWW-Alhnani-COM/dr-abdallah-platform/actions/runs/49919725564

The run is in progress at the time this document was committed. The integration test result must be checked before treating this work as validated.

The evidence fixture intentionally exercises the existing signature validation contract only; it does not establish full file-format parsing or malware scanning. No production migration, merge, or deployment has been performed.
