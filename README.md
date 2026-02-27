# Flawless Any Combinations Reloaded

A **BepInEx 5** plugin for **Mad Games Tycoon 2** that removes all combination penalties from game review calculations. Any genre, theme, target group, design focus, design direction, and work priority combination is treated as optimal.

> Rewrite of [FlawlessAnyCombinations](https://github.com/Aerin-the-Lion/MGT2-FlawlessAnyCombinations) by **Aerin_the_Lion**.

---

## What changed from the original?

| Issue | Original | Reloaded |
|---|---|---|
| **Design Focus / Direction patches** | Transpilers with hardcoded IL indices — crash after game updates (`Cannot find Explained Number!`) | Safe Prefix + Postfix pattern — game-update proof |
| **Work Priority** | Permanently overwrites `genres_GAMEPLAY/GRAPHIC/SOUND/CONTROL` arrays — **corrupts save data** | Temporarily sets equal weights (25 each), restores original values after review calculation |
| **Two Transpilers on same method** | Second Transpiler sees shifted indices from the first | No Transpilers used at all |
| **Config checks in Transpiler** | `CFG_IS_ENABLED` checked inside IL loop (Transpilers run at patch-time, not runtime) | All config checks happen at runtime in Prefix methods |
| **Empty `Update()` / MonoBehaviour** | Patch class inherits `MonoBehaviour` with empty `Update()` | Clean static patch class, no unnecessary components |
| **Error handling** | None — crash on patch failure | try/catch with `LogError` on startup |
| **Cleanup** | None | `OnDestroy()` calls `UnpatchSelf()` |

---

## Installation

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx) for Mad Games Tycoon 2
2. Copy `FlawlessAnyCombinationsReloaded.dll` into `BepInEx/plugins/`
3. (Optional) Delete the old `FlawlessAnyCombinations.dll` from `BepInEx/plugins/`
4. Launch the game — config file is generated on first run

> **Drop-in upgrade:** Uses the same config GUID, sections, and keys as the original. Your existing config file will be read automatically.

---

## Configuration

Config file: `BepInEx/config/me.Aerin_the_Lion.Mad_Games_Tycoon_2.plugins.FlawlessAnyCombinations.cfg`

| Section | Key | Default | Description |
|---|---|---|---|
| 0. MOD Settings | Activate the MOD | `true` | Master switch for the entire mod |
| 1. Genre Combination Settings | Disable Genre Combination | `true` | Any genre+subgenre pair is valid |
| 1. Genre Combination Settings | Disable Subgenre Impact | `true` | Subgenre requirement removed entirely |
| 2. Themes Combination Settings | Disable Themes Combination | `true` | Any theme+genre pair is valid |
| 3. Target Group Combination Settings | Disable Target Group Combination | `true` | Any target group is valid for any genre |
| 4. Design Focus Combination Settings | Disable Design Focus Combination | `true` | Design focus sliders don't penalise scores |
| 5. Design Direction Combination Settings | Disable Design Direction Combination | `true` | Design direction sliders don't penalise scores |
| 6. Work Priority Combination Settings | Disable Work Priority Combination(Unstable) | `true` | Work priority weights equalised (no save corruption) |

All settings can be toggled at runtime via BepInEx Configuration Manager. No restart required.

---

## How it works

### Genre / Theme / Target Group (Prefix patches)
The game checks lookup tables (`genres_COMBINATION`, `themes_FITGENRE`, `genres_TARGETGROUP`) to determine if a combination is valid. When a check fails, the review score is penalised. These Prefix patches intercept the lookup methods and return `true` — every combination is valid.

### Design Focus & Direction (Prefix + Postfix on CalcReview)
During `CalcReview`, the game compares your design slider values against genre-specific ideal values. Mismatches cause score penalties.

- **Prefix**: Backs up the real slider values, then injects "perfect" values (Focus → 999, Direction → exact `GetAlign` match)
- **CalcReview runs**: Sees perfect values → calculates zero penalty
- **Postfix**: Restores the original slider values

This is **game-update proof** because it doesn't depend on IL instruction indices.

### Work Priority (Prefix + Postfix on CalcReview)
The game multiplies your work points by genre-specific weights (`genres_GAMEPLAY`, `genres_GRAPHIC`, `genres_SOUND`, `genres_CONTROL`). Unbalanced weights penalise certain allocation strategies.

- **Prefix**: Backs up the real weights, sets all four to `25f` (equal, sum = 100)
- **CalcReview runs**: All allocations are equally weighted
- **Postfix**: Restores the original weights — **save data is never modified**

---

## Building from source

### Prerequisites
- .NET SDK 6.0+
- Mad Games Tycoon 2 installed

### Setup
Copy from `Mad Games Tycoon 2_Data/Managed/` into `lib/`:
- `Assembly-CSharp.dll`
- `netstandard.dll`

### Build
```bash
dotnet build -c Release
```

Output: `bin/Release/net46/FlawlessAnyCombinationsReloaded.dll`

---

## Credits

- **Aerin_the_Lion** — Original [FlawlessAnyCombinations](https://github.com/Aerin-the-Lion/MGT2-FlawlessAnyCombinations) mod
- **blumenkohlbinary** — Reloaded rewrite (Prefix+Postfix pattern, bug fixes)

## License

[MIT](LICENSE)
