# Measurements page — task list

Work breakdown for implementing the measurement-results views (list + detail with
interactive Bode plot and time-domain waveform). Each task is sized for one agent
session. Every agent MUST read `rules/project-guidelines.md` first.

## Shared context (applies to all tasks)

- Stack: Blazor Web App, interactive server render mode, .NET 11, EF Core + SQLite.
  Project root: `src/FreqSweeper`.
- **No new NuGet packages. No client-side JS libraries (no Chart.js etc.).**
  Charts are hand-rendered SVG inside Razor components; interactivity is handled
  in C# over the Blazor circuit (`StateHasChanged`). The only allowed JS is a
  small co-located `.razor.js` module if wheel-zoom is wanted (T4).
- Styling: Bootstrap CSS only, dark theme. Global tokens with `fs-` prefix in
  `wwwroot/app.css`; page/component styles in scoped `.razor.css` files.
- All user-facing strings are **Swedish**.
- Key existing code to know:
  - `Data/Repositories/MeasurementRepository.cs` — `LoadMeasurementListAsync`,
    `LoadFrequencySweepAsync` (do NOT change their signatures; build on them).
  - `Models/Entities/FrequencySweep.cs`, `FrequencySweepPoint.cs`
    (point = Frequency, OutputVoltage, Phase).
  - `Models/Dtos/FrequencySweepDto.cs`, `FrequencySweepPointDto.cs`,
    `MeasurementListItemDto.cs`.
  - `Components/Pages/Instruments.razor` — reference for page conventions
    (`@rendermode InteractiveServer`, layout, auth).
  - `Program.cs` — DI registration.

## Task dependencies

```
T1 (mock data) ──> T3 (static Bode plot) ──> T4 (zoom/pan)
      │                      └──────────────> T5 (time waveform + click select)
      └────────────> T2 (list page)
T2 + T4 + T5 ──> T6 (detail page) ──> T7 (parameter table + overlays)
```

T2 and T3 can run in parallel after T1. T4 and T5 can run in parallel after T3.

---

## T1 — Mock measurement data seeder (Development only)

**Goal:** Seed realistic frequency-sweep results into the SQLite DB so pages can
be built without a physical RTB22.

**Deliverables:**
- `Models/LowPassSweepGenerator.cs` — pure, static, unit-testable function:
  given start/stop frequency (Hz), point count, cutoff frequency fc and quality
  factor Q, returns log-spaced points with
  `gain(f) = 1 / sqrt((1-(f/fc)^2)^2 + (Q*f/fc)^2)` and
  `phase(f) = -atan2(Q*f/fc, 1-(f/fc)^2)`. No DB or framework dependencies.
- `Data/Seeding/MockMeasurementSeeder.cs` — on app start in Development only,
  inserts 2–3 completed `FrequencySweep`s (with points) if the Measurements data
  is empty (idempotent — never duplicates on restart). Uses existing entities
  (`User`, `Instrument`, `FrequencySweep`, `FrequencySweepPoint`) and EF Core.
- Register in `Program.cs` behind `builder.Environment.IsDevelopment()`.

**Acceptance criteria:**
- `dotnet run` in Development: DB contains 2–3 sweeps, e.g. 10 Hz → 100 kHz,
  ~100 log-spaced points each, with different fc/Q so the Bode plots look
  visibly different.
- `MeasurementRepository.LoadFrequencySweepAsync` returns the seeded data.
- No effect in Production builds; restart does not duplicate rows.

**Out of scope:** time-domain sample storage (see note in T5), real instrument
communication.

---

## T2 — Measurements list page (`Measurements.razor`)

**Goal:** The "List of measurement results" view from the guidelines.

**Deliverables:**
- `Components/Pages/Measurements.razor` (+ scoped `.razor.css`), route e.g.
  `/matningar`, `@rendermode InteractiveServer`.
- Loads via `MeasurementRepository.LoadMeasurementListAsync`; renders a table:
  name, instrument, user, start time, duration, status. Newest first.
- Link per row to the detail page `/matningar/{id}` (T6 — link may 404 until T6).
- Filters: instrument, time period, measurement type; user filter admin-only
  (hidden entirely for non-admins, not disabled).
- Rename + delete actions per guidelines (delete of an ongoing run aborts it —
  with mock data all runs are completed, so implement the simple path and leave
  a TODO for the abort hook when live sessions exist).

**Acceptance criteria:**
- Seeded sweeps listed correctly; filters work; Swedish labels; dark theme via
  `fs-` tokens; non-admin user filter is not rendered.

---

## T3 — Static Bode plot component (`BodePlot.razor`)

**Goal:** Render a frequency sweep as an SVG Bode plot, no interactivity yet.

**Deliverables:**
- `Components/Shared/BodePlot.razor` (+ scoped `.razor.css`).
  Input: `[Parameter] IReadOnlyList<FrequencySweepPointDto> Points`,
  `[Parameter] string? Title`. Stateless about data source (mock or live later).
