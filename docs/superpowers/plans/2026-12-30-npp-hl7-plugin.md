# NppHl7 (Notepad++ HL7 v2 plugin) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Notepad++ x64 plugin that shows the HL7 path + field name of the caret in the status bar, a dockable message tree, and a "Format message" command.

**Architecture:** All HL7 logic lives in `Hl7.Core` — plain C#, no Notepad++ dependency, unit-tested with xUnit via `dotnet test`. The plugin (`NppHl7`, built from the NppCSharpPluginPack template) compiles the Core source files in directly (linked `<Compile>` items), so only one DLL ships — .NET Framework would not find a separate `Hl7.Core.dll` in the plugin folder.

**Tech Stack:** C# 7.3, .NET Framework 4.8 (plugin), netstandard2.0 (Core), xUnit + net8.0 (tests), NppCSharpPluginPack (https://github.com/molsonkiko/NppCSharpPluginPack), WinForms.

**Spec:** `docs/superpowers/specs/2026-12-30-npp-hl7-plugin-design.md`

## Global Constraints

- Notepad++ 8.9.9.1 x64 at `C:\Program Files\Notepad++` → build Platform `x64`; install to `C:\Program Files\Notepad++\plugins\NppHl7\NppHl7.dll`.
- HL7 dictionary version: **2.5**. Segments in v1 dictionary: MSH, EVN, PID, PD1, NK1, PV1, PV2, OBR, OBX, ORC, AL1, DG1, IN1, NTE.
- Core code must compile as **C# 7.3** (`<LangVersion>7.3</LangVersion>`): no records, no `init`, no switch expressions, no nullable annotations — the plugin template compiles it under net48.
- Core has **no NuGet dependencies** (no JSON library; the dictionary is a TSV embedded resource).
- The plugin never modifies the document except in the "Format message" command.
- Caret-move work touches only the current line plus a bounded backward scan for MSH (max 5000 lines).
- Status-bar section: `STATUSBAR_DOC_TYPE` (0). Text format: `{path}  {description}` (two spaces), e.g. `PID-5.1  Patient Name – Family Name` (en dash U+2013).
- Commits end with: `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`

## Review Focus

1. **Non-ASCII text** (e.g. `MÜLLER^JOSÉ`) in a UTF-8 document: Scintilla positions are bytes, Core columns are chars — caret lookup and tree-click selection must still land on the right field. → Task 2 `ByteOffsets` tests.
2. **File with several messages** (log dumps): each MSH starts a new message; status bar uses the delimiters of the *nearest preceding* MSH. → Task 2 parser test, Task 5 manual check.
3. **Non-HL7 files** (code, plain text): status bar must not show a bogus path and must restore the language name when leaving HL7 lines. → Task 1 `Locate` returns null test, Task 5 manual check.
4. **Custom delimiters** (e.g. `MSH#$*!@`) and truncated encoding chars (`MSH|^~\|`). → Task 1 delimiter tests.
5. **Caret on a separator / at line end / MSH-1 and MSH-2**: MSH-2 must not be split into components. → Task 1 locate tests.

## File Structure

```
NppHl7.sln
src/Hl7.Core/Hl7.Core.csproj            netstandard2.0, LangVersion 7.3
src/Hl7.Core/Delimiters.cs              separators from MSH
src/Hl7.Core/Hl7Path.cs                 path value + ToString
src/Hl7.Core/PositionLocator.cs         (line, column) → Hl7Path
src/Hl7.Core/Hl7Model.cs                Hl7Message/Segment/Field/Repetition/Component
src/Hl7.Core/Hl7Parser.cs               text → messages with columns
src/Hl7.Core/ByteOffsets.cs             char column ↔ byte column
src/Hl7.Core/Hl7Dictionary.cs           names lookup
src/Hl7.Core/Data/hl7-v25.tsv           embedded dictionary
src/Hl7.Core/MessageFormatter.cs        one segment per line
tests/Hl7.Core.Tests/*.cs               xUnit, net8.0
src/NppHl7/...                          renamed NppCSharpPluginPack project
src/NppHl7/Hl7/StatusBarUpdater.cs      caret → status bar
src/NppHl7/Hl7/TreeForm.cs (+Designer)  docked tree panel
src/NppHl7/Hl7/EditorText.cs            Scintilla line/byte helpers
```

