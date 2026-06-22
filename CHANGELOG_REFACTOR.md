# LoveBox — Refactor & Fixes Changelog

Branch: `refactor/local-store-and-fixes`

This document describes every change made, grouped by category, with the
reasoning behind each. Nothing in the UI/UX, the "Soft & Cozy" design system, or
the offline-first philosophy was altered — these changes harden the existing
architecture and remove bugs, while laying the groundwork for the roadmap
(sync service, partner view, real AI).

---

## 1. New infrastructure

### `Services/ILocalStore.cs` (new)
A single abstraction over offline-first persistence. Every editor page previously
duplicated the same `PutanjaDoFajla` / `UcitajPodatke` / `SacuvajStanje` block.
That duplication is now replaced by one injectable service.

Key improvements baked into `JsonLocalStore`:
- **Async I/O.** Uses `File.ReadAllTextAsync` / `WriteAllTextAsync` instead of the
  synchronous calls that previously ran on the UI thread and could stutter the
  Android WebView during a "save as you go" write.
- **Corruption-safe loads.** Deserialization is wrapped in try/catch. A partial
  write (app killed mid-save) or tampered file now falls back to an empty list
  instead of throwing in `OnInitialized` and permanently bricking the page.
- **Atomic writes.** Saves go to a `.tmp` file first, then swap. If the app dies
  mid-write, only the temp file is corrupt — never the real store.
- **Write serialization.** A `SemaphoreSlim` guards concurrent writes to the same
  file (e.g. rapid checkbox toggles) so they can't interleave.
- **Serbian-safe encoding.** `UnsafeRelaxedJsonEscaping` keeps Serbian characters
  readable in the JSON rather than escaping them to `\uXXXX`.
- **`ListKeys()`** enumerates all stores on disk — the hook the sync service uses.

### `Services/StoreKeys.cs` (inside ILocalStore.cs)
Central constants for the four store filenames (`bucket_list`, `nasi_kuponi`,
`nase_uspomene`, `dnevne_poruke`), so filenames live in one place instead of being
scattered string literals. This also surfaced and fixed a latent risk: the two
coupon pages must share the exact same key, which is now guaranteed.

### `Services/IPorukaGenerator.cs` (new)
The seam for swapping the mock AI for a real backend LLM. Pages depend on this
interface, not on `LokalniAsistent` directly, so wiring up Gemini later is a
one-line DI registration change — no page edits.

### `Services/LoveboxSyncService.cs` (new)
Roadmap item #3, scaffolded. `BuildPayloadAsync()` walks every local store via
`ILocalStore.ListKeys()` and packs them into a single `SyncPayload` DTO
(per-store JSON blobs + a stable per-install `DeviceId`). Network transport is
deliberately **not** implemented yet — this is the decoupled aggregation seam,
ready for `lovebox.api`. The `DeviceId` exists so the backend can later reconcile
simultaneous offline edits from two devices.

---

## 2. Bug fixes

### Nullable reference types
`<Nullable>enable</Nullable>` was set in the csproj, but every model declared
non-nullable `string` properties with no initializer (e.g.
`public string Naslov { get; set; }`). This generated CS8618 warnings and, worse,
let `JsonSerializer.Deserialize` hand back `null` into a non-null reference.
**Fix:** every model property now has a safe default (`= "";` / `= Guid.NewGuid()...`).

### `BucketList.razor` — broken DI
The page injected `HttpClient`, but no `HttpClient` was ever registered in
`MauiProgram.cs`. The inject was also entirely unused. This would throw at render
time the moment the page loaded. **Fix:** removed the unused inject.

### `Podesavanja.razor` — avatar selection was a no-op
`IzaberiAvatar` set the field in memory but never persisted it (the body was just
a comment). The avatar silently reset on every launch. **Fix:** now writes to
`Preferences` and is re-read on init.

### `Home.razor` — negative index crash
The daily-message index used `prosloDana % Razlozi.Count`. In C#, `%` can return a
negative value, so any date **before** the hardcoded start date (2026-03-11) would
produce a negative index and throw `IndexOutOfRangeException`. **Fix:**
`((n % count) + count) % count` guarantees a valid index.

---

## 3. Privacy / secrets removed from a public repo

A personal phone number (`+381641269869`) and a private message
(`Nedostaješ mi Piki ❤️`) were hardcoded in **three** places and committed to a
**public** GitHub repository:
- `Podesavanja.razor` (SOS defaults)
- `Home.razor` (the SOS `sms:` link)
- `Podesavanja.razor` textarea placeholder

