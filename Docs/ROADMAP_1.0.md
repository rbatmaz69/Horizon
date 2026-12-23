# Road to 1.0.0

Where the work stands. The branch is `release/1.0`; `main` is untouched until the release.

| Block | State |
|---|---|
| 0 Foundation: one way to find the player's car | done |
| 1 Career core: levels, credits, events, saving, simulator | done |
| 2 Nitro, slipstream, gears by hand, back to the road | done |
| 3 Race core: courses, racing line, rivals, rules | done |
| 4 Menus, race HUD, event map, navigation | done; the paint shop page comes with block 7 |
| 5 Map: north descent, east expressway, city ring, airfield, signs | in progress |
| 6 Performance tuning | parts, set-up and page done; `Validate Tuning` open |
| 7 Visual tuning | open |
| 8 Five new cars | open |
| 9 Living world | open |
| 10 Events and balance | open |
| 11 Sound | open |
| 12 LAN races | open |
| 13 Polish and release | open |

## Decisions

- Every save starts the career at nought. What was found stays in the journal.
- Rivals are cars with the player's own physics. Past 170 m from the player they run on rails along the racing line.
- A rival is slowed or helped by at most 3 to 4 % for the player's sake, and not at all on hard.
- Classes are read off `PerformanceIndex`: D to 439, C to 539, B to 649, A to 779, S above.

## Measured

- 0.9.1, the start: heaviest tile 25,224 triangles, 12.76 M of vegetation, 448 / 568 / 634 material slots on Low /
  Balanced / High, tree line 160 m, APK 251.9 MB.
- Nitro on all thirteen cars: no wheel lifts, nothing tips.
- `Measure Rivals`, 32 courses, 191 drives: all arrive, 178 without being put back once.
- `Drive the Career Flow`: first car, seven kinds of race, a part, a second car, a boss and a race left half way, all through the pages.
- Career simulator: 12.7 to 14.7 hours to the final, no dead end.
