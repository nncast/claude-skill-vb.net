---
description: Ship a finished change in a vb.net-* repo, from branch to published release
argument-hint: [repo name] [version, e.g. 0.6.0]
---

Ship the current work in `$1` as `v$2`. Do the whole ritual, in order, and
stop at the first thing that does not pass.

1. `git fetch`, then cut a typed branch (`feature/`, `fix/`, `ui/`, `build/`,
   `chore/`) named for the change.
2. Bump `AssemblyVersion` and `AssemblyFileVersion` in
   `My Project/AssemblyInfo.vb`, skipping the commented example line.
3. Update every version string in `README.md`, and rewrite the
   **Current version** line to say what actually changed.
4. Commit. Explain why the change was needed, not what the diff shows. End
   with the Co-Authored-By line.
5. Merge to `main` with `--no-ff`, tag with an annotated tag, push both.
6. Build Release into the scratchpad and assemble the Windows zip with the
   **same file layout as the previous release's zip** (download it and look;
   the PowerPacks DLL and the SQLite interop folders are not copied by every
   build).
7. Publish the release with notes under these headings, in this order: Main
   Features, Minor Features, Fixes, Known Issues, Tests, Downloads, Upgrading.

Before step 4, show me `git status` and name any file I did not touch myself.
These repos sit in OneDrive and pick up `*-Janelle.png` conflict copies.
