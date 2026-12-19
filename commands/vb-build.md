---
description: Build a vb.net-* app into the scratchpad and report only what failed
argument-hint: [repo name, or blank for the one you are in]
---

Build `$ARGUMENTS` (if blank, the `vb.net-*` repo containing the working
directory) and tell me only what is wrong with it.

- Use `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe`.
- Set `OutDir` and `IntermediateOutputPath` to a folder in the scratchpad, so
  the repo's tracked `bin/` and `obj/` are not touched.
- Prefix the command with `MSYS_NO_PATHCONV=1` or Git Bash mangles the `/p:`
  switches.
- Build Release, then Debug. Both have to be clean.

Report the first error with its file and line, and nothing else if it builds.
Do not fix anything unless I ask.
