# NotchMuse Collaboration Rules

## Autonomous Execution

PMs and agents should continue normal project work without repeatedly waiting
for confirmation. They may read project state, manage existing workspaces,
assign bounded tasks, fix confirmed bugs, adjust UI, build and test candidates,
write test evidence, update project documents, and archive obsolete workspace
registrations.

Ask only before an irreversible high-risk action: deleting core code or user
data, changing the product's core architecture or stable player behavior, or
publishing a public release.

## Project Handoff

Start with `docs/project/NOTCHMUSE_MASTER_HANDOFF.md`, `docs/project/PROJECT_STATUS.md`,
`docs/project/PROJECT_HANDOFF.md`, `docs/project/ROADMAP.md`,
`docs/project/TASK_BOARD.md`, and `CHANGELOG.md`. Update `docs/project/PROJECT_HANDOFF.md` with the
current version, branch, build, completed work, open issues, blockers, and next
phase before implementation.

## Workspace Discipline

Use only `00_PM` through `07_QA`. Reuse an existing responsibility workspace;
do not create duplicate numbered workspaces. Archive completed or obsolete
registrations without deleting their Git history. Update `docs/project/TASK_BOARD.md` when
a task changes state.

## Release Boundary

Local candidate development, building and testing are autonomous. Each App public
release needs one Product Owner authorization for that release. That authorization
covers related Git push, tag/Release/assets, website deployment, bilingual notes,
Sparkle promotion and final public verification; do not ask separately per step.
Approval does not carry to a later App release. Confirmed routine website/SEO work
includes tests, GitHub synchronization, deployment and public verification.
Pause only for material safety risks, major test failures or scope beyond approval;
never skip verification to claim completion. Follow every item in
[RELEASE_CHECKLIST](docs/project/RELEASE_CHECKLIST.md) and the sequence in
[UPDATE_RELEASE_AUTOMATION](docs/project/UPDATE_RELEASE_AUTOMATION.md).
Report deployed, verified and untested separately; GitHub Release alone is not
old-user update delivery. Keep complete English-first/Chinese-second notes.

## Canonical Documentation

Keep `docs/project/NOTCHMUSE_MASTER_HANDOFF.md`, `docs/project/PROJECT_STATUS.md`,
`docs/project/TASK_BOARD.md`, and `docs/project/THREAD_REGISTRY.md` synchronized
after major features, releases, architecture or product-policy changes, and
thread archival. Historical checkpoints belong in `docs/archive/` or
`docs/reports/`, not in a second root-level PM document.

## Cross-Platform Lyrics Core Consistency

These rules are permanent engineering constraints across both macOS
(`MenuBarLyrics/`) and Windows (`NotchMuseWindows/`):

1. **Single Core Specification**: macOS and Windows lyrics core logic must follow
   one unified matching specification, using the mature macOS v0.9.1 lyrics
   system as the behavioral baseline. Neither platform may invent a divergent
   core standard.
2. **Mandatory Peer Review on Changes**: Any change on either platform to lyrics
   sources, track matching, candidate selection, metadata sanitization/handling,
   caching, or lyric parsing requires checking whether the sibling platform must
   be updated in parity.
3. **Shared Regression Suite**: Every confirmed lyrics mismatch, false negative,
   or edge-case bug discovered on either platform must be added as a shared
   regression case in `scripts/fixtures/matcher_regression_vectors.json` and
   exercised by both the macOS Swift and Windows .NET test consumers.
4. **Dual-Platform CI Gate**: Any change to shared or core lyrics behavior must
   pass CI verification on both platforms (`CI` for macOS and `Windows CI` for
   Windows) before release consideration.
5. **Documented Platform Adapters**: OS-specific player integration and timeline
   synchronization (such as macOS MediaRemote/AppleScript adapters and Windows
   SMTC/local clock fallback) may be implemented independently, provided all
   platform differences and the reasons for keeping them are explicitly
   documented.
6. **Real Player Verification Boundary**: Passing unit tests, shared vectors, or
   offline replay does not prove live player compatibility. Any change touching
   player integration or playback timeline sync must be verified on real desktop
   players on the target OS before being claimed as fixed.
7. **Accuracy Over Recall (Precision-First Criteria)**: Wrong lyrics (wrong song,
   wrong recording/version, wrong language, or false matches on instrumental
   tracks) are strictly worse than showing no lyrics. Never raise match rate by
   globally lowering acceptance thresholds, bypassing artist/version/instrumental
   guards, or guessing when candidate bodies, timelines, or recording versions
   conflict. Recall gains are allowed only when recording identity is
   independently corroborated (exact native track ID/ISRC, multi-source timeline
   and duration consensus, or identity-preserving metadata cleanup) with zero
   guard regression on the shared suite.
8. **Pre-Release Drift Audit**: Before every public App release, audit macOS and
   Windows core lyrics paths for undocumented behavioral drift and confirm every
   intentional platform exception is recorded.
