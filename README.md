# Growing Up

A VR experience for Meta Quest, made for the Interaction Models course.

You walk through one forest at two ages: first as a tiny child, then as an adult. The forest itself never changes. Only the player changes: body size, movement, and how the world looks and sounds.

> *The forest didn't change. Growing up did.*

## The story

**As the child (60 cm tall, "Magic" perception: warm colours, bloom, sparkles, butterflies, playful sounds)**
1. **Intro:** the front door shuts behind you and your mother calls "Go have fun, don't be late!"
2. **The log:** it's too high to jump. Push a rock against it, jump onto the rock, then climb over.
3. **The river:** walk a little way to the right along the bank and hop across the stepping stones. If you fall in, you go back to the bank.
4. **The bush tunnel:** crouch and crawl through the low tunnel.
5. **The fairy ring:** pick a glowing berry and bring it to your mouth to eat it.

There are also side quests you can do whenever you like: touch the glowing mushrooms, and pick a dandelion and blow it.

**Growing up:** eating the berry turns you into an adult over a few seconds. The light dims, voices echo and the magic fades.

**As the adult (1.8 m tall, "Grey" perception: desaturated, fog, muffled sounds, sunset, owls)**
1. **The bush:** pull the branches aside to get through.
2. **The river:** the water has risen over the stones. Drop logs into the river to build a bridge.
3. **Mosquitoes:** swat them away from your face.
4. **The log:** now you can just jump over it.
5. **The house:** it is old and moldy. Pick up the teddy bear and choose: go back to your childhood, or stay.

## Controls (Quest controllers)

| Action | Input |
|---|---|
| Move | Left thumbstick |
| Turn | Right thumbstick |
| Crouch (crawl, reach low) | Press the right thumbstick |
| Jump | A |
| Grab / carry / drag | Grip (hold) |
| Eat a berry / blow a dandelion | Bring it to your mouth |
| Ending choice | A = yes, B = no |

## Debug (editor / simulator)

With the Game view focused:

| Key | What it does |
|---|---|
| `1`–`8` | Jump to a story step (1 Intro, 2 Log, 3 River, 4 Bush Tunnel, 5 Berries, 6 Growing Up, 7 Adult Return, 8 Ending) |
| `N` | Complete the current step |
| `G` (or the left Menu button) | Toggle between child and adult |
| `Y` / `N` | Answer the ending question |

In the Meta XR Simulator, move with the simulated **thumbstick**. The headset-movement keys move only the camera, not the body, so the game never sees you reach the log, the river or the bush.

## Tech

- **Engine:** Unity 6.6 (6000.6.6f1), URP.
- **Meta XR:** Meta XR All-in-One SDK with Building Blocks: Camera Rig (OVRCameraRig), Controller Tracking, Grab Interaction and Locomotion. It does not use the XR Interaction Toolkit.
- **Scene:** `Assets/Scenes/Forest.unity`.
- **Age values:** `Assets/_Project/Settings/AgeSettings.asset` holds every age-dependent value in one ScriptableObject with a Child and an Adult profile: scale, eye height, speed, jump, perception volume, audio and music.
- **Changing age:** only the player rig is scaled (0.333 for the child, 1.0 for the adult). The environment is never scaled or swapped.

### Project layout

```
Assets/_Project/
  Scripts/Age/           AgeController, AgeSettings, body, Quest performance
  Scripts/Story/         StoryManager (step order), intro, growing up, ending, hints, subtitles
  Scripts/Interactions/  log + rocks, river, bush tunnel, berries, dandelions, mushrooms, bridge, mosquitoes, teddy
  Scripts/Perception/    glow, critters, procedural audio, random calls, screen overlay
  Scripts/World/         house door
  Editor/                builders that generated the world, house and interactions
  Audio/                 sounds; see Audio/README.txt for every audio slot and placeholder
  Settings/              AgeSettings and the URP Volume profiles (VP_Magic, VP_Grey)
```

## Build to the headset

1. Connect the Quest over USB-C with Developer Mode on, and allow USB debugging in the headset.
2. Go to **File → Build Profiles → Meta Quest**, make sure it is the active profile, and select the headset under **Run Device**.
3. Click **Build And Run** and save the `.apk`. It installs and starts on the headset. Later, you can find it under **Library → Unknown Sources**.

## Credits

Third-party assets and sounds are listed in `Assets/_Project/CREDITS.txt`.