Shared test fixture (put in `tests/Hl7.Core.Tests/Samples.cs` as `public const string`s):

```
AdtA01 =
"MSH|^~\\&|SENDAPP|SENDFAC|RECVAPP|RECVFAC|20261230120000||ADT^A01^ADT_A01|MSG00001|P|2.5\r" +
"PID|1||12345^^^HOSP^MR~67890^^^STATE^SS||DOE^JOHN^Q||19800101|M\r"
PidLine = "PID|1||12345^^^HOSP^MR~67890^^^STATE^SS||DOE^JOHN^Q||19800101|M"
MshLine = "MSH|^~\\&|SENDAPP|SENDFAC|RECVAPP|RECVFAC|20261230120000||ADT^A01^ADT_A01|MSG00001|P|2.5"
```

Column reference for `PidLine`: field 3 = cols 7–38 (`~` at 22), field 5 starts at 41 (`^` at 44).

---

### Task 0: Toolchain and repo skeleton

**Files:** Create `NppHl7.sln`, `src/Hl7.Core/Hl7.Core.csproj`, `tests/Hl7.Core.Tests/Hl7.Core.Tests.csproj`, `.gitignore`

- [ ] **Step 1:** Install Visual Studio 2022 Community (or Build Tools) with workload **".NET desktop development"**. Verify in a new terminal: `dotnet --list-sdks` shows an 8.x SDK, and `Test-Path "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"` is `True`.
- [ ] **Step 2:** `git init`; `dotnet new gitignore`; `dotnet new sln -n NppHl7`; `dotnet new classlib -o src/Hl7.Core -f netstandard2.0`; `dotnet new xunit -o tests/Hl7.Core.Tests -f net8.0`; add both to the sln; test project references Core. Set `<LangVersion>7.3</LangVersion>` and `<Nullable>disable</Nullable>` in Core; delete `Class1.cs`.
- [ ] **Step 3:** Add `Samples.cs` (above). Run `dotnet test` → Expected: build succeeds, default test passes.
- [ ] **Step 4:** Commit `chore: solution skeleton`.

### Task 1: Delimiters, Hl7Path, PositionLocator

**Files:** Create `src/Hl7.Core/Delimiters.cs`, `Hl7Path.cs`, `PositionLocator.cs`; Test `tests/Hl7.Core.Tests/PositionLocatorTests.cs`, `DelimitersTests.cs`

**Interfaces — Produces:**
- `sealed class Delimiters { char Field, Component, Repetition, Escape, Subcomponent; static Delimiters Default /* | ^ ~ \ & */; static bool TryParse(string mshLine, out Delimiters d); }` — `TryParse` false unless line starts with `MSH` and has ≥4 chars; encoding chars are read from index 4 up to the next field separator; missing ones fall back to Default.
- `sealed class Hl7Path { string Segment; int Field; int Repetition; int Component; int Subcomponent; override string ToString(); }` — 0 means "level not shown". ToString: `Segment` if Field==0, else `SEG-F` + (`[R]` if R>0) + (`.C` if C>0) + (`.S` if S>0).
- `static class PositionLocator { static Hl7Path Locate(string line, int column, Delimiters d); static bool IsSegmentLine(string line, Delimiters d); }` — `IsSegmentLine`: `^[A-Z][A-Z0-9]{2}` followed by `d.Field` (or exactly 3 chars). `Locate` returns null for non-segment lines. Field = count of field separators in `line[0..column)`; for MSH add 1, and column 3 in MSH ⇒ MSH-1. Repetition/Component/Subcomponent are counted the same way within the field (and repetition/component) text before the caret, +1, and are set only if that field/repetition/component contains the respective separator; otherwise 0. MSH-1 and MSH-2 always have R=C=S=0. Column is clamped to `[0, line.Length]`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Theory]
[InlineData(Samples.PidLine, 0,  "PID")]
[InlineData(Samples.PidLine, 3,  "PID")]       // caret before first '|'
[InlineData(Samples.PidLine, 4,  "PID-1")]
[InlineData(Samples.PidLine, 7,  "PID-3[1].1")]
[InlineData(Samples.PidLine, 25, "PID-3[2].1")]
[InlineData(Samples.PidLine, 41, "PID-5.1")]
[InlineData(Samples.PidLine, 45, "PID-5.2")]
[InlineData(Samples.PidLine, 999,"PID-8")]     // clamped to end
[InlineData(Samples.MshLine, 3,  "MSH-1")]
[InlineData(Samples.MshLine, 5,  "MSH-2")]     // inside ^~\& — not split
[InlineData(Samples.MshLine, 10, "MSH-3")]
public void Locate_returns_path(string line, int col, string expected) =>
    Assert.Equal(expected, PositionLocator.Locate(line, col, Delimiters.Default).ToString());

