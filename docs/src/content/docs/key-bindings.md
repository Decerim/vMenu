---
title: "Key Bindings"
description: "The keys vMenu Enhanced uses by default, and how you and your players can change them."
---

Everything vMenu Enhanced puts on a key is a real FiveM key binding. Players can rebind any of them for themselves under **Settings, Key Bindings, FiveM** in the pause menu, and for some of them you can change the starting key for everybody with a convar.

## The defaults

| What it does                                              | Keyboard     | Controller             | Convar                                                                                              |
| --------------------------------------------------------- | ------------ | ---------------------- | --------------------------------------------------------------------------------------------------- |
| Open and close the menu                                   | `M`          | `Change camera button` | `vMenu.Enhanced.KeyBindings.MenuToggleKey` (for keyboard only, controller default can't be changed) |
| Turn noclip on and off                                    | `F2`         | not bound              | `vMenu.Enhanced.KeyBindings.NoClipToggleKey`                                                        |
| Turn the freecam on and off, hold to stay at the camera   | `F3`         | not bound              | `vMenu.Enhanced.KeyBindings.FreecamToggleKey`                                                       |
| Flip a helmet visor, held                                 | `F11`        | D-pad right            | none                                                                                                |
| Character creator auto camera                             | `N`          | right bumper           | none                                                                                                |
| Spawn vehicles inside or outside                          | `Delete`     | not bound              | none                                                                                                |
| Keep or replace the previous vehicle                      | `End`        | not bound              | none                                                                                                |

Noclip also uses `W`, `S`, `A`, `D`, `Q`, `Z`, `Left Shift`, `Left Ctrl` and `H` while it is switched on. Those are ordinary bindings too, so they show up in the same settings list.

The freecam has its own set of keys while it is on, listed on the [Filmmaker menu](/vmenu/enhanced/menus/filmmaker-menu/#keys) page.

## Changing a default

Put the convar in your `server.cfg` **before** the line that starts vMenu Enhanced:

```ini
setr vMenu.Enhanced.KeyBindings.NoClipToggleKey "F4"
ensure vMenu.Enhanced
```

Key names come from the [FiveM keyboard list](https://docs.fivem.net/docs/game-references/input-mapper-parameter-ids/keyboard/). These are keyboard only, there is no controller button to go with them.

:::caution[A default only applies to players who never changed it]
FiveM remembers each player's own choice and that choice always wins. Somebody who already rebound a key by hand keeps their key, and has to change it themselves.
:::

## The keys with no convar

The visor, auto camera and vehicle spawner keys have no convar and will not get one. They are personal comfort keys rather than something a server needs a say in, most defaults match GTA Online, and every player can move them in the pause menu.

- **Visor.** Some multiplayer ped helmets have a visor or gadget. Hold the key while on foot or on a motorcycle to flip it, just like GTA Online.
- **Auto camera.** Only does something while the character creator is open. It is the same switch as **Disable Auto Camera** at the top of the creator page, and the choice is remembered between sessions.
- **Vehicle spawner keys.** These two only do something while a vehicle spawner or saved vehicles menu is open, and only on a keyboard. `Delete` flips **Spawn Inside** between putting you in the car you just spawned and leaving you next to it. `End` flips **Replace Previous** between deleting the car you had and keeping it around, and it does nothing without the **Keep Previous Vehicle** permission. Both are the same switches as the checkboxes in the vehicle spawner menu, and what the keys are set to shows along the bottom of the screen.
