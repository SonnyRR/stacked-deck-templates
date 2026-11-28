# Stacked Deck authoring conventions

Canonical values and recipes for creating or extending a template in
`StackedDeck.Project.Templates`. Read this before writing `template.json` or its supporting
files. These values override generic `dotnet new` examples when they conflict.

## Layout

- Each template lives directly under `content/StackedDeck.<Name>/` with its `.template.config/`
  inside that directory. Solution-style templates use `src/`, `test/`, and `build/` inside it;
  do not add an extra `templates/` nesting level.
- One root pack project (`StackedDeck.Project.Templates.csproj`) packs every template.
- Each template directory has an author-facing `README.md` that is excluded from generated
  output. The generated README comes from `README-template.md` via `sources[].rename`.
- The Web API template also ships `AGENTS.md` and `.claude/skills/` in its content. Preserve
  them, and add `.opencode/skills/` equivalents when introducing OpenCode skills for consumers.

## `template.json` metadata

| Field | Convention |
| ------- | ------------ |
| `author` | `Vasil Kotsev` (a person, not an organization) |
| `identity` | `StackedDeck.<Name>`, e.g. `StackedDeck.WebAPI`, `StackedDeck.CLI`, `StackedDeck.Persistence`, `StackedDeck.Editorconfig` |
| `groupIdentity` | Same value as `identity` |
| `precedence` | Assigned from 1337 upward: Web API 1337, CLI/Persistence 1338, Editorconfig 1339. Pick a free value for new templates. |
| `shortName` | `sd-<kebab-case>`, e.g. `sd-webapi`, `sd-cli`, `sd-persistence`, `sd-editorconfig` |
| `defaultName` | PascalCase (`StackedDeckWebApi`, `StackedDeckCli`, `StackedDeckPersistence`); item templates use `.editorconfig` |
| `sourceName` | `<Project>.Template` for project/solution templates (dropped on generation); omitted for item templates |
| `classifications` | Domain tags plus `Stacked Deck` as the last entry |
| `tags` | `language: "C#"`, `type: "project"`, `"solution"`, or `"item"` |
| `description` | One concise sentence stating what is generated |

## Host configuration files (`.template.config/`)

- `dotnetcli.host.json` maps every user-facing parameter to CLI flags: `symbolInfo` is an object
  keyed by symbol ID with `longName` and `shortName`. Use an empty string for long-only flags.
  `SkipRestore` is always exposed as `--no-restore`. Item templates with no parameters omit
  this file.
- `ide.host.json` is always present: `$schema: "http://json.schemastore.org/vs-2017.3.host"`,
  `order` (15–17), `icon: "sd-logo-7.png"`, `supportsDocker: false` when applicable, and a
  `symbolInfo` array of `{ id, name: { text }, description: { text }, isVisible: true }`.
  Item templates use an empty `symbolInfo` array.
- Every `ide.host.json` id must exist in `template.json`, and every parameter users should set
  from the CLI must appear in `dotnetcli.host.json`.

## Symbols

- Parameters carry `description` and `defaultValue`; truly mandatory ones use `isRequired: true`.
- Choice parameters use an array of `{ "choice", "description" }` objects with
  `enableQuotelessLiterals: true`.
- Generated symbols follow fixed recipes: `constant` for `templateVersion`/`templateUrl`,
  `now` (`format: "yyyy"`) with `replaces` set to a literal year for copyright,
  `port` (`low`/`high`/`fallback`) plus `coalesce` (`sourceVariableName`/`fallbackVariableName`)
  for optional ports.
- Computed flags are named `UseX` / `DontUseX` with expressions such as
  `ApiStyle == "MinimalAPI"` or `(UseTemporal && UseMssqlProvider)`.
- Replacement tokens are `sd-<domain>-*` for template-specific values (`sd-api-title`,
  `sd-api-route-prefix`, `sd-api-http-port`, `sd-api-https-port`, `sd-web-api-image`) and
  generic `templateAuthor` / `templateVersion` / `templateUrl` for boilerplate. Do not reuse
  Web API's `sd-api-*` tokens in another template.

## `sources`

- `source: "./"`, `target: "./"`.
- Shared exclude list: `.git/**/*`, `.azure/**/*`, `.template.config/**/*`, `**/*.user`,
  `**/*.lock.json`, `*.nuspec`, `.vs/**/*`, `**/publish/**/*`, `**/.DS_Store`, `.idea/**/*`,
  `logs/**/*`, plus `README.md` for project templates.
- Renames: `README-template.md` → `README.md`, and Web API renames
  `infra/local/prometheus-override.yml` → `infra/local/prometheus.yml`.
- Two modifier patterns are in use: exclude optional files globally and `include` them back
  under a `condition` (Persistence), or `exclude` a file set under a condition (Web API).
  Bare `UseX` / `!UseX` conditions are valid in `sources[].modifiers`.

## Conditional content syntax

| File type | Syntax |
| ----------- | -------- |
| `.cs` | bare `#if (UseAuditNet)` / `#else` / `#endif` |
| `.csproj`, MSBuild | XML comments `<!--#if (UseMssqlProvider)-->` … `<!--#endif-->`; bare `#if` is invalid XML |
| Markdown | `<!--#if(UseGitHubActions)-->` … `<!--#endif-->` (spaced and unspaced forms both occur) |
| YAML | `#if(UsePrometheusScrape)` / `#endif` |

Keep directive spacing consistent within a file.

## Post-actions

- Every action has a stable `id`, a parenthesized `condition`, `description`,
  `manualInstructions[]`, and `continueOnError: true`.
- Restore uses action ID `210D431B-A78B-4D2F-B762-4ED3E3EA9025`, condition `(!SkipRestore)`,
  and `args.files` with the **source-template** path (e.g. `./StackedDeck.CLI.Template.csproj`
  or `./StackedDeck.WebAPI.Template.slnx`).
- Run-script action ID `3A7C4B45-1F5D-4A30-959A-51B88E82B5D2` is used only for `git init`,
  `dotnet format`, and `git commit` — never for restore.
- `CB9A6CF3-4F5C-4860-B9D2-03A574959774` sets `+x` on `build.sh` on non-Windows hosts;
  `AC1156F7-BB77-4DB8-B28F-24EEBCCA1E5C` runs the initial git commit;
  `B8E4C9A1-2F3D-4E5A-9B6C-7D8E9F0A1B2C` is a description-only advisory warning.

## Packaging (root `StackedDeck.Project.Templates.csproj`)

- `PackageType=Template`, `TargetFramework=net10.0`, `IncludeContentInPack=true`,
  `IncludeBuildOutput=false`, `ContentTargetFolders=content`, `NoWarn=$(NoWarn);NU5128`,
  `NoDefaultExcludes=true`, `LocalizeTemplates=false`.
- `Microsoft.TemplateEngine.Tasks` (`Version=7.0.120`, `PrivateAssets=all`,
  `IsImplicitlyDefined=true`); `Compile Remove="**\*"`; content glob excludes `bin`, `obj`,
  `packages`, `pkg`, `.vs`, `.DS_Store`, `publish`, `.fallout/temp`, `.git`, `node_modules`.
- Icon, license, and `PKG_README.md` are packed explicitly as `assets/sd-logo-7.png`,
  `LICENSE`, and `README.md`.
- Keep root `PackageVersion` in sync with the Web API `TemplateVersion` constant (both `1.1.5`).

## Preserve what is already there

When editing an existing template, keep its established identity, shortName, sourceName,
tokens, post-action IDs, and conditional syntax unless the user asks to change them. An
inconsistency introduced by following generic advice is worse than the existing convention.