[Fact] public void Locate_subcomponent() =>
    Assert.Equal("OBX-5.1.2", PositionLocator.Locate("OBX|1|CE|X|1|A&B^C", 16, Delimiters.Default).ToString());

[Theory]
[InlineData("public static void Main()")]
[InlineData("")]
[InlineData("pid|1")]
public void Locate_non_segment_is_null(string line) =>
    Assert.Null(PositionLocator.Locate(line, 2, Delimiters.Default));

[Fact] public void TryParse_custom() {
    Assert.True(Delimiters.TryParse("MSH#$*!@#APP", out var d));
    Assert.Equal('#', d.Field); Assert.Equal('$', d.Component); Assert.Equal('*', d.Repetition);
    Assert.Equal('!', d.Escape); Assert.Equal('@', d.Subcomponent);
    Assert.Equal("MSH-3", PositionLocator.Locate("MSH#$*!@#APP", 10, d).ToString());
}
[Fact] public void TryParse_truncated_falls_back() {
    Assert.True(Delimiters.TryParse("MSH|^~\\|APP", out var d));
    Assert.Equal('\\', d.Escape); Assert.Equal('&', d.Subcomponent);
}
[Fact] public void TryParse_not_msh() => Assert.False(Delimiters.TryParse("PID|1", out _));
```

- [ ] **Step 2:** `dotnet test --filter "PositionLocatorTests|DelimitersTests"` → FAIL (types missing).
- [ ] **Step 3:** Implement the three types per Interfaces.
- [ ] **Step 4:** Same command → PASS.
- [ ] **Step 5:** Commit `feat(core): caret position to HL7 path`.

### Task 2: Parser model and byte offsets

**Files:** Create `src/Hl7.Core/Hl7Model.cs`, `Hl7Parser.cs`, `ByteOffsets.cs`; Test `Hl7ParserTests.cs`, `ByteOffsetsTests.cs`

**Interfaces — Produces** (all columns are char indices within the line, end exclusive; `Line` is 0-based document line):
- `Hl7Message { IReadOnlyList<Hl7Segment> Segments; Delimiters Delimiters; }`
- `Hl7Segment { string Name; int Line; IReadOnlyList<Hl7Field> Fields; }` — `Fields[0]` is field 1 (MSH: `Fields[0]` is MSH-1 at col 3–4, `Fields[1]` MSH-2 with no components).
- `Hl7Field { int Number; int StartColumn; int EndColumn; string Value; IReadOnlyList<Hl7Repetition> Repetitions; }`
- `Hl7Repetition { int Index; int StartColumn; int EndColumn; string Value; IReadOnlyList<Hl7Component> Components; }`
- `Hl7Component { int Index; int StartColumn; int EndColumn; string Value; }`
- `static class Hl7Parser { static IReadOnlyList<Hl7Message> Parse(string text); }` — lines split on `\r\n|\r|\n`; a line starting `MSH` opens a new message (delimiters from it); other lines are segments of the current message if `IsSegmentLine`; lines before the first MSH and non-segment lines are skipped.
- `static class ByteOffsets { static int ToByteColumn(string line, int charColumn, Encoding enc); static int ToCharColumn(string line, int byteColumn, Encoding enc); }`

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void Parse_adt() {
    var m = Hl7Parser.Parse(Samples.AdtA01).Single();
    Assert.Equal(new[] { "MSH", "PID" }, m.Segments.Select(s => s.Name));
    var pid3 = m.Segments[1].Fields[2];
    Assert.Equal(3, pid3.Number); Assert.Equal(7, pid3.StartColumn); Assert.Equal(39, pid3.EndColumn);
    Assert.Equal(2, pid3.Repetitions.Count);
    Assert.Equal("67890", pid3.Repetitions[1].Components[0].Value);
    Assert.Equal(23, pid3.Repetitions[1].StartColumn);
    var msh2 = m.Segments[0].Fields[1];
    Assert.Equal(2, msh2.Number); Assert.Equal("^~\\&", msh2.Value);
    Assert.Single(msh2.Repetitions); Assert.Single(msh2.Repetitions[0].Components);
    Assert.Equal(1, m.Segments[1].Line);
}
[Fact] public void Parse_two_messages_mixed_eols_and_noise() {
    var text = "log line\n" + Samples.MshLine + "\r\nPID|1\n\n" + Samples.MshLine.Replace("MSG00001","MSG2") + "\rEVN|A01";
    var ms = Hl7Parser.Parse(text);
    Assert.Equal(2, ms.Count);
    Assert.Equal("EVN", ms[1].Segments[1].Name); Assert.Equal(5, ms[1].Segments[1].Line);
}
[Fact] public void Parse_empty() => Assert.Empty(Hl7Parser.Parse(""));

[Fact] public void ByteOffsets_utf8_roundtrip() {
    var line = "PID|1||1||MÜLLER^JOSÉ";
    Assert.Equal(18, ByteOffsets.ToByteColumn(line, 17, Encoding.UTF8)); // 'J' (char 17) after one 2-byte Ü
    Assert.Equal(17, ByteOffsets.ToCharColumn(line, 18, Encoding.UTF8));
    Assert.Equal(17, ByteOffsets.ToByteColumn(line, 17, Encoding.GetEncoding(28591)));
}
```

