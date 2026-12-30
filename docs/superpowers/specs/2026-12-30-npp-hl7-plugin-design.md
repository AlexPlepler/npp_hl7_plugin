# Notepad++ HL7 v2 plugin — design

Date: 2026-12-30 · Status: approved

## Intent
Make HL7 v2 messages easy to read in Notepad++. No maintained plugin exists; a UDL only colours text. The user wants to know *where they are* in a message and *what a field means* without counting pipes.

## Goals
1. **Status bar position** — as the caret moves, show the HL7 path and field name, e.g. `PID-5.1  Patient Name – Family Name`. Covers segment, field, repetition (`PID-3[2]`), component and subcomponent.
2. **Message tree panel** — dockable panel: segments → numbered fields (value + name) → components. Clicking a node selects that text in the editor. Refreshes on demand and when the active document changes.
3. **Format message** — menu command that puts each segment on its own line (normalises `\r`, `\n`, `\r\n` to the document's EOL).
4. Delimiters are read from MSH-1/MSH-2, so non-standard separators work.
5. Field names come from a bundled HL7 **2.5** dictionary (segments + fields; components for common data types).

## Non-goals
- Validation against message profiles, conformance checking.
- Sending/receiving messages (MLLP), de-identification, FHIR.
- Multiple HL7 versions (2.5 only for now; dictionary format allows adding more later).

## Anti-goals
- The plugin must never change the document except via the explicit "Format message" command.
- Must not make typing sluggish in large files: caret-position work is limited to the current segment line.

## Constraints
- Notepad++ 8.9.9.1, 64-bit, at `C:\Program Files\Notepad++` → plugin must be an x64 DLL.
- C#, built on **NppCSharpPluginPack** (molsonkiko, .NET Framework 4.8, exports via its DllExport build step).
- Toolchain is not installed yet: needs Visual Studio 2022 (Community or Build Tools) with the ".NET desktop development" workload (includes .NET Framework 4.8 targeting pack and MSBuild).

## Approaches considered
| Approach | Trade-off | Verdict |
|---|---|---|
| C# via NppCSharpPluginPack | Easy WinForms docking panel, mature template; needs VS + .NET Framework 4.8 | **Chosen** (user picked C#) |
| C++ via official plugin template | Native, no runtime; much more UI code for the tree panel | Rejected |
| PythonScript plugin script | Fastest to write; no real docked tree UI, depends on another plugin | Rejected |

## Architecture
- **Hl7.Core** (plain C# class library, no Notepad++ dependency, unit-tested):
  - `Delimiters` — parse from MSH.
  - `Hl7Parser` — text → `Message` → `Segment` → `Field` (repetitions) → `Component` → `Subcomponent`, each with start/end offsets into the original text.
  - `PositionLocator` — (segment line text, caret column) → `Hl7Path`. Note MSH numbering: MSH-1 is the field separator itself, MSH-2 the encoding chars.
  - `Hl7Dictionary` — loads embedded JSON (HL7 2.5) → names for `SEG-n` and `SEG-n.m`.
  - `MessageFormatter` — segment splitting.
- **Plugin** (NppCSharpPluginPack project): menu commands, caret-move hook (`SCN_UPDATEUI`) → status bar, docking `TreeForm`, buffer-activated hook → refresh tree.
- **Tests**: xUnit/NUnit project against Hl7.Core.

## Left to the builder
- Exact JSON schema of the dictionary and how it's generated (a hand-curated subset of the common segments — MSH, EVN, PID, PD1, NK1, PV1, PV2, OBR, OBX, ORC, AL1, DG1, IN1, NTE — is acceptable for v1).
- Which status bar section to use (`STATUSBAR_DOC_TYPE` is the usual choice).
- Tree refresh debounce interval.
