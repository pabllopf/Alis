# Alis Agent Instructions

All repository rules in `.github/copilot-instructions.md` apply to every task.

## Mandatory Rule: English commits and documentation

Every agent working in this repository must always:

- Write every commit message and commit description in English.
- Write all documentation in English, including design notes, README updates, change summaries, pull request descriptions and persistent memory files.
- Update or create the relevant English documentation for every change that affects behavior, architecture, usage or developer workflow.
- Never write commits, documentation or change summaries in Spanish or any other non-English language, even when the user request is written in another language.
- Keep task-specific commit formats exactly as requested while keeping the entire message in English.

## Persistent Project Memory

Before starting work, read `docs/project-memory.md` for the repository snapshot, module map, shared build configuration, validation workflows, current state and known caveats. Keep that file updated in English when a change materially affects architecture, workflows or persistent project state.
