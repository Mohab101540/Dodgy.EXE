# Dodgy.EXE

Dodgy.EXE is a 3D arcade survival game for Android and PC. Dodge traffic in City, avoid sandworms in Desert, fight the jet stream in Sky Base and survive meteor showers in Lava Core. The campaign spans **12 levels across four worlds**, each ending with a boss.

Game Design (DMVR504), Fall 2026, ESLSCA University. Instructor: Dr. Arafa Taher.

## Run the campaign

1. Clone the repository and open the project in Unity Hub with Unity **6000.3.20f1**.
2. Open [the main menu scene](Assets/_Recovery/0%20%281%29.unity) at `Assets/_Recovery/0 (1).unity`.
3. Press Play in Unity, choose **Play** in the game menu and select an unlocked level. New players start at **1-1 First Steps**.

For Android, switch the build target to Android, use landscape orientation, build an APK and install it on your phone.

## Open a map in Unity

In the Project window, open **Assets → Scenes**, double-click a map and press Play. This starts the world's first level immediately, even if the world is locked in the campaign. Direct play keeps collected orbs and best scores. It skips campaign unlocks and level completion rewards.

| Scene | Level 1 | Level 2 | Level 3 (boss) |
|---|---|---|---|
| [City](Assets/Scenes/City.unity) | First Steps (150) | Rush Hour (200) | Scrap King (300) |
| [Desert](Assets/Scenes/Desert.unity) | Dune Patrol (220) | Sandstorm (260) | Sand Tyrant (340) |
| [Sky Base](Assets/Scenes/SkyBase.unity) | Cloud Deck (260) | Air Raid (300) | Warlord (380) |
| [Lava Core](Assets/Scenes/LavaCore.unity) | Heat Wave (300) | Meltdown (340) | Magma Titan (420) |

Numbers in parentheses are the scores needed to clear each level. The campaign uses these same four scenes. Edit the scene to change a map's layout, or select a [level asset](Assets/Levels) in the Inspector to adjust its target score, throw speed, projectile types, hazards, boss timing and orb reward.

## Background music

City and Desert (worlds 1 and 2) use the new arcade track, `Dodge_Arcade_Music.mp3`. Sky Base and Lava Core (worlds 3 and 4) use the original `music.wav`, which also plays in the main menu.

## Controls

The on-screen **FLIP** and **Pause** buttons appear only during active gameplay in the Android app. On PC and in Unity Play Mode, use **Space** to backflip and **Esc** to pause or resume. The buttons stay hidden in the Editor even when Android is the selected build target.

| Action | PC and Unity Editor | Android app |
|---|---|---|
| Move left / right | A / D or arrow keys | Swipe left or right |
| Backflip | Space, W or Up | FLIP button |
| Pause | Esc | Pause button (top right) |
| Menus | Mouse click | Tap |

## How to play

- **Survive to the target score.** Your score rises over time. Each green orb adds 25 points and one shop orb. On boss levels, stay alive until you reach the target.
- **Watch the warnings.** Aim lines and landing circles show incoming attacks. Shots can split, bounce, curve or home in on you. A backflip clears low shots, but you can still get hit in the air.
- **Learn each map.** Watch for falling pianos in City, sandworms in Desert, orbital lasers in Sky Base and fire geysers in Lava Core.
- **Unlock the next level.** Clear a campaign level to earn orbs and open the next challenge. The first clear pays double. Progress and best score are saved locally.

## Shop

Spend orbs on character skins in the main menu. Choose from Classic, Pirate, Mummy, Knight, Pilot, Robot, Skeleton, Ninja, Astronaut and Magma Golem.

## Gameplay video

[Download the full gameplay demo (MP4, 6 min 31 sec)](https://github.com/Mohab101540/Dodgy.EXE/releases/tag/gameplay-final-2026) to see all four worlds and the final Magma Titan encounter.

## Team

| Member | ID | Area |
|---|---|---|
| Vincent Sakr | 242500153 | Gameplay and models |
| Mohab Mohamed | 242500568 | Core scripts, menus and shop |
| Zein Eldin Amr | 242500413 | Android, HUD and testing |
| Anthony Edward | 242500465 | Arena and environment |

## Credits

- "Low Poly Lava Fighting Arena/Stage" by Umar (@123umar123), [Sketchfab](https://sketchfab.com/3d-models/low-poly-lava-fighting-arenastage-6c9918fa61014829ab10048aa6c3171b), CC BY 4.0. Modified with colliders, background, walls and lighting.
- Built with Unity 6000.3.20f1 and Blender.
- The player, enemy and boss models were generated with AI tools (ChatGPT, Gemini, Claude).
