# Compilers — Feature Map (Headless Coverage)

Every menu path, prompt, and outcome across every compiler CLI command, with
the headless flag that drives it and the test ID in
`compilers/tests/headless-suite.ps1` that verifies it.

This is the contract for "an AI agent can drive every feature." If a row says
**COVERED**, an agent can reach that outcome without a TTY. If a row says
**GAP**, the corresponding test in the suite is marked `Skip` until the CLI
ships.

## Agent contract

When an AI agent drives these tools, **the agent itself is the editor**:

1. Gather every piece of data the command needs *upfront* — option
   name/type/value, action lines, table_locations entries, message body, MOD
   info. Ask the human for anything you don't already know **before** running
   the command.
2. Write the relevant source files directly using normal file-write tools
   (`options.def`, `options.<company>`, `actions`, `actions_dtl`,
   `table_locations`, `css.<type>_msg*`, `css.required_fields*`).
3. Invoke the compiler with structured action flags only — `--add`,
   `--merge-company`, `--import`, `--skip-edit --compile`, etc.

The `--edit-header` / `--edit-detail` flags exist for **interactive humans
only** — they launch `$EDITOR` and wait. An agent has no editor to launch.
These rows are marked `SKIP-AGENT` in the tables below: the binary still
supports them for human users, but they are not part of the agent contract
and the suite verifies them only as non-regression guards (via a fake editor
in `$env:EDITOR`).

## Scope

- **Test target:** `SRM_LOCAL` (127.0.0.1:1433 MSSQL). Mutating tests create
  a throwaway `TEST_LOCAL` profile that mirrors `SRM_LOCAL`'s connection;
  read-only tests run against the real profile. Postgres-platform tests are
  flag/arg-level only (no live Postgres server in the suite); a live Postgres
  target runs on port 5432.
  The §6b `sql-test` cases target the Sybase profile given by `-SybaseProfile`
  (default `GONZO`).
- **Out of scope — never agent-accessible:** `transfer_data`. Excluded from the
  test suite entirely. If a future change adds CLI flags here, push back.
- **TTY-only — intentionally not headless:** `set_profile` main-menu option
  4 ("Open settings.json"). Editor invocation requires a terminal. Option 3
  ("IDE Integration" → Add to / Remove from VS Code) is headless as `--install-vscode` / `--remove-vscode`.

## Status legend

| Status | Meaning |
|--------|---------|
| **COVERED** | Part of the agent contract. Headless flag in place, exercised by a test. |
| **GAP** | Should be part of the contract but isn't yet — `# TODO: needs CLI` skip placeholder. |
| **SKIP-AGENT** | Outside the agent contract (agent edits files directly). Binary still supports it for human users; suite verifies as a non-regression guard. |
| **SKIP** | Intentionally never CLI-drivable (e.g. menu items 3/4 in `set_profile`) or out of scope (`transfer_data`). |

---

## 1. Ad-hoc query / process inspection (already CLI-only)

These never had menus — listed for completeness so the test suite confirms
they still work end-to-end.

### `isqlline` — single SQL command

| Outcome | Flags | Test ID | Status |
|---|---|---|---|
| Execute one statement, print results | `isqlline "SQL" <db> <profile>` | `isqlline.basic` | COVERED |
| Echo input with line numbers | `-E` | `isqlline.echo` | COVERED |
| Capture to outfile | `-O <file>` | `isqlline.outfile` | COVERED |
| Force MSSQL/Sybase/Postgres mode | `-MSSQL` / `-SYBASE` / `-POSTGRES` | `isqlline.platform` / `isqlline.platform_postgres` | COVERED |
| Postgres refcursor auto-dereference — a `returns setof refcursor` result (cursor names) is FETCHed and streamed as N result sets in order, not printed as portal names (SR 52910) | (automatic, POSTGRES platform only; applies to `runsql` too) | manual — live PG target (no live Postgres in the suite; suite PG tests are flag-level) | COVERED |

### `iwho` — process list

| Outcome | Flags | Test ID | Status |
|---|---|---|---|
| Show all SPIDs | `iwho <profile>` | `iwho.all` | COVERED |
| Filter by SPID | `iwho <profile> <spid>` | `iwho.spid` | COVERED |
| Filter by login | `iwho <profile> <user>` / `<user%>` | `iwho.login` | COVERED |
| Polling timer | `-t <seconds>` | `iwho.timer` | COVERED |

### `iplan` / `iplanext` — execution plan

| Outcome | Flags | Test ID | Status |
|---|---|---|---|
| Plan for SPID | `iplan <profile> <spid>` | `iplan.basic` | COVERED |
| Plan + process info + SQL text dump | `iplanext <profile> <spid>` | `iplanext.basic` | COVERED |
| Override database | `-D <db>` | `iplan.database` | COVERED |
| Override host/port/user/pass | `-H -p -U -P` | `iplan.overrides` | COVERED |

---

## 2. Script execution

### `runsql` — execute SQL script

| Outcome | Flags | Test ID | Status |
|---|---|---|---|
| Run script in DB | `runsql <script> <db> <profile>` | `runsql.basic` | COVERED |
| Echo input | `-E` | `runsql.echo` | COVERED |
| Sequence loop | `-F <first> -L <last>` | `runsql.seq` | COVERED |
| Preview compiled SQL (no execute) | `--preview` | `runsql.preview` | COVERED |
| Skip changelog | `--changelog:n` | `runsql.no_changelog` | COVERED |
| Outfile + errfile split | `-O <file>` (runcreate: output to `.out`, an empty `.err` beside it, as legacy) | `runsql.outfile` | COVERED |

### `runcreate` — multi-step build orchestrator

| Outcome | Flags | Test ID | Status |
|---|---|---|---|
| Run a create file | `runcreate <script> <profile>` | `runcreate.basic` | COVERED |
| Background + log file | `runcreate <script> <profile> <log> -bg` (NB: `-bg` is a wrapper concept, not in source) | `runcreate.bg` | COVERED |
| Outfile (named or `-O`) | `runcreate <script> <profile> <file>` / `-O <file>` | `runcreate.outfile` | COVERED |
| Comments + `#NT`/`#UNIX` platform lines | (file format, not a flag) | `runcreate.platform_lines` | COVERED |
| Dispatches `runsql`/`import_options`/`compile_actions`/`install_msg`/`install_required_fields`/`create_tbl_locations`/`i_run_upgrade` from inside the file | (file format; import steps reload on Postgres, else live, see architecture.md § Live import path) | `runcreate.dispatch_*` | COVERED |

### `i_run_upgrade` — versioned upgrade scripts

