# Subnautica 2: setup guide

**English** • [Čeština](subnautica2_cs.md)

Play Subnautica 2 in English and see the translation only when you need it. Works the same for the Steam and Epic versions. The example uses Czech, the language with a community translation; other languages use machine translation.

You need 64-bit Windows 10 (2004) or 11.

## 1. Get the program
1. Download `RSTGameTranslation-Learning-….zip` from the [latest release](https://github.com/jiri-ops/RSTGameTranslation-Learning/releases/latest).
2. Extract the whole zip somewhere you can write to, such as Documents, not into Program Files.

The program is not digitally signed, so Windows may show a warning when you first run `rst.exe`.

## 2. Prepare Windows
Add English in *Settings → Time & language → Language & region → Add a language → English (United States)*, including text recognition and text-to-speech. The program tells you if one of them is missing.

## 3. Set the languages
1. Run `rst.exe`. In the main window, choose **English** as the source language and your language as the target language.
2. Open **Settings → Translation**, choose **Firefox Translations** and click **Download** to get the offline model. For English → Czech it is already included. The model translates texts the community translation does not have.

## 4. Add the community translation (Czech, optional)
1. Download it from [Komunitní překlady](https://komunitni-preklady.org/preklad/subnautica-2). Authors: NeonFox Loc (FireFOXX, Matrixcz, Hermes).
2. Copy `Subnautica2-Windows_P.pak` into `Learning\Packs\subnautica2\cs\` next to `rst.exe`. Create the `cs` folder if it is not there. The `.ucas` and `.utoc` files are not needed.

The files belong to their authors, so please do not share them further. The website may warn that the translation does not match the current game version. That concerns installing it into the game; here, texts that have changed are simply translated by machine.

## 5. Set up the game
- Set the game language to **English**.
- Use a **window** or a **borderless window**, not exclusive fullscreen.
- **Do not install the community translation into the game.** If it is already there, move these three files out of the game's `Subnautica2\Content\Paks` folder: `Subnautica2-Windows_P.pak`, `.ucas` and `.utoc`. In Steam, right-click the game and choose *Manage → Browse local files* to find it.

## 6. Play
Leave `rst.exe` running; the Start button is not needed. In the game, press **F8**:

| Press | What happens |
|---|---|
| 1st | The screen freezes and the English texts stand out. Try to read them. Click a text to hear it and see its translation. |
| 2nd | Everything is translated: white from the community, yellow by machine. |
| 3rd, or **Esc** | Back to the game. |

Only the picture freezes, **the game may keep running**. Use F8 in a safe place. The key can be changed in **Settings → HotKeys**.

## Problems
| Problem | What to do |
|---|---|
| Everything is yellow | The community `.pak` was not found; check step 4. |
| Some texts have no translation | Download the offline model, step 3. |
| "Windows cannot read this language yet" or no voice | Add English in Windows, step 2. |
| The picture is black or the game minimizes | Switch the game to a borderless window. |
| The texts are already in Czech | The translation is still installed in the game, step 5. |

*Text recognition and translation were tested on screenshots of the game, not yet over the running game. If something does not work, please [open an issue](https://github.com/jiri-ops/RSTGameTranslation-Learning/issues).*