- [ ] **Step 2:** `dotnet test` → new tests FAIL.
- [ ] **Step 3:** Implement per Interfaces. `ToCharColumn` returns the largest char column whose byte column ≤ the given byte column.
- [ ] **Step 4:** `dotnet test` → PASS.
- [ ] **Step 5:** Commit `feat(core): HL7 parser and byte offsets`.

### Task 3: Dictionary (HL7 2.5)

**Files:** Create `src/Hl7.Core/Hl7Dictionary.cs`, `src/Hl7.Core/Data/hl7-v25.tsv` (EmbeddedResource, LogicalName `Hl7.Core.Data.hl7-v25.tsv`); Test `Hl7DictionaryTests.cs`

**TSV format** (tab-separated, `#` comments):
```
SEG	PID	Patient Identification
FLD	PID-5	XPN	Patient Name
CMP	XPN.1	Family Name
```
Fill SEG/FLD rows for every field of the 14 segments in Global Constraints (from the HL7 2.5 standard, Chapter 2/3/4/6/7), and CMP rows for data types CX, XPN, XAD, XTN, CE, CWE, HD, EI, PL, XCN, MSG, PT, VID.

**Interfaces — Produces:**
- `sealed class Hl7Dictionary { static Hl7Dictionary LoadV25(); static Hl7Dictionary Parse(TextReader r); string SegmentName(string seg); string FieldName(string seg, int field); string DataType(string seg, int field); string ComponentName(string dataType, int comp); string Describe(Hl7Path p); }` — unknown → null. `Describe`: Field 0 → segment name; else field name, plus ` – ` + component name when C>0 and known; null if field unknown.

- [ ] **Step 1: Write the failing tests**