| Outcome | Flags | Test ID | Status |
|---|---|---|---|
| Run upgrade (3-arg) — `<server> <upgrade_no> <script>` | `i_run_upgrade <profile> <upgrade-no> <script>` | `iupgrade.smoke` | COVERED |
| Run upgrade (4-arg) — prepend explicit database | `i_run_upgrade <db> <profile> <upgrade-no> <script>` | `iupgrade.smoke` (verified by Common.cs `i_run_upgrade_variables`) | COVERED |
| Outfile / echo | `-O <file>` / `-e` | `iupgrade.outfile` | COVERED |
| Legacy flow — insert, whole script through runsql (`-r` refno), end_tm update, each printing its count | `i_run_upgrade [-r refno] <db> <profile> <upgrade-no> <script>` | `iupgrade.legacy_flow` | COVERED (live Sybase) |
| Real upgrade-script shape: `sp_renametoold`, `!!runsql tbl_x.sql &db& &sv&` (nested runsql, its changelog, isql's `[sh:]` line), old rows copied back; mock table in sbntest, everything removed and checked | (script content) | `iupgrade.bang_runsql_mock` | COVERED (live Sybase) |
| Bails when already run (upgrade row in `&upgrades&`) | (re-run the same upgrade) | `iupgrade.legacy_flow` | COVERED (live Sybase) |
| Bails when the `CONTROL` row is missing | (profile without `&upgrades&`) | (none) | GAP |

---

## 3. Setup compile commands

All four use the shared `--edit-header` / `--no-edit-header` / `--edit-detail`
/ `--no-edit-detail` / `--compile` / `--no-compile` / `--skip-edit` flag
vocabulary defined in `InteractiveMenus.EditCompileBoolFlagNames`.

**Agent flow for all three:** write the source file(s) directly with the
correct content, then run `<cmd> PROFILE --skip-edit --compile`. The
`--edit-*` flags are for humans only and are excluded from the agent contract.

### `set_actions` (alias `eact`)

Interactive flow:
1. Y/N — edit `actions` (default Y)
2. Y/N — edit `actions_dtl` (default Y)
3. Y/N — compile to DB (default Y)

| Menu path | Outcome | Headless flag | Test ID | Status |
|---|---|---|---|---|
| Prompt 1 = Y | Launch editor on header file | `--edit-header` | `set_actions.edit_header` | SKIP-AGENT |
| Prompt 1 = N | Skip header editor (agent already wrote the file) | `--no-edit-header` or `--skip-edit` | `set_actions.skip_header` / `set_actions.no_edit_header` | COVERED |
| Prompt 2 = Y | Launch editor on detail file | `--edit-detail` | `set_actions.edit_detail` | SKIP-AGENT |
| Prompt 2 = N | Skip detail editor | `--no-edit-detail` or `--skip-edit` | `set_actions.no_edit_detail` | COVERED |
| Prompt 3 = Y | Run `compile_actions_main.Run` | `--compile` | `set_actions.compile_smoke` | COVERED |
| Prompt 3 = Y, live (default) or reload | Live keyed diff of the actions tables, or the legacy `ba_compile_actions` reload; live needs table DML grants, see architecture.md § Live import path | `--compile [--live\|--reload] [--batch-size N] [--pause-ms N] [--dry-run [--plan-file F]]` | `ActionsDispatchTests.*` / `ActionsTargetTests.*` (see Live import below) | COVERED |
| Prompt 3 = N | Print "Finished." and exit 0 | `--no-compile` | `set_actions.no_compile` | COVERED |
| (composite) | Skip both edits + compile only | `--skip-edit` | `set_actions.skip_edit` | COVERED |
| (error) | Source files missing → exit non-zero | (n/a) | `set_actions.error_header_missing` / `.error_detail_missing` / `.error_profile_missing` | COVERED |

### `set_required_fields` (alias `ereq`)

Identical menu/flag shape to `set_actions`. Targets `required_fields` and
`required_fields_dtl` source files; compile via
`compile_required_fields_main.Run`.

| Menu path | Outcome | Headless flag | Test ID | Status |
|---|---|---|---|---|
| Prompt 1 = Y | Launch editor on header | `--edit-header` | `set_required_fields.edit_header` | SKIP-AGENT |
| Prompt 1 = N | Skip header editor | `--no-edit-header` / `--skip-edit` | `set_required_fields.no_edit_header` / `.skip_edit` | COVERED |
| Prompt 2 = Y | Launch editor on detail | `--edit-detail` | `set_required_fields.edit_detail` | SKIP-AGENT |
| Prompt 2 = N | Skip detail editor | `--no-edit-detail` / `--skip-edit` | `set_required_fields.no_edit_detail` | COVERED |
| Prompt 3 = Y | Run `compile_required_fields_main.Run` | `--compile` | `set_required_fields.compile_smoke` | COVERED |
| Prompt 3 = N | exit 0 | `--no-compile` | `set_required_fields.no_compile` | COVERED |
| (error) | Source files missing → exit non-zero | (n/a) | `set_required_fields.error_*` | COVERED |

### `set_table_locations` (alias `eloc`)

Interactive flow:
1. Y/N — edit `table_locations` (default Y)
2. Y/N — compile to DB (default Y)

| Menu path | Outcome | Headless flag | Test ID | Status |
|---|---|---|---|---|
| Prompt 1 = Y | Launch editor | `--edit-header` | `set_table_locations.edit_header` | SKIP-AGENT |
| Prompt 1 = N | Skip editor | `--no-edit-header` / `--skip-edit` | `set_table_locations.no_edit_header` / `.skip_edit` | COVERED |
| Prompt 2 = Y | Run `compile_table_locations_main.Run` | `--compile` | `set_table_locations.compile_smoke` | COVERED |
| Prompt 2 = N | exit 0 | `--no-compile` | `set_table_locations.no_compile` | COVERED |
| (n/a — flag only) | Clear + re-merge the resolved options cache (`%TEMP%/options.*.tmp`), print its path, exit 0. With `--compile` it runs first so the compile can'''t read a stale cache. | `--rebuild` (alias `--rebuild-cache`) | `set_table_locations.rebuild` / `.rebuild_then_compile` / `.rebuild_location` / `.shows_cache_path` | COVERED |
| (error) | Source file missing → exit non-zero | (n/a) | `set_table_locations.error_source_missing` / `.error_profile_missing` | COVERED |
| (compile) | Location as option, hard-coded name or exact (ends in `.`); remote exact location writes no row; an entry with no location fails naming the line (SR 53845) | (n/a) | `TableLocationParseTests.*` / `TableLocationMergeTests.*` | COVERED |

### `set_options` (alias `eopt`)

Interactive flow (dynamic menu, redrawn each loop):
- `1` Add new options → MOD info wizard → option-create loop → merge prompts
- `2` Edit existing options → file-edit prompts
- `3` Import (Sync Check) → checkbox UI for adds/removes
- `4..N` Edit `options.def` / `options.{company}` / `options.{company}.{db}*`
- `N+1..M` Copy each non-`def` file → new name prompt
- `99` Exit

| Menu path | Outcome | Headless flag(s) | Test ID | Status |
|---|---|---|---|---|
| `1` Add → wizard → review | Append new option to `options.def` with MOD markers + `CHG` header line | `--add NAME --type value\|onoff --static\|--dynamic --default V\|--state on\|off [--description T] --mod-num M --mod-name U --mod-reason R` | `set_options.add_value` / `set_options.add_onoff` | COVERED |
| `1` → Add → "Merge into company?" Y | Insert new options into `options.<company>` under MOD markers | `--merge-company` (with same MOD flags + optional `--customize K=V`) | `set_options.merge_company` | COVERED |
| `1` → Add → "Merge into profile?" Y | Same, into `options.<company>.<profile>` | `--merge-profile` | `set_options.merge_profile` | COVERED |
| `2` Edit | Launch editor on profile + company files | (agent writes the file directly — no flag) | — | SKIP-AGENT |
| `3` Import (Sync) — checkbox UI Add | Insert selected missing options | `--sync --all-adds` or `--sync --add-only N1,N2` | `set_options.sync_all_adds` / `set_options.sync_add_only` | COVERED |
| `3` Import (Sync) — checkbox UI Remove | Remove selected extras | `--sync --all-removes` or `--sync --remove N1,N2` | `set_options.sync_all_removes` / `set_options.sync_remove` | COVERED |
| Dynamic `4..N` Edit options.{X} | Launch editor on the picked file | (agent writes the file directly — no flag) | — | SKIP-AGENT |
| Dynamic `N+1..M` Copy options.{X} | Copy file to new name | `--copy options.SRC --to options.DST` | `set_options.copy` | COVERED |
| (n/a — flag only) | Clear + re-merge the resolved options cache, print its path, exit 0. Combined with another action (e.g. `--import`) it runs first. | `--rebuild` (alias `--rebuild-cache`) | `set_options.shows_cache_path` (+ shared with `set_table_locations.rebuild`) | COVERED |
| Post-action "Import to DB?" Y | Run `compile_options_main.Run` (recompiles `table_locations` with `--reload` only) | `--import` (composable with any other action) | `set_options.import_smoke` / `set_options.add_then_import_smoke` | COVERED |
| Import, live (default) or reload | Live keyed diff of `options`, or the legacy `i_import_options` reload; live needs table DML grants, see architecture.md § Live import path | `--import [--live\|--reload] [--batch-size N] [--pause-ms N] [--dry-run [--plan-file F]]` | `OptionsDispatchTests.*` / `OptionsTargetTests.*` (see Live import below) | COVERED |
| `--customize NAME=VALUE` | Override default during merge/sync (value or onoff) | `--customize K=V` (repeatable) | `set_options.customize_value` / `set_options.customize_onoff` | COVERED |
| (error) | Every validation surface (missing flags, bad combos, name length, duplicates, missing MOD info, bad copy target, mutex actions, malformed customize) | (n/a) | `set_options.error_*` (16 tests) | COVERED |
| `99` Exit | exit 0 | (default when no action flags) | — | COVERED |

**Validation surfaces (still enforced in headless):**
- `--add` requires `--type`, exactly one of `--static`/`--dynamic`, plus
  `--default` (value) or `--state` (onoff).
- Name ≤ 8 chars, must be unique against `options.def`.
- All merges + `--add` require all three of `--mod-num` / `--mod-name` /
  `--mod-reason`.
- `--customize NAME=VALUE` overrides per-option defaults during merge/sync.
  Onoff customizations must be `on`/`off` (or `+`/`-`).

### Live import (`set_options --import`, `set_actions --compile`, `set_messages --import`)

The three imports take the live path by default (`LiveCompile.DefaultMode`): the
target rows are computed from the source files, diffed against the database by
key, and only the differing rows are written. `--reload` keeps the legacy bulk
copy and proc reload (`i_import_options`, `i_compile_*messages`,
`ba_compile_actions`). On a Postgres profile the live path exits 1 with "live import not
supported on Postgres; use --reload" before any read. Tests are xUnit, `tests/LiveCompile.Tests`.

| Path | Outcome | Headless flag(s) | Test ID | Status |
|---|---|---|---|---|
| Live (default) | Keyed delete/update/insert of the differing rows; no truncate, no whole-table delete | (default) or `--live` | `EngineTests.Diff_*` / `ArgsTests.Default_IsTheNamedConstant_Live` | COVERED |
| Legacy reload | Bulk copy and proc reload, as before 3.5.82 | `--reload` (excludes `--live`, `--dry-run`, `--batch-size`, `--pause-ms`) | `ArgsTests.Flags_Rejected` | COVERED |
| Batching | One transaction per batch, each in its own `go`; default 50 statements, max 1000 | `--batch-size N` | `EngineTests.Batches_SizeBoundaries_OrderAndOwnTransaction` | COVERED |
| Pause | Client-side sleep between batches; default 0, max 60000 | `--pause-ms N` | `ArgsTests.Flags_SelectMode_AndValues` | COVERED |
| Dry run | Writes the planned SQL (default `<temp>/<name>.plan.sql`) and touches no table | `--dry-run [--plan-file F]` | `EngineTests.Run_DryRun_WritesPlanOnly` | COVERED |
| Readback | Re-diff after the batches; exit 1 and the differing keys when not empty | (always on the live path) | `EngineTests.Run_ReadbackEmpty_Succeeds_NonEmpty_FailsWithKeys` | COVERED |
| (error) | A failed batch rolls back and stops the run | (n/a) | `EngineTests.Run_StopsAtFirstFailedBatch` | COVERED |

**Rules enforced:**
- Every delete and update is keyed on the table's whole unique key.
  `EngineTests.Batches_EveryDeleteAndUpdateIsKeyedOnTheWholeKey`.
- Per-row results equal the legacy reload: dynamic options keep their database value,
  a site's own-company gui_messages translations are kept, action text, menus, shix
  and profile details follow `ba_compile_actions`. `OptionsTargetTests.*` /
  `MessagesTargetTests.*` / `ActionsTargetTests.*` (golden `Golden_2147_AsOnGonzo`) /
  `ActionModelTests.*`.
- Row triggers on the target tables write one `ba_gen_chg_log` row per statement inside
  the batch's transaction; that cost is why the batch is capped at 1000. The live path
  writes its own change-log rows (`LiveChangeLog`) in place of the procs' ones.
  `ChangeLogTests.MsgGuiRow_AndDescriptionFits`.
- Trigger side effects: deleting an `actions` row fires `actions_del`, which removes that
  (`s#act`, `ix`) from every profile; `action_profile_details_iud` writes a log row per
  profile-row change; the `gui_messages` trigger writes log rows only when option `gclog2` is on.
  `ActionsTargetTests.Reset_MessagelessActionDropsOtherProfiles_StaleRowLeftToTrigger`.
- Messages: for each message type whose rows changed, the legacy proc
  (`i_compile_ibs_messages`, `i_compile_jam_messages`, `i_compile_sqr_messages` +
  `i_compile_jrw_messages`) runs after the readback matches, because it rebuilds the
  derived tables; unchanged types run no proc. `MessagesTargetTests.ProcsFor_OnlyChangedTypes`.
- Sybase profiles with `DATA_CHARSET`: string literals are converted so the stored bytes
  equal what the bulk copy stores, and the readback converts back.
  `EngineTests.Charset_TransformOnlyStringLiterals` / `CharsetTests.ToServer_StoresDataBytes_AndReadbackRoundTrips`.

---

## 4. Messages

### `extract_msg` — fully automated (export + recompile)

| Outcome | Flags | Test ID | Status |
|---|---|---|---|
| BCP OUT every message table → `<setup>/css.<ext>` flat files, then `compile_msg` to reimport | `extract_msg <profile>` | `extract_msg.basic` | COVERED |

No prompts — this is the "round-trip" agent-friendly entry point.

### `compile_msg` / `set_messages` — full headless parity

Both binaries route to `InteractiveMenus.RunSetMessages`. Headless mode kicks
in when any of `--import`, `--export`, `--on-saved`, or `--yes` is present;
otherwise the interactive menu is byte-for-byte unchanged.

Interactive flow:
  1. Mode prompt: `1` import, `2` export, `99` cancel
  2. If export: "WARNING: …overrides local message files. Are you sure?" Y/N
  3. If import: runs `compile_msg_main.Run`. If `<gui_messages_save>` has
     rows, 3-way prompt: `1` keep saved translations, `2` discard, `3` cancel.

| Menu path | Outcome | Headless flag | Test ID | Status |
|---|---|---|---|---|
| `1` Import → no saved rows | BCP IN every message file, run `i_compile_messages` / `i_compile_jam_messages` / `i_compile_jrw_messages` | `set_messages --import` | `set_messages.import` | COVERED |
| `1` Import, live (default) or reload | Live keyed diff of the message tables, then the proc of each changed type; or the legacy BCP IN reload; live needs table DML grants, see architecture.md § Live import path | `set_messages --import [--live\|--reload] [--batch-size N] [--pause-ms N] [--dry-run [--plan-file F]]` | `MessagesDispatchTests.*` / `MessagesTargetTests.*` (see Live import below) | COVERED |
| `1` Import → saved rows → keep | Skip save step, restore at end | `set_messages --import --on-saved keep` (default) | `set_messages.import_keep_saved` | COVERED |
| `1` Import → saved rows → discard | `DELETE <gui_messages_save>`, then save again | `set_messages --import --on-saved discard` | `set_messages.import_discard_saved` | COVERED |
| `1` Import → saved rows → cancel | exit 0, no changes | `set_messages --import --on-saved cancel` | `set_messages.import_cancel_saved` | COVERED |
| `2` Export → confirm | BCP OUT every message table → flat files | `set_messages --export --yes` (required; replaces "Are you sure?" prompt) | `set_messages.export` | COVERED |
| `2` Export → no | exit 0 | (no flag — just omit `--export`) | — | COVERED |
| `99` Cancel | exit 0 | (no flag — no action) | — | COVERED |
| (error) | Every validation surface — mutex, no primary action, missing `--yes`, bad `--on-saved` value, unknown profile | (n/a) | `set_messages.error_*` (5 tests) + `compile_msg.*` (2 tests) | COVERED |

**CLI surface:**

```
set_messages PROFILE
  ( --import | --export )           # mutually exclusive primary action
  [--on-saved keep|discard|cancel]  # only meaningful with --import; default keep
  [--yes]                           # required for --export
                                    # (replaces the "Are you sure?" prompt)
```

Implementation notes (shipped):
- `RunSetMessagesHeadless` in `InteractiveMenus.cs` dispatches via
  `CliArgs.AnyPresent(args, "--import", "--export", "--on-saved", "--yes")`.
  The last two are included so a misuse like `--on-saved keep` without
  `--import` produces a clean error instead of a stdin hang.
- `OnSavedTranslations { Prompt, Keep, Discard, Cancel }` enum in
  `CompileMsg.cs` replaces the 3-way `Console.ReadLine` block. Default
  `Prompt` preserves interactive UX; `batch:true` callers (runcreate
  dispatch) and headless callers bypass the prompt.
- `compile_msg.exe` accepts the same flags (both binaries route to
  `RunSetMessages`).
- The flag list `SetMessagesBoolFlagNames = { "--import", "--export", "--yes" }`
  is handed to `CliArgs.StripLongFlags` from `Program.cs` in both
  `set_messages` and `compile_msg` entry points.
- The 3-way saved-translations prompt today fires inside `compile_msg_main.Run`.
  Plumb the choice as an enum on the call (default `Keep`); the existing
  `batch=true` path already implies `Keep`, so the new flag just makes it
  selectable.

---

## 5. Profile management

### `set_profile` — fully headless

Interactive main menu:
- `1` New profile (wizard, 6+ steps)
- `2` Existing profile → submenu: View / Test / Edit / Copy / Delete
- `3` IDE Integration → per IDE, an Add item (installs or updates the bundled `compilers.vsix`; label shows installed state) and a Remove item; `98` Back, `99` Exit. An invalid choice stays in this menu; after any action the menu is shown again. Items come from the IDE registry (`IdeIntegrations.cs`): `1` Add to VS Code, `2` Remove from VS Code
- `4` Open settings.json (launches editor)
- `5` Shared profiles
- `6` MSSQL session settings → shows the `SQLCMDINI` value, the active source and the script; `1` Modify (opens the file in use), `2` Set the path, `3` Turn off / Turn on, `4` Revert to shipped defaults, `98` Back, `99` Exit
- `99` Exit

| Menu path | Outcome | Headless flag | Test ID | Status |
|---|---|---|---|---|
| `1` New → wizard → save | Add profile to `settings.json` + create SQL-source symlinks | `--create NAME --platform mssql\|sybase\|postgres --host H --user U --password PW [--port N] [--company C] [--language L] [--sql-source PATH \| --raw] [--alias A,B] [--database DB]` | `set_profile.create_mssql` / `set_profile.create_raw` / `set_profile.create_postgres` | COVERED |
| `2` → Edit → save | Replace any of the fields above | `--edit NAME [any --create flag] [--no-aliases]` | `set_profile.edit_port` / `set_profile.edit_clear_aliases` | COVERED |
| `2` → View | Print profile details | `--view NAME` | `set_profile.view` | COVERED |
| `2` → Copy → save | Clone profile (aliases cleared) | `--copy SRC --to DST` | `set_profile.copy` | COVERED |
| `2` → Delete → confirm | Remove from `settings.json` | `--delete NAME --yes` (mandatory `--yes`) | `set_profile.delete_yes` / `set_profile.delete_without_yes_errors` | COVERED |
| `2` → Test → `1` SQL Source | Verify `IRPath` + `css/setup/` exists | `--test NAME --what sql-source` | `set_profile.test_sql_source` | COVERED |
| `2` → Test → `2` Connection | Attempt connection (3 query fallback for Sybase; Postgres probes `SELECT version()` falling back to `SELECT 1`) | `--test NAME --what connection` (no credential-retry prompt headless) | `set_profile.test_connection` | COVERED |
| `2` → Test → `3` Options | Resolve a placeholder against the full merged set — `options.<ServerType>` + `options.<company>` + `options.<company>.<server>` + `table_locations` (mirrors `Options.GenerateOptionFiles`). A bare token (e.g. `users`) is normalized to `&users&` so table names resolve; the file list shows each merge input incl. `table_locations`. The resolved cache file (`%TEMP%/options.[platform.]<company>.<profile>.tmp`, reused for 60 min) is reported with its path and age; `--rebuild` clears and re-merges it. | `--test NAME --what options [--resolve PLACEHOLDER] [--rebuild]` | `set_profile.test_options` / `.test_options_bare_token` / `.test_options_rebuild` | COVERED |
| `2` → Test → `4` Table locations | Verify `table_locations` file exists, then report the resolved options cache path/age and offer to clear + rebuild it | `--test NAME --what table-locations [--rebuild]` | `set_profile.test_table_locations` / `.test_table_locations_shows_cache_path` | COVERED |
| `2` → Test → `5` Changelog | Verify `gclog12` on, `ba_gen_chg_log_new` exists, insert test row | `--test NAME --what changelog` | `set_profile.test_changelog` | COVERED |
| `2` → Test → `6` Symbolic links | Create missing short-path shortcuts under `IRPath`, sourced from the tree's own `create_links.sh` (else built-in list); skips any whose short path/shortcut already exists | `--test NAME --what symlinks` | `set_profile.test_symlinks` | COVERED |
| `2` → Test → all | Run all six in order | `--test NAME --what all` | `set_profile.test_all` | COVERED |
| `3` IDE Integration → `1` Add to VS Code | Run `code --install-extension <exe dir>/compilers.vsix --force` (VS Code CLI from PATH or the usual install folders; Node deprecation warnings suppressed via the child environment), then verify with `code --list-extensions --show-versions` that `innovative247.compilers@<running version>` is present; print installed / updated-from outcome and the F5 hint. Fails plainly when `compilers.vsix` is missing or the version is wrong, and (headless flag only) when VS Code is missing; from the menu an undetected VS Code is not selectable | `--install-vscode` (exit 0 on success, 1 on failure) | `set_profile.install_vscode` / `set_profile.install_vscode_missing_vsix` | COVERED (install test SKIPs when VS Code is absent) |
| `3` IDE Integration → `2` Remove from VS Code | Run `code --uninstall-extension innovative247.compilers`, then verify the extension is absent. Not installed is reported and counts as success | `--remove-vscode` (exit 0 on success, 1 on failure) | `set_profile.remove_vscode` (install, remove, install round trip) / `set_profile.install_remove_mutually_exclusive` | COVERED (SKIPs when VS Code is absent) |
| `3` IDE Integration (menu) | Generated from the IDE registry, listing every registered IDE so the menu shows what is supported (detection: file checks on the background probe, no spawn). An IDE not detected here keeps its numbered items, shown dark grey and not selectable: choosing one prints `<IDE> is not detected on this machine.` and stays in the menu. None detected: header line `No supported IDE detected` above the items; invalid choice stays in the menu; after an action the menu returns with refreshed installed state; 98 Back / Esc to main menu | n/a (interactive) | `set_profile.ide_menu_invalid_choice_stays` / `set_profile.ide_menu_returns_after_action` / `set_profile.ide_menu_not_detected` | COVERED (dark grey itself is manual: `tests/manual/profile-editor.md`) |
| `3` IDE Integration (out-of-date flag) | A background task probes each registered IDE from disk (no `code` spawn; `extensions.json` is authoritative, folder names only as fallback; `$VSCODE_EXTENSIONS` honoured; also `~/.vscode-server` on Linux). Older than this build: main menu item 3 reads `IDE Integration (update available)` and the Add item `Add to VS Code (installed X, update to Y)`, both yellow on a TTY. Menus never wait on it (redirected runs wait <=200 ms; the IDE menu <=200 ms); refreshed after Add/Remove | n/a (interactive) | `set_profile.ide_menu_not_detected` / `set_profile.ide_update_available_older` / `_current` / `_not_installed` / `_stale_folders` | COVERED (yellow itself is manual: `tests/manual/profile-editor.md`) |
| `4` Open settings.json | Launch editor on `settings.json` | (TTY-only — same reason) | — | SKIP |
| `5` Shared profiles → list | One full-screen list (refreshed on entry) of every local profile and every shared record. Colour is the state: Cyan = local (incl. a linked copy, shown once), White = shared record with no linked local copy, Yellow = linked and out of sync (repo newer, or your own with unpushed edits); a one-line legend sits above the menu. A short status column (Local / Mine / Linked / Repo newer / Changed here / Shared). An unlinked same-name pair shows twice (cyan + white). Right/Left details: every shared field; on a yellow row each differing field is yellow as `local -> repo: value` (never a password). Up/Down move, Space mark, letters filter (digits go to `Choice:`). Menu: `1` Sync, `2` Unlink, `3` Remove, `4` Change GitHub account, `98` Back (Esc clears the filter, else Back). Each action works on the marked rows, or the highlighted row when none are marked; the list is re-read after it with the filter kept. Redirected or too-small console: numbered coloured list + legend + the same menu, then `Which [1-N ...]` | `--shared [--refresh]` (prints Status per record) | `set_profile.shared_list` | COVERED (picker: TTY-only) |
| `5` → `1` Sync | Does what each row implies, one result line per profile: unlinked local → share it (a same-name record of someone else's is never overwritten; your own asks `Replace your shared NAME with this one and link? [y/N]`); your own linked → push your edits; linked with a newer repo copy → pull (shared fields only; local password and SQL source kept; restamped); white row → download (new: SQL source and password asked; a same-name local asks `Replace your NAME with the shared NAME and link? [y/N]`, N skips) | `--share`, `--fetch` (below) | (manual - TTY) | SKIP |
| `5` → `2` Unlink | Linked copy of someone else's record → plain local profile (it then shows twice). White row → downloaded as a local copy that never syncs (SQL source and password asked; name taken → asks for a new local name, Enter skips). Your own record: refused with a pointer to Remove | — | (manual - TTY) | SKIP |
| `2` → Edit a synced profile | Someone else's shared profile warns before the editor opens; saving a change to a shared field unlinks it (plain local profile, stops syncing). Your own record: no warning. Copy never carries the link | — | (manual - TTY) | SKIP |
| `5` → `3` Remove | Your own record only: `Remove NAME from shared profiles? [y/N]`, withdraw it from the private `innovative247/compilers-profiles` repo; every linked local copy stays, unlinked (cyan). Anyone else's record: refused in one line (the flag warns and asks) | `--unshare NAME [--yes]` | (manual - a suite run must not mutate the shared store) | SKIP |
| Headless share | Publish the password-free record; GitHub push access is the gate | `--share NAME [--note "..."] [--dry-run]` | `set_profile.share_payload_has_no_secrets` / `.share_dry_run_publishes_nothing` / `.share_unknown_profile` | COVERED |
| `5` → `4` Change GitHub account | Status (git, publishing email and source, GitHub account, live access check, local copy); switch account, change email/name, disconnect. Account and email are saved in `settings.json` `SharedProfiles` only - git config and GitHub sign-in are never changed | `--shared-status` (exit 0 when access OK) | `set_profile.shared_status_reports_email_source`, `set_profile.shared_settings_email_satisfies_identity` | COVERED (menu actions: TTY-only) |
| Headless download (new name) | Copy a shared record into `settings.json`; password and SQL source are resolved on arrival, never downloaded | `--fetch NAME [--as LOCAL] [--sql-source PATH] [--password PW \| --no-password]` | `set_profile.fetch_new` | COVERED |
| Headless download (existing profile) | Per-field merge. TTY prompts per differing field with keep-local as the default; headless demands an explicit choice and never blind-overwrites | `--fetch NAME --as EXISTING (--accept-all \| --accept-none \| --accept FIELD[,FIELD...])` | `set_profile.fetch_existing_needs_choice` | COVERED |
| `6` MSSQL session settings (screen) | `The script path is set in the environment variable SQLCMDINI.`, then `SQLCMDINI = <value>` or `SQLCMDINI is not set` (`(not found)` after a path that does not exist), a `settings.json file = <path>` line when `FILE` is set, then the source in plain words (`Using: shipped defaults <path>`, `Using: <path>`, `Using: <path> (found beside settings.json)`, `Using: <path> (set in settings.json because SQLCMDINI could not be set)`, `Off: no session settings are applied`), then the script that will run. With nothing set the shipped script runs on every MSSQL connection | `--mssql-settings show` | `set_profile.mssql_settings_show_default` / `.mssql_settings_bad_path_show_*` (5) / `.mssql_settings_unreadable_file_falls_through` | COVERED |
| `6` → `3` Turn off / Turn on | Off writes `MssqlSessionSettings` `MODE` off to `settings.json` and no script runs; Turn on removes `MODE`. `SQLCMDINI` and `FILE` are left alone | `--mssql-settings off` / `on` | `set_profile.mssql_settings_off_on` / `.mssql_settings_off_on_keeps_file` / `isqlline.mssql_session_off_concat_null` | COVERED |
| `6` → `2` Set the path | Path must exist (else an error and nothing is saved); `SQLCMDINI` is saved (user environment, or the rc files on Linux/macOS) and set for this run, the new value is printed with `Open a new terminal for other programs to pick up the change.`, and off and `FILE` are cleared | `--mssql-settings-file PATH` | `set_profile.mssql_settings_file` / `.mssql_settings_file_missing_errors` / `.mssql_settings_file_deleted_falls_through` / `.mssql_settings_process_variable_wins` / `.mssql_settings_set_clears_settings_file` | COVERED |
| `6` → `2` Set the path (variable cannot be set) | Menu: `SQLCMDINI could not be set. Use this file from set_profile instead? [Y/n]`; yes stores `FILE` in `settings.json` and prints `Using <path> from settings.json.`, no prints the manual step (`[Environment]::SetEnvironmentVariable(...)` / `export SQLCMDINI=...`). Headless: exit non-zero with the manual step and a `--use-settings-file` hint; with `--use-settings-file` the path goes straight into `settings.json` | `--mssql-settings-file PATH [--use-settings-file]` | `set_profile.mssql_settings_file_cannot_set_variable` / `.mssql_settings_use_settings_file` | COVERED (the Y/n prompt is TTY-only) |
| `6` → `1` Modify | Opens the file in use in the editor (the `settings.json` file, else the one `SQLCMDINI` names, else a `SQLCMDINI.sql` found beside `settings.json`; when none is set, first sets `SQLCMDINI` to the shipped file and leaves an off setting alone). No copy is made. Opening the shipped file prints `An update replaces this file. To keep your changes, save them to your own file and choose "Set the path".`; a file that does not exist asks `<path> does not exist. Create it from the shipped settings? [Y/n]` | (editor launch - TTY-only) | `tests/manual/profile-editor.md` | SKIP |
| `6` → `4` Revert to shipped defaults | Asks first; points `SQLCMDINI` at the shipped file (same fallback as Set the path) and clears off and `FILE`; no file is deleted | `--mssql-settings revert` | `set_profile.mssql_settings_revert` | COVERED |
| `6` (older settings) | A `SQLCMDINI.sql` beside `settings.json` with `SQLCMDINI` unset is still used (shown as found beside `settings.json`); a leftover `MODE` file in `settings.json` from an earlier build is ignored; the `MssqlSessionSettings` key survives profile saves | `--mssql-settings show`, `--edit NAME ...` | `set_profile.mssql_settings_legacy_beside_settings` / `.mssql_settings_leftover_file_mode_ignored` / `.mssql_settings_survives_edit` | COVERED |
| `6` (bad paths never break a command) | `SQLCMDINI` or `FILE` naming a missing file, a folder, an unreadable file (held open) or an invalid path (whitespace only; a NUL character): one stderr warning, the next source is used, exit code unchanged | `isqlline "select(convert(int,sessionproperty('CONCAT_NULL_YIELDS_NULL')))" master <profile>` | `isqlline.mssql_session_bad_path_*` (5) / `isqlline.mssql_session_unreadable_file` / `isqlline.mssql_session_file_concat_null_on` | COVERED (live MSSQL) |
| `configure` (SQLCMDINI step) | When `SQLCMDINI` is not set, `configure` points it at a `SQLCMDINI.sql` beside `settings.json` if there is one, else at the shipped `SQLCMDINI.default.sql`, and says so; when it is set, leaves it and prints it. Other programs see it after a restart | `<any command> configure` | `configure.basic` (checks the SQLCMDINI row) / `configure.all_binaries` | COVERED (the suite sets `COMPILERS_SQLCMDINI_STORE` to a scratch file for the whole run, so the real environment is never written) |
| `6` (reaches the server) | Default session has CONCAT_NULL_YIELDS_NULL off; with the settings off it is the driver default (on) | `isqlline "select(sessionproperty('CONCAT_NULL_YIELDS_NULL'))" master <profile>` | `isqlline.mssql_session_default_concat_null` / `isqlline.mssql_session_off_concat_null` | COVERED (live MSSQL) |
| `99` Exit | exit 0 | (default with no flags + no positional) | — | COVERED |

**Validation surfaces (still enforced in headless):**
- Names: `[A-Z0-9_]+`, not reserved (`VERSION`/`UPDATE`/`INSTALL`/`CONFIGURE`/`V`).
- `--create` requires `--platform` (`mssql`/`sybase`/`postgres` only), `--host`,
  `--user`, `--password`, plus `--sql-source` unless `--raw`. `--database` is
  optional (Postgres schema-as-database target); omitted defaults to `postgres`.
- `--delete` without `--yes` errors out.
- Aliases must not collide with existing profile names or other aliases.
- Shared records carry only `NAME`, `ALIASES`, `PLATFORM`, `RAW_MODE`, `HOST`,
  `PORT`, `DATABASE`, `COMPANY`, `DEFAULT_LANGUAGE`, `DATA_CHARSET`, `USERNAME`,
  `OWNER`, `UPDATED`, `NOTE`. `PASSWORD` and `SQL_SOURCE` are refused by name on
  every publish, which FAILS rather than scrubbing them. `--accept` only recognizes
  shareable fields. A fetched raw target skips the SQL-source step — it has no
  source tree to point at.
- `--share`, `--unshare`, `--shared`, `--shared-status`, `--fetch`, `--mssql-settings`, `--mssql-settings-file`, `--install-vscode` and `--remove-vscode` are mutually exclusive with each
  other and with `--create`/`--edit`/`--view`/`--copy`/`--delete`/`--test`.
- No git, no network, or no access to the private store: the shared actions report
  one line and do nothing. Every local profile operation still works.
- **No identity (no `SharedProfiles` email or GitHub username in settings, no git `user.email`):
  every shared action is denied**, list and fetch included (`set_profile.denied_without_git_identity`).
  The TTY setup asks once for "GitHub username or email address", defaulting to the account
  this machine already knows (pinned account, Git Credential Manager / gh login, git config).
  A username also pins the GitHub account. Nothing is ever published under an invented identity.

---

## 6. Bulk data copy

### `bcp_data` (alias `ibcp`) — bulk copy individual tables in or out

Never had a menu — the managed port of the Unix `export_sql_table_data` /
`import_sql_table_data` pair. One data file per table, named after the table
unless the datafile positional says otherwise. All BCP runs through
`ISqlExecutor.BulkCopy` (ADO.NET/Npgsql) — no native `bcp` process is ever
launched — so all three platforms are supported, POSTGRES included. The flag
set follows native Sybase/MSSQL `bcp` so the muscle memory carries over:
append by default, `-t` for the field terminator, datafile after the direction.

| Outcome | Flags | Test ID | Status |
|---|---|---|---|
| BCP OUT each table → `<table>.bcp`, print start/end + row count | `bcp_data <table...> OUT <profile>` | `bcp_data.out` | SKIP (needs an SBN table on the test target — Atlas/SRM_LOCAL has no CSS tables; manual verification only) |
| BCP IN each table: BCP IN (**append** — no truncate, as native bcp) as **one all-or-nothing unit** (or `-b` batches) → `update statistics` | `bcp_data <table...> IN <profile>` | `bcp_data.in` | SKIP (same; manual verification only) |
| Whole load is all-or-nothing by default — a row the server rejects leaves the table exactly as before the run (a transaction on MSSQL/POSTGRES, the bulk batch on Sybase) | (no flag) | — | SKIP (needs a live server + a row that fails; manual verification only) |
| Batch every N rows, traditional bcp style — a failure keeps the batches already landed | `-b <batchsize>` | `bcp_data.batchsize_flag_usage`, `bcp_data.error_bad_batchsize` | COVERED (offline: usage, `-b 0`/`-b x`/`-b -5` rejected, valid `-b` stripped as a flag) |
| Empty the table before loading (the legacy `import_sql_table_data` behavior, now opt-in) | `--truncate` (`--truncate:n` to negate) | `bcp_data.truncate_flag_usage` | COVERED (offline: usage + flag is accepted and not mistaken for a positional) |
| Field terminator other than tab — bcp's own flag, with its `\t` / `\n` / `\\` / `\0` escapes plus literal strings (`-t"\|"`, `-t,`) | `-t <field_terminator>` | `bcp_data.terminator_flag_usage`, `bcp_data.error_empty_terminator` | COVERED (offline: usage, accepted as attached or separate value, empty rejected) |
| Data file named explicitly, native-bcp style: `<table> in\|out <datafile> <profile>` (omitted → `<table>.bcp` in the current directory) | (positional) | `bcp_data.datafile_positional`, `bcp_data.error_datafile_multiple_tables` | COVERED (offline: the named file is the one reported missing on IN) |
| Data files are UTF-8 — written without BOM and LF-terminated on OUT, read BOM-tolerant on IN; on Sybase IN the server's charset is detected and logged (`server charset: cp850`) so the DATA_CHARSET reinterpretation is visible | (no flag) | — | SKIP (needs a live Sybase server; manual verification only) |
| Resolve a bare table name through `table_locations` — a name without `..` is looked up as `&name&` against the merged option set, exactly like `set_profile --test --what options`; a name that already contains `..` is used as-is | (no flag) | `bcp_data.error_unresolved_table` (resolution engaged + the unresolved diagnostic), `bcp_data.error_remote_table` (a remote `table_locations` location is refused before connecting; the resolved `db..table` actually reaching the server rides on `bcp_data.out`/`.in`) | COVERED |
| Run against a POSTGRES profile | (platform comes from the profile) | `bcp_data.postgres_offline` | COVERED (arg/resolution level — no live Postgres in the suite) |
| Capture the run log to a file | `-O <file>` (log/output capture, as in `isqlline` — **not** the data file) | — | COVERED (shared `-O` plumbing, `isqlline.outfile`) |
| Credentials / platform override | `-U user` / `-P pass` / `-MSSQL` / `-SYBASE` / `-POSTGRES` | — | COVERED (shared `DefaultCommandVariables` plumbing) |
| Print usage | `bcp_data help` | `bcp_data.usage` | COVERED |
| Multiple tables: keep going after a per-table failure, exit 1 if any failed | (legacy loop behavior) | `bcp_data.error_missing_data_file` | COVERED |
| (error) Every validation surface — missing server, bad direction, no tables, unknown profile, missing data file, unresolvable table | (n/a) | `bcp_data.error_*` (6 tests) | COVERED |

**CLI surface:**

```
bcp_data TABLE [TABLE...]           # bare name → resolved via table_locations
                                    # db..table → used as-is
         ( IN | OUT )               # direction (case-insensitive)
         [DATAFILE]                 # native-bcp slot; single table only
                                    # omitted → <table>.bcp in the cwd
         PROFILE                    # server/profile — always last
         [-t field_terminator]      # default tab; \t \n \\ \0 escapes honored
         [-b batchsize]             # commit every N rows (IN)
                                    # omitted → the whole load is one unit
         [--truncate]               # empty the table first (IN); off by default
         [-U user] [-P pass]        # credential override
         [-O outfile]               # run log — not the data file
         [-MSSQL | -SYBASE | -POSTGRES]
```

The datafile slot is resolved positionally: `IN`/`OUT` second-to-last means no
data file, third-to-last means the token between it and the profile is one.

**Error surfaces (all exit 1, message on stderr):**
- Fewer than two positionals / no server — plus usage.
- Direction is not `IN` or `OUT` — plus usage.
- No table names in front of the direction — plus usage.
- `-t` with no value — plus usage.
- `-b` with anything but a positive row count (`0`, `-5`, `x`) — plus usage.
- A data file with more than one table (`a data file requires exactly one
  table`) — plus usage.
- Unknown profile (`ProfileManager.ValidateProfile`).

**Per-table failures (message on the run log, loop continues, exit 1 at the end):**
- `IN` with no data file — `<table>.bcp` in the current directory, or the one
  named positionally (checked before anything connects).
- A bare name with no `table_locations` entry — reported as unresolved rather
  than sent to the server as a literal `&name&`.
- A table at a remote `table_locations` location (`srv.db.dbo.`) — refused, bulk
  copy runs against the local server only. An exact local location
  (`db.dbo.`) is copied as `db..table`.
- `truncate` (only with `--truncate`) / `BulkCopy` failure.

**Atomicity notes:**
- **A load is all-or-nothing; an export is not.** No `-b`: the whole file lands
  or none of it does, so a table is never left half-loaded. With `-b N`: the
  boundary moves to every N rows, exactly like traditional bcp — a failure
  discards only the batch it happened in and everything before it stays. OUT
  opens nothing: a single `SELECT` / `COPY TO STDOUT` is already
  statement-consistent, and native `bcp out` has no transaction either.
- **MSSQL** — an external `SqlTransaction` passed to `SqlBulkCopy`, whose
  `BatchSize` then only controls how often rows go over the wire;
  `SqlBulkCopyOptions.UseInternalTransaction` with `BatchSize = N` for `-b`.
- **POSTGRES** — an `NpgsqlTransaction` around the `COPY` (COPY joins the
  connection's open transaction); `-b` is one transaction + one COPY per chunk.
- **Sybase — the bulk batch, not a transaction.** ASE refuses a bulk insert
  inside one: `BULK INSERT command not allowed within multi-statement
  transaction.` The `AseBulkCopy(AseConnection, AseTransaction)` overload exists
  but the server rejects it and the driver reports `Connection entered broken
  state`, so **no transaction is ever opened for a Sybase load**. ASE's own unit
  of atomicity does the job: a row the server rejects discards the entire
  in-flight batch. Measured on ASE 16 with a 1500-row load whose 1200th row
  violates a unique index — one batch: 0 rows landed; 500-row batches: the
  first 1000 rows stayed and the failing batch was discarded whole. So `-b N`
  is N-row bulk batches, and the guarantee matches the other two platforms by a
  different mechanism. Do not "fix" this by adding a transaction.
- The status line each import prints says which one is in play — `Loading in a
  single transaction …` on MSSQL/POSTGRES, `Loading as one bulk batch — the
  server discards it on failure.` on Sybase.
- `--truncate` runs as its own statement **outside** the load transaction, and
  `update statistics` / `analyze` runs after it has committed. Neither is
  transaction-safe on Sybase ASE: ASE refuses `truncate table` inside a user
  transaction unless the database has `ddl in tran` set. Do not reason about
  this from MSSQL behavior — the two servers differ here.

**Platform notes:**
- `truncate` and the post-import stats call go out with the **bare** table name
  plus the database handed to the executor — initial catalog on MSSQL/Sybase,
  `search_path` on POSTGRES (where the `db..table` db part is a schema). There
  is no portable `db..table` form in plain SQL; `BulkCopy` still gets the
  qualified name and each executor splits it itself.
- The post-import stats call is `update statistics <table>` on Sybase/MSSQL and
  `analyze <table>` on POSTGRES. Either way the rows are already in, so a
  refusal is logged as a warning and the table still counts as imported.
- On IN the executors print their own `N rows copied.`; `bcp_data` adds the
  count line only for OUT (where `BulkCopyOut` prints just
  "rows successfully extracted").
- Data files are UTF-8 on every platform (`ibs_compiler_common.OpenBulkWriter` /
  `ReadBulkLines` — no BOM out, BOM tolerated in). MSSQL is collation-aware and
  POSTGRES is UTF-8, so that is the whole story there; on Sybase the char data
  still passes through `SybaseExecutor`'s DATA_CHARSET reinterpretation against
  the server's own charset, which IN logs as `server charset: <name>`. No
  charset is ever pinned in a connection string — the server declares it.
- The `-t` terminator is bcp-faithful: the delimiter is never quoted or escaped
  inside data. On POSTGRES the COPY wire format still separates fields with
  tabs, so its tab escaping is unchanged for the default and a tab inside data
  simply stays a tab when the terminator is something else.

---

## 6b. SQL unit tests

### `sql-test` — run `test_*` procs; bench mode and read budgets (SR 53527)

These cases run against a live Sybase profile (`-SybaseProfile`, default
`GONZO`) and its `sbntest` database, which carries the deployed `bench_*`,
`test_*` and `selftest_*` procs. They SKIP when that profile is absent from
`settings.json`. Read counts are data-dependent, so the cases assert output
shape and exit codes only.

| Outcome | Flags | Test ID | Status |
|---|---|---|---|
| List benchmarks without running them | `sql-test <db> <profile> --bench <like> --list` | `sql-test.bench.list` | COVERED |
| Run benchmarks: one warm-up plus N measured runs, one `<name>  <N>  <n> reads/op  <n> phys/op  <n> writes/op` line each; per-table lines with `--verbose` | `--bench <like>` [`--count <n>`] [`--verbose`] | `sql-test.bench.run` | COVERED |
| Write results as JSON (`schema: 1`, `threshold_pct` from `-- @bench-threshold:`) | `--bench-out <file>` | `sql-test.bench.out` | COVERED |
| Compare against a saved baseline; a reads regression over the threshold ends `! (threshold N%)` and exits 1 | `--bench-baseline <file>` | `sql-test.bench.baseline` | COVERED |
| Merge PASS results into the baseline (created if missing); exits 0 | `--bench-baseline <file> --bench-update-baseline` | `sql-test.bench.update` | COVERED |
| Read budget within limit passes | test body calls `pro_test_measure_start` + `pro_test_assert_max_reads` | `sql-test.budget.pass` | COVERED |
| Read budget exceeded fails with `FAIL: <label> (max_reads=<n> actual=<n>)`, exit 1 | (same) | `sql-test.budget.fail` | COVERED |
| Budget without a start marker is an ERROR (`budget without pro_test_measure_start`), exit 1 | (same) | `sql-test.budget.no-start` | COVERED |
| Output of tests without a budget unchanged by bench mode, even with `--verbose` (no table stats or `@sql-test:` markers) | `--pattern <like> --verbose` | `sql-test.plain.unchanged` | COVERED |

---

## 6c. API3 proc deploy check

### `check_api_procs` — compare a recorded API3 declaration with a deployed APIEngine

Runs over HTTPS (http only for localhost) against a deployed APIEngine and needs no database access. Tests are xunit cases in `tests/CheckApiProcs.Tests`; they use fixture declarations and a stubbed HTTP layer.

| Outcome | Flags | Test ID | Status |
|---|---|---|---|
| All procs match: `OK`, exit 0 | `--declaration <path>` | `AllMatch_Ok_Exit0` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Proc not in the engine list: `MISSING`, exit 1 | (same) | `Missing_Fails` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Declared name over 32 characters matches by prefix; map fetched by full name | (same) | `LongName_PrefixMatch` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Parameter renamed, retyped, reordered, default or output changed: `PARAM-DIFF`, exit 1 | (same) | `ParamChanged_Fails` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Recorded optional parameter removed on the engine: `PARAM-DIFF`, exit 1 | (same) | `RecordedOptionalRemoved_Fails` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Extra optional engine parameter at any position: `OK` | (same) | `ExtraOptional_Ok` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Engine requires a parameter not declared: `PARAM-DIFF`, exit 1 | (same) | `ExtraRequired_Fails` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Case and whitespace in types ignored: `OK` | (same) | `Normalisation_Ok` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Result-set column difference: `RESULT-DIFF`, warning only, exit 0 | (same) | `ColumnDiff_WarnsOnly` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Extra live result set ignored | (same) | `ResultSetDecoy_Ignored` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Stale map: `MAP-STALE` with remap hint, warning only, exit 0 | (same) | `Stale_ReportsHint_NotFail` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Stale map and parameter difference: `PARAM-DIFF`, exit 1 | (same) | `StaleAndDiff_Fails` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Map request fails: `MAP-ERROR`, exit 1 | (same) | `MapError_Fails` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Connectivity, auth or list failure exits 3 | (same) | `Connectivity_Exit3` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Usage error exits 2 | missing URL or `--declaration`, unknown flag, `--json` with `--quiet`, non-loopback `http://`, `--names` without `--record`, `--proc` with `--record`, an extra positional argument | `Usage_Exit2` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Unsupported `formatVersion` major exits 2 | (same) | `UnknownMajor_Exit2` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Hand-kept names list given as `--declaration` exits 2 | `--declaration <names file>` | `NamesOnlyInCheckMode_Exit2` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| `--proc` naming an undeclared proc exits 2 | `--proc <name>` | `UndeclaredProcFilter_Exit2` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Never calls build or execute | (check and record) | `NeverBuildsOrExecutes` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Record writes a declaration that checks `OK` against the same engine | `--record --names --consumer --release --out` | `Record_RoundTrips` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Record fails and writes nothing when an unmarked name is missing | `--record ...` | `Record_MissingName_Fails` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Record fails and writes nothing when a map is stale | `--record ...` | `Record_StaleMap_Fails` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| JSON report | `--json` | `Json_Report` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Password and token never appear in output | (env credentials) | `NoSecretsInOutput` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Plain `http://` accepted for localhost | `http://localhost:<port>` | `HttpLoopback_Ok` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Map never built (empty `createdOn`): not stale, check mode | (same) | `NeverMapped_NotStale_Check` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Map never built (empty `createdOn`): not stale, record mode | `--record ...` | `NeverMapped_NotStale_Record` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Unquoted `null` default compared case-insensitively: `OK` | (same) | `NullKeywordCase_Ok` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Quoted default compared case-sensitively: `PARAM-DIFF`, exit 1 | (same) | `QuotedDefaultCase_Fails` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| GET retried once on 5xx | (same) | `GetRetriedOnce_On5xx` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| `POST /auth` never retried on 5xx | (same) | `AuthNotRetried_On5xx` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Missing `SBN_USERNAME` or `SBN_PASSWORD` exits 2 | (env credentials) | `MissingCredentials_Exit2` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| `recordedAt` written with invariant culture | `--record ...` | `RecordedAt_InvariantCulture` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Password and token absent from output on a map error | (env credentials) | `NoSecretsInOutput_MapError` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Password and token absent from output on exit 3 | (env credentials) | `NoSecretsInOutput_Exit3` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Marked proc present: `UNVERIFIED`, warning only, exit 0; map not fetched | `unrecorded: true` in the declaration | `MarkedPresent_Unverified_Exit0` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Marked proc absent: `MISSING`, exit 1 | (same) | `MarkedAbsent_Missing_Exit1` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Marked proc with outdated map: `UNVERIFIED`, no stale flag or remap hint (text and JSON) | (same) | `MarkedStale_Unverified_NoStaleFlag` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Marked entry with `parameters` exits 2 | (same) | `MarkedWithParameters_Rejected_Exit2` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Marked entry with only `resultSets` exits 2 | (same) | `MarkedWithResultSetsOnly_Rejected_Exit2` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Non-boolean `unrecorded` exits 2 | (same) | `UnrecordedNotBoolean_Rejected_Exit2` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Non-boolean `unrecorded` on an entry with no name names "a procedure" | (same) | `UnrecordedNotBoolean_NoName_NamesAProcedure` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| `unrecorded: false` or `null` treated as unmarked | (same) | `UnrecordedFalseOrNull_IsUnmarked` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| `--proc` selects a marked proc | `--proc <name>` | `ProcFilter_Marked_Works` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| JSON report counts `UNVERIFIED` as non-failing | `--json` | `Json_Unverified` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Marked name over 32 characters sharing its prefix with a listed proc: `UNVERIFIED` even when absent (documented limitation) | `unrecorded: true` in the declaration | `LongMarkedName_SharedPrefix_Unverified_DocumentedLimitation` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Record writes a marked name name-only; the result checks `UNVERIFIED` | `--record ...` | `Record_Marked_NameOnly_RoundTrips` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Record accepts bare names mixed with marked objects | `--record ...` | `Record_MixedShapes_BareStringAndMarkedObject` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Record fails and writes nothing on a stale mark (marked name present); its map is not fetched | `--record ...` | `Record_StaleMark_Fails` | COVERED (xunit, tests/CheckApiProcs.Tests) |
| Record fails on an unmarked missing name; an absent marked name is not reported | `--record ...` | `Record_UnmarkedMissing_Fails_MarkedAbsentNotReported` | COVERED (xunit, tests/CheckApiProcs.Tests) |

---

## 7. Self-management (all CLI-only — present on every binary)

| Outcome | Flags | Test ID | Status |
|---|---|---|---|
| Print version | `<cmd> version` | `version.print` | COVERED |
| Self-update from GitHub releases | `<cmd> update` / `<cmd> install` | `version.update_dryrun` | COVERED (smoke only — don't actually upgrade) |
| Show config, fix PATH/settings.json | `<cmd> configure` | `configure.basic` | COVERED |

---

## 8. Out-of-scope (explicitly never exposed to agents)

### `transfer_data`

Bulk data transfer between databases. Interactive checkbox UI, state files,
BCP files on disk. **Permanently excluded from headless mode and from this
test suite by team policy.** Any future request to add `--flags` here must be
rejected — see project notes / session record.

### `set_profile --open-settings`

Requires launching an editor on `settings.json`. There is no useful headless
equivalent — an agent edits `settings.json` directly.

---

## Gap summary

**No outstanding gaps.** Every menu path on every in-scope command is either
COVERED by the test suite or SKIP-by-design with a documented rationale.
Suite tally after PG-support wave 4: **139 PASS / 5 SKIP / 0 FAIL / 0 GAP**.

The skips:
- `iwho.timer` — polling blocks indefinitely.
- `version.update_dryrun` — would trigger real GitHub self-update.
- `runcreate.bg` — `-bg` is a wrapper concept, not a source-level flag.
- `runcreate.platform_lines_postgres` — `#NT`/`#UNIX` create-file prefixes are OS
  dispatch lines, not DB-platform lines; there is no Postgres-specific create-file
  directive to mirror.
- `bcp_data.out` / `bcp_data.in` — need a real SBN table on the test target
  (Atlas/SRM_LOCAL has no CSS tables), and `in` would truncate it. Every
  `bcp_data` validation surface, the POSTGRES platform path,
  and table resolution are covered offline; the BCP round-trip itself is
  manual only.

The five SKIP-AGENT rows (`--edit-*` flags across the three setup-compile
commands plus set_options menu items 2 and 4..N) are not gaps either — they
are documented out-of-scope for the agent contract (agent writes files
directly).
