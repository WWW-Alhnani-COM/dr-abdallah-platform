# Contribution and Change-Tracking Workflow

## Purpose
Keep repository work reviewable, traceable, and reversible. Use this workflow for both small and large changes; scale the documentation depth to the risk and scope.

## Required workflow
1. **Inspect first:** read the current implementation, related documentation, repository conventions, and CI configuration before editing.
2. **Track the work:** create or update a GitHub Issue with the goal, scope, acceptance criteria, and explicit exclusions.
3. **Isolate changes:** create a focused branch from the latest `main`; do not make routine feature changes directly on `main`.
4. **Commit deliberately:** use descriptive, scoped commit messages. Avoid empty or artificial commits and never create activity solely to inflate contribution metrics.
5. **Record changes:** update `docs/CHANGELOG.md` for user-visible or operationally significant changes. Add a detailed record under `docs/changes/` when a change needs rationale, file-by-file traceability, migration/rollback notes, or validation details.
6. **Validate:** run the relevant lint, type-check, tests, and production build where available. Record exact commands and outcomes. Distinguish automated checks from manual browser/device verification.
7. **Open a Pull Request:** link the Issue, summarize behavior changes, list files affected, document additions/removals/renames, include test results, known limitations, and rollback guidance.
8. **Review before merge:** inspect the complete diff and CI results. Address review findings. Do not merge until the repository owner explicitly approves.
9. **Close the loop:** after an approved merge, record the merge commit and deployment status only when verified.

## Event and audit trail
- Git commits record code snapshots and authorship metadata.
- Issues record scope, decisions, and acceptance criteria.
- Pull requests record the proposed diff, discussion, reviews, and merge outcome.
- GitHub Actions records workflow executions and check results.
- The changelog and detailed change records provide a human-readable project history.

This documentation does not claim to capture every click or every platform-level audit event. GitHub's own audit/event facilities, where available to repository or organization administrators, remain authoritative for platform-level activity.

## Documentation rules
- Never claim a file was tested, deployed, reviewed, or visually verified unless that action actually occurred.
- Record deletions and replacements explicitly, including the reason.
- Keep secrets, access tokens, passwords, and private environment values out of issues, commits, logs, and documentation.
- Keep changes focused; do not add unrelated refactors merely to create more commits.