**Fix:**
- SOS number/message defaults are now empty strings; the user fills them in
  on-device, and they're stored in `Preferences`.
- `Home.razor`'s SOS button builds its `sms:` link at runtime from the saved
  `Preferences` values. If no number is saved yet, the button routes to
  `/podesavanja` so the user can set one up instead of texting a blank number.
- `Uri.EscapeDataString` now encodes the message body correctly.

> Note: removing the values from source does **not** remove them from git history.
> Since the repo is public, consider rotating/scrubbing history separately
> (e.g. `git filter-repo`) if that number is sensitive.

---

## 4. The mock AI assistant (`LokalniAsistent.cs`)

- **Implements `IPorukaGenerator`.** The message-suggestion logic moved out of
  `UrednikPoruka.razor` and behind the interface, so the page no longer contains
  business logic and the mock can be swapped for Gemini cleanly.
- **Diacritic- and case-insensitive matching.** The old code used
  `opis.Contains("oči")`, which missed the far more common diacritic-free input
  "oci" as well as "OČI". A `Normalizuj` helper now lowercases and strips Serbian
  diacritics (č/ć→c, š→s, ž→z, đ→dj, plus Unicode NFD stripping) before matching.
  More trigger synonyms were added (e.g. game/gejm/igric).
- **No immediate repeats.** `DajIdejuZaKupon/Uspomenu/Poruku` tracked nothing, so
  the same idea could appear twice in a row. They now remember the last index and
  avoid repeating it.
- The fake `await Task.Delay(1500)` "thinking" spinner that lived in the page was
  removed; the page calls the async generator directly.

---

## 5. Page refactors (behavior preserved, internals modernized)

All five editor/consumer pages were converted to:
- inject `ILocalStore` (and `IPorukaGenerator` where relevant) instead of doing
  their own file I/O,
- use `OnInitializedAsync` + async event handlers,
- use `string` Guid IDs instead of `int` auto-increment,
- trim whitespace on input,
- initialize all model strings (nullable-safe).

| Page | Notes |
|------|-------|
| `BucketList.razor` | Removed broken `HttpClient`; Guid IDs. |
| `UrednikUspomena.razor` | Store-backed; added `Id`. |
| `UrednikKupona.razor` | Removed a large dead commented-out block; coupon `Opis` is now shown in the card (was captured but never displayed); default icon is a named const. |
| `UrednikPoruka.razor` | Wired to `IPorukaGenerator`; logic removed from page. |
| `Kuponi.razor` (consumer view) | Was a **second** page writing the *same* `nasi_kuponi.json` with its **own** `int`-ID model — a real data-shape drift risk against `UrednikKupona`. Now shares the store and a matching Guid model. Seed coupons preserved. |

### Why `int` → `Guid` IDs
The roadmap is explicitly idempotent **multi-device** upsert. Auto-increment ints
(`Max(Id)+1`) collide the moment two devices add items offline and then sync.
Switching to Guids now — while there's effectively no real data — is cheap;
doing it after launch would require a migration.

---

## 6. Minor consistency

- `Strip.razor` used CSS class `glavni-naslov`, which has **no definition** in
  `app.css` (only `glavni-naslov-soft` does). The heading was unstyled. Aligned to
  `glavni-naslov-soft`.
- Added `@using LoveBox.Services` to `_Imports.razor`.
- `MauiProgram.cs` registers the new services (`ILocalStore`, `IPorukaGenerator`
  mapped to the same `LokalniAsistent` singleton, and `ILoveboxSyncService`).

---

## What was intentionally NOT changed
- No UI, layout, color, or animation changes.
- The offline-first / "save as you go" / "never delete local files after sync"
  philosophy is untouched — it's now enforced in one place instead of copy-pasted.
- `Strip.razor` still links to the static PDF; the "story timeline/canvas" from
  the roadmap is a separate future task, not done here.

## Could not verify by compiling
This environment has no .NET SDK and cannot install the MAUI workload or Android
targets, so a full `dotnet build` was not possible. All changes were verified by
manual cross-checking (DI registrations, type/namespace consistency, removed-member
sweeps). Please run a local `dotnet build` before merging.

## Suggested next steps
1. Real `Strip.razor` (canvas/timeline) — roadmap #1.
2. Partner's view polish — roadmap #2 (`Kuponi.razor` is the start of this).
3. Implement transport in `LoveboxSyncService` once `lovebox.api` exists — #3/#4.
4. Add a `GeminiPorukaGenerator : IPorukaGenerator` and swap the DI line.