```csharp
static readonly Hl7Dictionary D = Hl7Dictionary.LoadV25();
[Fact] public void Field_and_component() =>
    Assert.Equal("Patient Name – Family Name",
        D.Describe(PositionLocator.Locate(Samples.PidLine, 41, Delimiters.Default)));
[Fact] public void Segment_only() => Assert.Equal("Patient Identification", D.SegmentName("PID"));
[Fact] public void Msh9() => Assert.Equal("Message Type", D.FieldName("MSH", 9));
[Fact] public void Unknown_is_null() { Assert.Null(D.FieldName("ZZZ", 1)); Assert.Null(D.FieldName("PID", 999)); }
[Theory]
[InlineData("MSH")][InlineData("EVN")][InlineData("PID")][InlineData("PD1")][InlineData("NK1")]
[InlineData("PV1")][InlineData("PV2")][InlineData("OBR")][InlineData("OBX")][InlineData("ORC")]
[InlineData("AL1")][InlineData("DG1")][InlineData("IN1")][InlineData("NTE")]
public void Has_segment_and_field1(string seg) { Assert.NotNull(D.SegmentName(seg)); Assert.NotNull(D.FieldName(seg, 1)); }
```

- [ ] **Step 2:** `dotnet test` → FAIL. **Step 3:** implement + data. **Step 4:** PASS. **Step 5:** Commit `feat(core): HL7 2.5 dictionary`.

### Task 4: MessageFormatter

**Files:** Create `src/Hl7.Core/MessageFormatter.cs`; Test `MessageFormatterTests.cs`

**Interfaces — Produces:** `static class MessageFormatter { static string SplitSegments(string text, string eol); }` — replaces every `\r\n`, `\r`, `\n` with `eol`; nothing else changes.

- [ ] **Step 1: Tests**

```csharp
[Fact] public void Cr_to_crlf() => Assert.Equal("MSH|x\r\nPID|1\r\n", MessageFormatter.SplitSegments("MSH|x\rPID|1\r", "\r\n"));
[Fact] public void Idempotent() { var once = MessageFormatter.SplitSegments(Samples.AdtA01, "\n");
    Assert.Equal(once, MessageFormatter.SplitSegments(once, "\n")); }
[Fact] public void Mixed() => Assert.Equal("a\nb\nc", MessageFormatter.SplitSegments("a\r\nb\rc", "\n"));
```

- [ ] **Steps 2–5:** fail → implement → pass → commit `feat(core): segment formatter`.

### Task 5: Plugin scaffold + status bar

**Files:** Clone template into `src/NppHl7` (rename per the template README: project, assembly, `PluginName = "NppHl7"`); Create `src/NppHl7/Hl7/EditorText.cs`, `src/NppHl7/Hl7/StatusBarUpdater.cs`; Modify the template's `Main.cs`, `NppHl7.csproj`

**Interfaces:**
- Consumes: `Delimiters`, `PositionLocator`, `Hl7Dictionary`, `ByteOffsets` (Tasks 1–3).
- Produces: `EditorText.CurrentLine(out int lineNo, out string text, out int charCol)`, `EditorText.LineText(int lineNo)`, `EditorText.DocEncoding()` (UTF-8 if `SCI_GETCODEPAGE`==65001, else `Encoding.Default`), `EditorText.Select(int line, int startCol, int endCol)` (char cols → bytes → `SCI_SETSEL`); `StatusBarUpdater.OnCaretMoved()`.

