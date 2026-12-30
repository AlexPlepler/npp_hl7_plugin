# NppHl7 — HL7 v2 helper for Notepad++

[![Build](https://github.com/AlexPlepler/npp_hl7_plugin/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/AlexPlepler/npp_hl7_plugin/actions/workflows/build.yml)

A Notepad++ (64-bit) plugin for reading HL7 v2 messages.

- **Status bar:** move the caret and the status bar shows where you are and what it means, e.g. `PID-5.1  Patient Name – Family Name`. Repetitions show as `PID-3[2].1`, subcomponents as `OBX-5.1.2`.
- **Message tree** (*Plugins › NppHl7 › Show message tree*): a docked panel listing messages › segments › fields › repetitions › components, with names and values. Click a node to select that text.
- **Format message** (*Plugins › NppHl7 › Format message*): puts each segment on its own line, using the file's line-ending style. Works on the selection, or the whole file if nothing is selected. One Ctrl+Z undoes it.

Separators are read from each message's MSH segment, so custom delimiters work. Names come from a bundled HL7 **2.5** dictionary covering MSH, EVN, PID, PD1, NK1, PV1, PV2, OBR, OBX, ORC, AL1, DG1, IN1 and NTE.

The plugin never changes your file, except when you run *Format message*.

## Build

Needs the .NET 8 SDK (for the tests) and Visual Studio 2022 Build Tools with the ".NET desktop development" workload (for the plugin).

Run the tests:

```powershell
dotnet test NppHl7.sln
```

Build the plugin DLL:

```powershell
& "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe" src\NppHl7\NppHl7.csproj -restore -p:Configuration=Release -p:Platform=x64
```

The output is `src\NppHl7\bin\Release-x64\NppHl7.dll`.

GitHub Actions runs the tests and builds the DLL on every push (`.github/workflows/build.yml`). The built DLL is attached to each run as the `NppHl7-x64` artifact.

To publish a release, push a tag, e.g. `git tag v0.1.0` then `git push origin v0.1.0`. The workflow builds it and creates a GitHub release named after the tag, with `NppHl7.dll` attached. The DLL's version comes from the tag (`v0.2.0` gives 0.2.0); tags must look like `v1.2.3`, or the build fails. Local and branch builds use 0.1.0 unless you pass `-p:PluginVersion=1.2.3` to MSBuild.

Release descriptions come from the [Release notes](#release-notes) below: add a `### vX.Y.Z` section before pushing the tag, and it becomes that release's description (without one, GitHub generates notes from the commits). Editing a section later and pushing to `main` updates the published release too.

## Install

1. Close Notepad++.
2. Copy `NppHl7.dll` to `C:\Program Files\Notepad++\plugins\NppHl7\NppHl7.dll`. This needs administrator rights.
3. Start Notepad++. The plugin appears under *Plugins › NppHl7*.

## Project layout

| Path | What it is |
|---|---|
| `src/Hl7.Core` | All HL7 logic: separators, parser, caret → path, dictionary, tree labels, formatter. No Notepad++ code; unit-tested. |
| `src/Hl7.Core/Data/hl7-v25.tsv` | Field and component names. |
| `src/NppHl7` | The Notepad++ plugin. `Hl7.Core` sources are compiled into it, so it ships as one DLL. `PluginInfrastructure/` comes from [NppCSharpPluginPack](https://github.com/molsonkiko/NppCSharpPluginPack) (Apache-2.0). |
| `tests/Hl7.Core.Tests` | xUnit tests. |
| `samples/` | Sample messages for trying the plugin. |

## Adding names to the dictionary

`hl7-v25.tsv` is tab-separated. Lines starting with `#` are comments.

```
SEG	ZPI	Custom Patient Info
FLD	ZPI-1	ST	Favourite Colour
CMP	XPN.1	Family Name
```

`FLD` rows give the field's data type; component names are looked up through that type (`CMP` rows). Rebuild the plugin after editing.

## Release notes

### v0.1.1 (2026-12-30)

- The DLL's file version now matches the release tag (this release reports 0.1.1; v0.1.0's DLL reported 0.1.0 by coincidence).
- Release builds check the DLL version before publishing, and fail on tags that aren't `v` followed by 2–4 numbers.
- No changes to how the plugin behaves in Notepad++.

### v0.1.0 (2026-12-30)

First release.

- **Status bar:** shows the HL7 path and HL7 2.5 field name at the caret, e.g. `PID-5.1  Patient Name – Family Name`, including repetitions (`PID-3[2].1`) and subcomponents (`OBX-5.1.2`). Leaves the status bar alone on non-HL7 lines.
- **Message tree:** docked panel of messages › segments › fields › repetitions › components; click a node to select its text. Children load on expand, open nodes are kept across refreshes, it refreshes while typing only for files up to 1 MB, and it isn't built for files over 5 MB.
- **Format message:** one segment per line in the file's line-ending style, for the selection or the whole file, undone with one Ctrl+Z.
- Separators are read from each message's MSH, so custom delimiters and files with several messages work. Accented text in UTF-8 and ANSI files lands on the right field.
- Dictionary: HL7 2.5 names for MSH, EVN, PID, PD1, NK1, PV1, PV2, OBR, OBX, ORC, AL1, DG1, IN1, NTE and common data types. Written from knowledge of the standard, not copied from it; spot-check against your copy.

Known limitations: cursor moves are slow on lines several MB long; the status bar isn't refreshed after a Delete that doesn't move the cursor; Format gives no feedback when there's nothing to change; a prose line starting with "MSH" is treated as a message header.
