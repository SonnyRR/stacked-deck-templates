# Stacked Deck validation conventions

Validation-specific policy for this repo. The canonical generation values live in the
authoring skill's reference; do not duplicate them here. Treat the four `.template.config/`
directories under `content/` and the root `StackedDeck.Project.Templates.csproj` as the live
source of truth — read the actual files when an exact value matters, since templates evolve.

## Severity policy

- Schema problems (missing required fields, invalid datatype or default, subcommand shortName
  conflicts, malformed post-action conditions) keep the ERROR/WARNING severities in `SKILL.md`.
- Deviations from this repo's conventions are WARNING or SUGGESTION, never ERROR, and do not by
  themselves block publishing.
- Do not report a fact you have not verified against the installed SDK or the repo files. Say
  "not verified" rather than guessing a parameter name, choice, or runtime failure.

## How to check repo conventions

- Compare `identity`, `groupIdentity`, `author`, `shortName`, `defaultName`, `sourceName`,
  `classifications`, `tags`, and `precedence` with the sibling templates in `content/`. Report
  the observed value and a concrete fix, not just "does not match convention".
- Item templates are allowed to omit `sourceName` and `dotnetcli.host.json`, and to have an
  empty `ide.host.json` `symbolInfo` array. Do not flag those.
- Check host files as a pair: every `ide.host.json` id must exist in `template.json`, and every
  user-facing parameter should have a CLI alias in `dotnetcli.host.json`. `SkipRestore` maps to
  `--no-restore`.
- Check post-actions for a stable `id`, parenthesized `condition`, `manualInstructions`, and
  `continueOnError: true`. Restore must use `args.files` with a source-template path; run-script
  fields belong only on `format` and git actions.

## False positives to avoid

| Pattern | Why it is valid here |
| --------- | ---------------------- |
| Bare `UseX` / `!UseX` in `sources[].modifiers` | Parentheses are optional in modifier conditions in these templates |
| `executable` / `args` on `format` and git post-actions | Run-script actions are intentional; only restore must avoid them |
| A post-action with `description` + `manualInstructions` but no `args` | Description-only advisory warning |
| `choices` as an array of `{ choice, description }` | Valid template-engine form used throughout this repo |
| CLI's `sd-api-title` token | Known legacy drift — report as SUGGESTION, not ERROR |
| Missing `sourceName` / `dotnetcli.host.json` on `StackedDeck.Editorconfig` | Item template with no parameters |

## Actionable fix examples

| Finding | Fix |
| --------- | ----- |
| `identity: MyOrg.WebApi` | Set `identity: "StackedDeck.WebApi"` and `groupIdentity` to the same value |
| `shortName: webapi` | Rename to `sd-webapi` and update `dotnetcli.host.json` aliases |
| No `ide.host.json` | Add `$schema: http://json.schemastore.org/vs-2017.3.host`, `order` 15–17, `icon: sd-logo-7.png`, and `symbolInfo` ids matching `template.json` |
| `SkipRestore` mapped to `--skip-restore` | Change `longName` to `no-restore` |
| Restore action missing `id` / `condition` / `manualInstructions` | Add a stable `id`, `condition: "(!SkipRestore)"`, `manualInstructions: [{ "text": "Run 'dotnet restore'" }]`, and `continueOnError: true` |
| Bare condition on a post-action | Wrap it: `(UseX)`; compound expressions use `(A == "x") && (B != "y")` |

## Drift checks (where to look)

- Root `StackedDeck.Project.Templates.csproj` `PackageVersion` vs the Web API
  `TemplateVersion` symbol's `parameters.value` (both `1.1.5` today).
- `CopyrightYear.replaces` tokens vs the root csproj copyright year (currently `2026`; Web API
  still replaces `2025`) — report as SUGGESTION.
- Unreplaced tokens in generated content: `sd-*`, `templateVersion`, `templateUrl`,
  `templateAuthor`, and literal older years. Confirm `README-template.md` → `README.md` rename
  is configured before reporting a stale README token.
- Validation is read-only: report the fix, do not rewrite files unless the user asked.
