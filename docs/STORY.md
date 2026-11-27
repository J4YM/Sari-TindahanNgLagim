# Story: SARI

This is the team's story outline as given by the game's author. Anything marked **Open** is not decided yet.
**SPOILERS:** this file contains the ending.

## Premise

The player is **Berto**, the grandson of **Lola Sari**. Lola Sari ran the neighborhood sari-sari store, and Berto is
her successor. He takes over the store and serves customers at night, from late evening until morning.

## What the player believes (nights 1 to 5)

- Why does the store open only at these hours? The player does not know at first.
- Over the following nights it is revealed what the store really is.
- **Lola Sari was an albularyo** (a traditional folk healer). The store was a front. Her real work was banishing
  demons and evil spirits that come to the store at night disguised as customers.
- Lola Sari died of old age.
- Berto continues her job and business. Her bestiary is **her journal** of the creatures she faced.

## The twist (the last scene, after the final night)

- The demon Lola Sari failed to banish is **Berto himself. He is a Bakunawa.**
- It is revealed in the last scene: Berto's **mother calls him** while he slowly transforms into the Bakunawa.
- This is why it is always night: **he swallowed the sun**.
- The scene points toward an **Endless Mode**, where he tries to become human again.

## Decisions

| Question | Decision |
| --- | --- |
| Sun or moon? | **Keep "he swallowed the sun".** In the folklore it is also uncertain whether the Bakunawa ate the sun or the moon. |
| The three endings (Good, Bad, Secret) | **Keep them as they are**, chosen by lives and accuracy. The last scene plays before them. |
| Do banished creatures feed or weaken the Bakunawa? | **No.** There is no link. |
| Hints before the end | **Some kids just go away scared.** A child customer arrives, looks at Berto, and runs off. No sale, no penalty, no explanation. |
| Is Lola Sari heard or seen elsewhere? | **Yes: an opening scene at the start of the game, all dialogue and her voice over a black screen.** |
| Endless Mode: how does he become human? | **By banishing a total of 50 monsters.** |
| Final title | **SARI** (the game title on the main menu is just that one word). |

## How the story fits the game

| Game element | Story reading |
| --- | --- |
| The player | Berto, running the store for his grandmother |
| Serving customers through the grille | The store business, the cover |
| Spotting and refusing creatures | The albularyo work, handed down |
| The taped night-rule notes | Lola Sari's notes, left for Berto (shown as a card at the start of each night) |
| The bestiary | **Lola Sari's journal** of the creatures she faced |
| The opening scene | Lola Sari's voice over black: she leaves the store to Berto |
| The scared kids | The only hint before the end: children sense something about him |
| The final scene | The reveal: Berto is the Bakunawa |
| Endless Mode | Berto tries to become human again: 50 banished monsters |

## Written in the game so far

These are **first drafts by the programmer, for the author to rewrite**. The words are in
`Assets/Scripts/Editor/UiStrings.cs` (keys starting `story.`) and the order of the lines is in
`Assets/Scripts/Localization/StoryScript.cs`.

- The opening scene (Lola Sari).
- The last scene (Berto's mother calls him, he becomes the Bakunawa).
- The scene when Berto becomes human again at 50 banished monsters.
- Lola Sari's notes are the existing night rule texts on each Night asset (also drafts).

## Open

- The exact words of all the scenes above.
- Lola Sari's voice: who records it, and in which language (Filipino, English, or both)?
- Endless Mode: how hard does it get, and does anything change as the count goes up?
- Do the scared kids get a spoken or written line (for example "Layas!" or a gasp), or only the log message?