- [ ] **Step 1:** Remove the template's demo menu commands and demo forms. In `NppHl7.csproj` add `<Compile Include="..\Hl7.Core\**\*.cs" Exclude="..\Hl7.Core\obj\**;..\Hl7.Core\bin\**" Link="Hl7Core\%(RecursiveDir)%(Filename)%(Extension)" />` and the TSV as `EmbeddedResource` with the same LogicalName. Add the project to `NppHl7.sln`.
- [ ] **Step 2:** Build in *Developer PowerShell for VS 2022* (run as Administrator so the post-build copy into Program Files works): `msbuild NppHl7.sln -p:Configuration=Release -p:Platform=x64`. Expected: `C:\Program Files\Notepad++\plugins\NppHl7\NppHl7.dll` exists; Notepad++ starts with a **Plugins → NppHl7** menu.
- [ ] **Step 3:** Implement `StatusBarUpdater.OnCaretMoved`, called from `Main.OnNotification` on `SCN_UPDATEUI` with `SC_UPDATE_SELECTION`: get current line; find delimiters by scanning back ≤5000 lines for the first line where `Delimiters.TryParse` succeeds (else `Default`); `Locate`; if non-null set `NPPM_SETSTATUSBAR(STATUSBAR_DOC_TYPE, $"{path}  {desc}")` (desc may be empty) and remember `wroteStatus = true`; if null and `wroteStatus`, restore with the current language's name (`NPPM_GETCURRENTLANGTYPE` → `NPPM_GETLANGUAGENAME`) and clear the flag. Load `Hl7Dictionary.LoadV25()` once, lazily.
- [ ] **Step 4: Manual check** — build, open a file with `Samples.AdtA01` saved as UTF-8 plus a second message and a line `PID|1||1||MÜLLER^JOSÉ`:
  - caret at PID col 41 → `PID-5.1  Patient Name – Family Name`
  - caret on `JOSÉ` → `PID-5.2  …` (not shifted by Ü)
  - open a `.cs` file → status bar shows `C# source file`, not an HL7 path
- [ ] **Step 5:** `dotnet test` still PASS. Commit `feat(plugin): status bar HL7 path`.

### Task 6: Message tree panel

**Files:** Create `src/NppHl7/Hl7/TreeForm.cs` (+ `.Designer.cs`); Modify `Main.cs`

**Interfaces:** Consumes `Hl7Parser.Parse`, `Hl7Dictionary`, `EditorText.Select`. Produces `TreeForm.RefreshFrom(string documentText)`.

- [ ] **Step 1:** Add menu item **Show message tree**; register `TreeForm` as a docked dialog the same way the template registers its docking form (`NPPM_DMMREGASDCKDLG`), toggled by the menu item; support dark mode via the template's theming helper.
- [ ] **Step 2:** `RefreshFrom`: node text — message: `Message {n} ({MSH-9 value})`; segment: `{Name} – {SegmentName}`; field: `{SEG}-{n}  {FieldName}: {Value}` (skip empty fields); repetition `[r]` level only when >1 repetition; component: `.{c}  {ComponentName}: {Value}`. Each node `Tag` = `(line, startCol, endCol)`.
- [ ] **Step 3:** `AfterSelect` → `EditorText.Select(tag)` and focus the editor. Refresh on: panel shown, `NPPN_BUFFERACTIVATED`, a **Refresh** button, and `SCN_MODIFIED` debounced with a 500 ms WinForms `Timer` while the panel is visible.
- [ ] **Step 4: Manual check** — two-message file shows two message nodes; clicking `PID-5 › .2` selects `JOSÉ` exactly; switching tabs to a non-HL7 file empties the tree without errors.
- [ ] **Step 5:** Commit `feat(plugin): message tree panel`.

### Task 7: Format message command + README

**Files:** Modify `Main.cs`; Create `README.md`

- [ ] **Step 1:** Menu item **Format message**: EOL from `SCI_GETEOLMODE` (0 `\r\n`, 1 `\r`, 2 `\n`); if a selection exists format the selection, else the whole document; wrap in `SCI_BEGINUNDOACTION`/`SCI_ENDUNDOACTION` so one Ctrl+Z reverts it; skip the edit if text is unchanged.
- [ ] **Step 2: Manual check** — a `\r`-only message (shows as one line) becomes one segment per line; Ctrl+Z restores it; running it twice changes nothing the second time.
- [ ] **Step 3:** README: what it does, build command (Task 5 Step 2), install path, how to add dictionary rows.
- [ ] **Step 4:** `dotnet test` PASS; full x64 Release build succeeds. Commit `feat(plugin): format message command; docs`.
