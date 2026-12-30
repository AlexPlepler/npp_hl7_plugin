# NppHl7 — HL7 v2 helper for Notepad++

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
