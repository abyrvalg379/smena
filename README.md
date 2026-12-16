# SMENA

![SMENA — dashboard](docs/img/dashboard.png)

**Passive time tracker for Windows — your time is written down by itself.**

*Documentation in Russian: [README.ru.md](README.ru.md)*

SMENA is a local time tracker for people who forget to press "start". A background
poller watches the active window and writes work blocks on its own — there is
nothing to press, so there is nothing to forget. Tasks with keywords catch the
right windows automatically; a manual stopwatch is there when you want it.

Everything stays on your machine: no cloud, no accounts, no telemetry, no
screenshots. Data lives in `%APPDATA%\SMENA\` as plain JSON.

| | |
|---|---|
| | **Dashboard** — working-now card, today's donut and bars, per-task timeline, projects, week report |
| ![Widget](docs/img/widget.png) | **Widget** — always-available mini timer: live clock, task rows with stopwatch, quick add, day strip. One `Ctrl+Alt+U` away |

## How it works

- **Passive capture** — a 5-second poller records the active window into blocks
  by itself. Manual timer is optional; while it runs, auto capture pauses
  (no double counting).
- **Manual timer is visible** — while it runs, the dashboard and widget chips
  read **MANUAL** (accent frame, honest footer), the working card names the task,
  and "Start with time…" previews when the session will start.
- **One count for widget and dashboard** — a block counts in full on the day it
  overlaps; deleted tasks' time goes to Unsorted, closed tasks with time today
  stay on the widget board marked "(closed)".
- **Tasks + keywords** — a task lists comma-separated keywords; the window title
  outranks the process name, the longest keyword wins. No match → the block lands
  in **Unsorted**, nothing is lost.
- **Auto-rules** — anything the keywords missed is caught by rules: a regex on the
  process and/or window title, assigned to a task. Rules are a safety net under
  keywords — they only bucket windows the matcher missed, first match in the list
  wins. APPLY TO HISTORY re-buckets old unsorted blocks in one go (Settings → Rules).
- **Idle detection** — after N minutes without input the block is closed at the
  last real activity. An optional prompt offers to log the gap when you return.
- **Lock / sleep aware** — locking the workstation or putting the PC to sleep
  closes the block at that exact moment; the lock screen is never recorded.
- **Assignment tools** — click a block to assign it, merge all Unsorted into one
  task, split sessions, edit blocks after the fact, or reset Unsorted to zero.
  In Quick Actions drag a row onto another: Unsorted onto a task re-buckets the
  time, task onto a task merges it (with confirmation).
- **Instant search** — Ctrl+K (or the magnifier in the header) searches the whole
  history: tasks, projects, window titles, notes. Space-separated words must all
  match; Enter jumps to the day of the hit's last activity.

## Features

- **Dashboard**: working-now card with app/file chips, today's stats, per-task
  gantt, recent sessions, week totals
- **Timeline**: day strip + activity log with multi-select, collapse and bulk assign
- **Sessions**: split, notes per block, edit date/time/task, delete
- **Reports**: project → task tree by range (today … custom), phase rollup,
  month calendar heatmap (click a day to report it), week grid (tasks × days),
  CSV / JSON / Markdown / HTML export
- **Journal**: close a finished task right from the dashboard (✓ on the row) —
  it leaves live views and keyword matching; reopen it from the journal anytime
- **Data safety**: one-click backup to a zip, restore with a preview, retention
  cleanup (3–24 months) — every destructive step keeps a safety copy first
- **Themes**: SMENA dark plus Blender / Maya / Houdini / Nuke / DaVinci / Unreal /
  Substance looks (Settings → Appearance)
- **Task colors**: pick an accent color per task — stats, timeline and the widget follow it
- **Widget**: three variants — classic / minimal / board, switched by the button
  in the header and remembered; live clock, task stopwatches, quick add and a day strip
- **Version badge**: dashboard and widget headers show the build version
- **Tray**: live status tooltip, pause/resume, manual timer, exit

## Download

Grab `SMENA_v*.zip` from [Releases](../../releases), unzip, run `SMENA.exe`.
The build is self-contained — Windows 10/11 x64, no runtime installation needed.

## Build from source

Requires the .NET 8 SDK (Windows, WPF):

```
dotnet build SMENA.sln
dotnet test  SMENA.sln
dotnet run --project SMENA_CS
```

## Hotkeys

| Keys | Action |
|---|---|
| `Ctrl+Alt+S` | start / stop the manual stopwatch (last or first task) |
| `Ctrl+Alt+P` | pause / resume tracking |
| `Ctrl+Alt+U` | show / hide the widget |

## License

[MIT](LICENSE.txt) © Maksim Kovalev
