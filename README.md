# 🇿🇦 Load Shedding Schedule API

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Build Status](https://img.shields.io/github/actions/workflow/status/Meshack132/LoadSheddingApi/ci.yml?branch=main)](https://github.com/Meshack132/LoadSheddingApi/actions)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

A small ASP.NET Core Minimal API that answers "is my area currently in an outage?" and "when's my next outage?" for South African load shedding.

## ⚠️ Important: this uses synthetic data, not real Eskom schedules

Eskom's actual load-shedding tables are published per-municipality and aren't reproducible from a simple formula — they're proprietary lookup tables, not a public algorithm. This project instead implements a **deterministic synthetic scheduler** that mirrors the real *structure* of load shedding:

- 12 two-hour slots per day
- A 16-day rotating cycle across 16 groups (no group gets the same slots every day)
- Higher stages → more outage slots per day per group

The point isn't to be an accurate load-shedding predictor — it's to demonstrate a clean, testable scheduling algorithm behind a well-structured Minimal API. See [`IScheduleCalculator`](src/LoadSheddingApi/Services/IScheduleCalculator.cs) — that's the seam where you'd plug in a real data source (e.g. the [EskomSePush API](https://sepush.co.za/)) without touching anything else in the app.

## Endpoints

| Method | Route | Description |
|---|---|---|
| GET | `/api/loadshedding/areas` | List all known suburb → group mappings |
| GET | `/api/loadshedding/areas/{name}` | Look up a suburb's group number |
| GET | `/api/loadshedding/schedule?group=1&stage=4&date=2026-07-14` | Get outage slots for a group/stage/date |
| GET | `/api/loadshedding/current?group=1&stage=4` | Is this group currently off? |
| GET | `/api/loadshedding/current-by-area/Sandton?stage=4` | Convenience: same as above, but by suburb name |

Swagger UI is served at the app's root URL for interactive exploration.

## Run it

```bash
cd src/LoadSheddingApi
dotnet run
```

Then open the printed `http://localhost:xxxx` URL — Swagger UI loads automatically.

## Test it

```bash
dotnet test
```

13 unit tests cover the scheduling algorithm: determinism, cycle repetition, slot ordering, boundary validation, and the "am I currently off" logic.

## Example

```
GET /api/loadshedding/current-by-area/Sandton?stage=4
```

```json
{
  "area": { "groupNumber": 1, "name": "Sandton", "municipality": "City of Johannesburg" },
  "status": {
    "groupNumber": 1,
    "stage": 4,
    "isCurrentlyOff": false,
    "currentOrNextSlot": { "start": "18:00:00", "end": "20:00:00" },
    "message": "Power is on. Next outage today from 18:00 to 20:00."
  }
}
```

## Design notes

- **Minimal API** over controllers — this is a small, focused service; MVC ceremony would be overkill.
- **Deterministic hash-based slot selection** — no randomness, no database, no external calls. Same inputs always produce the same schedule, which makes the whole thing trivially unit-testable.
- **`IScheduleCalculator` as the extension point** — swap the synthetic implementation for a real API client and nothing else in the codebase changes.

## Roadmap

- [ ] Real data source integration via EskomSePush API (swap `DeterministicScheduleCalculator`)
- [ ] Weekly schedule endpoint (7-day outlook)
- [ ] Push notifications before an outage starts
- [ ] Docker support for easy deployment

## License

MIT

<!-- yolo attempt -->

<!-- retry -->