- Keep all coordinate math in a separate plain C# file, e.g.
  `Components/Shared/BodePlotGeometry.cs` (pure functions: log-frequency → x,
  dB → y, tick generation) so it is unit-testable without Blazor.
- Rendering: log10 frequency x-axis with decade ticks and labels; amplitude in
  dB on the left y-axis; phase in degrees on the right y-axis (or a second
  panel below — pick one and note the choice); grid lines; two `<polyline>`
  traces; dark-theme colors from `fs-` CSS tokens.

**Acceptance criteria:**
- Given T1 mock data, renders a correct low-pass Bode plot: flat passband,
  −20 dB/decade roll-off after fc, phase 0° → −180°. Cutoff visually at the
  seeded fc.
- No JavaScript, no new packages. Pure SVG in Razor markup.

---

## T4 — Zoom and pan on BodePlot

**Goal:** Interactive zoom in/out (PO requirement).

**Deliverables:**
- View-window state inside `BodePlot`: `fMin`/`fMax` (and optionally dB range),
  default = full data extent. Points outside the window are clipped in C#
  before rendering.
- Controls: zoom in, zoom out, reset buttons (Swedish labels/tooltips).
- Drag-to-pan via SVG mouse events (`@onmousedown/@onmousemove/@onmouseup`) —
  no JS needed.
- Optional: wheel-zoom via a small co-located `BodePlot.razor.js` module
  (allowed by the rules as a small client module). Skip if it complicates things.

**Acceptance criteria:**
- Zoom in to a single decade, pan across the full range, reset restores it.
- All zooming is pure window state — no database re-fetch, works identically
  with mock and (later) live data.

---

## T5 — Time-domain waveform + click-to-select frequency

**Goal:** PO requirement: clicking the frequency graph shows the time-domain
graph for that frequency.

**Key decision (already agreed):** do NOT store time-domain samples. Synthesize
the waveform on demand from the selected point: `v(t) = A·sin(2πft + φ)` where
A = OutputVoltage, φ = Phase. Add a comment referencing the TODO in
`FrequencySweepPoint.cs`; storing raw oscilloscope samples is a separate schema
decision for the group, not part of this task.

**Deliverables:**
- `Components/Shared/TimeWaveformPlot.razor` (+ geometry file like T3):
  Inputs: frequency, amplitude (V), phase (deg). X-axis = time showing ~3–5
  periods, y-axis = volts, grid + labels.
- `BodePlot` gains `[Parameter] EventCallback<double> OnFrequencySelected`
  (or selected-point callback) and `[Parameter] double? SelectedFrequency`:
  click maps x-position → nearest data point; a marker (dot/line) is drawn at
  the selected frequency.

**Acceptance criteria:**
- Clicking the Bode plot selects the nearest sweep point, marks it, and the
  host page can show `TimeWaveformPlot` for that frequency with correct
  amplitude, phase shift and period. Clicking another point updates everything.

---

## T6 — Measurement detail page

**Goal:** The "Measurement results" view from the guidelines, wiring T2–T5.

**Deliverables:**
- `Components/Pages/MeasurementDetail.razor` (+ scoped css), route
  `/matningar/{id:guid}`, `@rendermode InteractiveServer`.
- Loads `FrequencySweepDto` via `MeasurementRepository.LoadFrequencySweepAsync`.
- Header: name, instrument, user, start timestamp, duration.
- Layout: `BodePlot` (with zoom + click select) on top, `TimeWaveformPlot` for
  the selected frequency below/beside it, data table of points (frequency,
  output voltage, phase) with the selected row highlighted.
- Rename + delete per guidelines; delete returns to the list page.

**Acceptance criteria:**
- End-to-end with mock data: list → detail → zoom → click → waveform + table
  highlight all work. Unknown id shows a proper not-found message.

---

## T7 — Parameter table with checkbox overlays

**Goal:** PO requirement: table of transfer-function parameters with checkboxes
to pedagogically show them in the graph.

**Deliverables:**
- On the detail page: table of computed parameters (cutoff frequency, passband
  gain, passband ripple — values already exist on `FrequencySweepDto`).
- Checkboxes per parameter; checking one overlays it on the Bode plot
  (e.g., vertical line at fc, horizontal line at passband gain, shaded ripple
  band). Implement as `[Parameter]` overlay flags on `BodePlot`.

**Acceptance criteria:**
- Each checkbox toggles its overlay on/off independently; Swedish labels;
  overlays remain correct while zooming/panning (T4).

---

## T8 — (Optional, needs group confirmation) Unit test project

Create an xUnit test project (`tests/FreqSweeper.Tests`) covering at minimum
`LowPassSweepGenerator` and the plot geometry functions. Introducing a test
project is new to this repo — confirm with the group before doing it.

## T9 — (Later, not now) Live measurement integration

When automated sessions exist: feed ongoing sweep points into `BodePlot` over
the Blazor circuit via `StateHasChanged` (see `Services/ActiveMeasurementRun.cs`,
`SessionManager.cs`), with downsampling if point counts get large, and
re-hydration from the database on circuit reconnect (required by the rules).
Do not start this until T1–T7 are done and session work has progressed.
