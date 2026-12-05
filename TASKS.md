# TASKS.md

The build task queue. The project manager (Claude in the CRPG planning chat) adds tasks here; Claude Code does them in order.

**How Claude Code uses this file:**
1. Do the first task marked `[ ]` (not started). Do only that one task per session unless the owner says otherwise.
2. Explain the plan first and wait for the owner's OK before making large changes.
3. When the task's "Done when" is met, change `[ ]` to `[x]`, add a one-line note under "Result" (what changed, anything the owner should record in the Decisions Log), and commit.
4. If a task is blocked, mark it `[!]`, write why under "Result", and stop.

---

## [x] 4-1 Folder structure and code assemblies

Follow the "Proposed folder layout" and "Architecture rules" in CLAUDE.md.

1. Create the folders under `Assets/_Project` and `Tests`.
2. Create assembly definitions: `Crpg.Rules` (no UnityEngine reference), `Crpg.Game`, `Crpg.Unity`, `Crpg.UI`, plus EditMode and PlayMode test assemblies.
3. Add one placeholder test in `Crpg.Rules` that passes, to prove the test setup works.
4. Don't install any packages yet. List any you think we'll need (e.g. Addressables, Yarn Spinner, Test Framework) and wait for the owner's OK.

**Done when:** the folders exist, the placeholder test passes in Unity's Test Runner, you've told the owner how to run tests, and the work is committed.

**Result:** Created `Assets/_Project` folders and six asmdefs (`Crpg.Rules` has No Engine References); 2 placeholder EditMode tests pass (run via Unity batch mode). No packages installed; Test Framework 1.4.6 was already present. **Decisions Log:** tests live in `Assets/_Project/Tests/` (not root `Tests/`, which Unity can't compile); Addressables and Yarn Spinner proposed, awaiting OK.
