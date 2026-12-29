# Desk Pet

A little pet that lives on the Logitech MX Creative Keypad, built as a Logi Actions SDK plugin.

Pick an animal (cat, dog, bunny, hamster, fish, bear, bird or snake), one of its 8 breeds and a
name, then keep it fed, played with, bathed and rested. Its hunger, happiness, energy and
cleanliness drift down over time, and its mood shows on its face.

## Keys

In Logi Options+, drag these from the **Desk Pet** group onto keypad keys:

| Key | What it does |
|---|---|
| Desk Pet | The animated pet, titled with its name. Press to pet it. |
| Feed / Play / Bath / Sleep | Care keys, each showing that animal's own food or toy and a stat bar. |
| Status | Mood plus all four stat bars. |
| Choose Pet | Menu: animal, then breed (then a name when you switch animal). |
| Choose Name | Menu of 8 names for the current animal. |

## Build

Requires the .NET 10 SDK and Logi Plugin Service.

```
cd DeskPetPlugin/src
dotnet build
```

The build links the plugin into Logi Plugin Service and reloads it. To make an installable
package:

```
logiplugintool pack DeskPetPlugin/bin/Debug DeskPet.lplug4
```

## Code

- `DeskPetPlugin/src/Pet/PetSpecies.cs`: animals, breeds, foods, toys and names.
- `DeskPetPlugin/src/Pet/PetState.cs`: stats, moods, timers and saving.
- `DeskPetPlugin/src/Pet/PetArt.cs`: all drawing, done with shapes (no image files).
- `DeskPetPlugin/src/Actions/`: the keys and menus.
