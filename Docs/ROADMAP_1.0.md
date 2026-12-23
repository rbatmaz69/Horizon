# Road to 1.0.0

Where the work stands. The branch is `release/1.0`; merged into `main` for 1.0.0.

| Block | State |
|---|---|
| 0 Foundation: one way to find the player's car | done |
| 1 Career core: levels, credits, events, saving, simulator | done |
| 2 Nitro, slipstream, gears by hand, back to the road | done |
| 3 Race core: courses, racing line, rivals, rules | done |
| 4 Menus, race HUD, event map, navigation | done |
| 5 Map: north descent, east expressway, city ring, airfield, signs | done |
| 6 Performance tuning | done |
| 7 Visual tuning | done |
| 8 Five new cars | done |
| 9 Living world | done |
| 10 Events and balance | done |
| 11 Sound | done |
| 12 LAN races | done |
| 13 Polish and release | done |

## Decisions

- Every save starts the career at nought. What was found stays in the journal.
- Rivals are cars with the player's own physics. Past 170 m from the player they run on rails along the racing line.
- A rival is slowed or helped by at most 3 to 4 % for the player's sake, and not at all on hard.
- Classes are read off `PerformanceIndex`: D to 439, C to 539, B to 649, A to 779, S above.

## Measured

- 0.9.1, the start: heaviest tile 25,224 triangles, 12.76 M of vegetation, 448 / 568 / 634 material slots on Low /
  Balanced / High, tree line 160 m, APK 251.9 MB.
- Nitro on all thirteen cars: no wheel lifts, nothing tips.
- `Drive the Career Flow`: first car, seven kinds of race, a part, a second car, a boss and a race left half way, all through the pages.
- Career simulator: 12.7 to 14.7 hours to the final, no dead end.
- With both rings closed, the city ring, the yard and the airfield: heaviest tile 25,224 as before, 14.93 M of vegetation, 484 / 645 / 727 slots,
  tree line 160 m, 419 signs and none on a carriageway.
- Looks: 285 parts, 24 vinyls, 13.7 MB as an asset before compression.
- Rivals over every course, 235 drives: all arrive, 226 without being put back once (96.2 %). `Measure Rivals`.
- Career, simulated: weak 14.9 h, ordinary 13.2 h, strong 12.3 h to level 50. No race driven twice for money.
- `Validate Career`: 90 events, 40 challenges, no faults.
- Race tunes: -20 to -22 dB, 3 to 4 dB over the country's tunes. No gaps in the music over eleven races.
- `Validate Shared Races`: 200 pairs of races between eight devices with a fifth to two fifths of all packets lost: every device has the same
  result, green is agreed on to 16 ms. `Drive a Shared Race`: a full room as host and as guest through the pages, 0 wrong.
- A race on the frame: 2 to 7 ms of the game's own work and 0 to 33 bytes of garbage, in the editor and with a full field.
- `Measure Handling`, all eighteen cars: index, 0-100, top speed and skid pad as worked out, nothing tips.

## Left out, or not known

- No police. It would be a game of its own.
- Races in a room pay nothing, because they could be given away between friends.
- Nobody has driven this on a real phone. Frame rate, heat, touch, vibration and two phones in one network are open.

## The release

- APK 302 MB. In Google's emulator (Android 15, arm64): a fresh install, an update over 0.9.1 with its journal kept, a race, the back key,
  German, and a career that is still there after the app was killed in the middle of a race.
- `Measure Flicker`: nought of 6000 pictures.
