---
description: Run a vb.net-* app's logic against a throwaway database and report pass or fail
argument-hint: [repo name] [what to check]
---

Exercise the business logic of `$1` for: $2

Never touch a real database. The rule, in full:

1. Import the repo's `database/*.sql` into a `zz_claude_*` copy, with the
   `CREATE DATABASE` and `USE` statements stripped as whole statements first.
   Confirm the throwaway has the tables before running anything.
2. Append `<Assembly: InternalsVisibleTo("XCheck")>` to `AssemblyInfo.vb`,
   build to a scratch `OutDir`, and **move the `.bak` back immediately**.
3. Write the host's own `.exe.config` from a heredoc naming the throwaway.
   Never copy or edit the app's own config. Delete the app's config from the
   host folder and `grep -q` the throwaway name before running.
4. Have the host refuse to start unless `SELECT DATABASE()` begins with
   `zz_claude`.
5. Drop the throwaway when finished, and stop any `mysqld` you started.

Assert that a refusal leaves neither a record nor a log line, not just that it
raised. Report each check on its own line as PASS or FAIL with the message the
app gave, then a total.
