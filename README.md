## Note on AI assistance
Parts of this mod were developed with the help of AI (Claude by Anthropic). All changes are reviewed and tested in the game by the author before a release.

# Disaster & Event Restrictions (Cities: Skylines II)

A simple quality-of-life mod for peace of mind while you build: no more tornado tearing down what you have just finished. Switch off the events you do not want. One checkbox each, nothing else.

Download: [Paradox Mods](https://mods.paradoxplaza.com/mods/173482/Windows)

Natural events:
- **Hail storms**
- **Thunderstorms:** lightning strikes and the fires they cause. Rain and clouds stay.
- **Tornadoes**
- **Forest fires**

City events:
- **Building fires:** without them the game gets easier, the fire service has little to do.
- **Car accidents**

The switches are in the options of the game, there is no button in the city.

## Good to know
- Ticked: as in the game. After installing, everything is ticked.
- It works at once, while the game is paused as soon as it continues. A hail storm, thunderstorm or tornado that is
  already running ends. Damage that is already done stays.
- Fires and accidents that are already there are dealt with as usual. Lightning strikes can still start fires, fires can
  still spread, and hail storms and tornadoes can still cause accidents.
- The switches apply to all cities. Nothing is saved in the city, the mod can be removed at any time.
- The game has its own option *Natural Disasters* for each city. If it is off, there are no hail storms, tornadoes
  and forest fires, whatever is ticked here. It does not stop lightning strikes, because the game does not count them as damaging.
- A disaster started on purpose with another mod is left alone.

## How it works inside
The game starts an event with the probability stored in its prefab (`WeatherPhenomenonData`, `FireData`,
`TrafficAccidentData`). Switched off means
probability 0, switched on restores the value of the game or game mode. No patches (Harmony).

While a hail storm, thunderstorm or tornado is switched off, the mod rolls the dice with the game's formula and logs what would have come, for example
`Tornado: prevented 1 (3 since loading, estimated)`. It is an own roll: right on average, not the very same disaster.

## Languages
All languages of the game. More can be added as a file in `Translations`, the English text is in `en-EN.csv`.
Most translations were made with the help of AI, corrections are welcome.

## Status
1.0.0, prepared, not released yet. Changes: see CHANGELOG.md.

## Build
Requires the Cities: Skylines II modding toolchain (installed from the game's options).

    .\build.ps1

Close the game first: while it is running, the script only compiles the C# code and deploys nothing.

## License
GNU General Public License v3 or later, see LICENSE.
