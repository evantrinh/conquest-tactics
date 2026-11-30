# UI mockups

Open `battle.html` or `menu.html` in a browser. Edit the CSS, refresh, and repeat. Nothing here is used by the game.

The buttons under the battle screen switch states. `battle.html#enemy`, `#aim`, `#victory`, `#defeat` and `menu.html#levels` open a state directly.

## Where each file goes in Unity

| Mockup | Unity |
|---|---|
| `theme.css` | `Assets/UI/Shared/Theme.uss`, `Widgets/HpBar`, floating numbers in `AttackFeedback` |
| `battle.css`, `battle.html` | `UI/Battle`, `UI/UnitCard`, `UI/ActionFan`, `Widgets/UnitChip`, `Widgets/SkillRing`, `Widgets/Pips` |
| `menu.css`, `menu.html` | `UI/Menu` |
| Pause, victory and defeat in `battle.html` | `UI/Battle/BattleOverlay.cs` |
| `board.js` | Nothing. It fakes a battlefield |

Class names match the USS class names where the element already exists. The stage is 1280 by 720, the reference resolution in `PanelSettings`, so pixel values carry over.

## Rules that keep a mockup translatable

Unity's USS is a subset of CSS. Stay inside it:

- Layout with flexbox or absolute positions. No grid and no `gap`.
- No `box-shadow`, gradients, filters or blur.
- No `::before`, `::after` or `:nth-child`. Use a real element and a class.
- No `text-transform`. Type capitals in the markup.
- `rotate`, `translate`, `scale`, `opacity` and `border-radius` are fine.

These need a small custom element in Unity, so use them on purpose:

- `clip-path: polygon(...)`: one Painter2D element that draws any polygon covers every shape.
- `skewX`: drawn as the same polygon element.
- Hatching, arcs and the skill ring: Painter2D.
- The floating-number outline: `-unity-text-outline`.

## Fonts

- **Cinzel Bold** for names, titles, buttons and the floating numbers. Roman inscription capitals, which reads as old without being hard to read.
- **Barlow Condensed** for numbers and body text.

Both are free under the SIL Open Font License. They load from Google Fonts here, and the game's copies are in `Assets/UI/Fonts/`.

## Stars

One for winning, one for losing no ally, one for winning within 8 turns. The best result per level is kept.

## Colour meanings

| Colour | Means |
|---|---|
| Blue | Your side |
| Red | Enemy |
| Gold | Action points and anything ready to act |
| Teal | Skill points |
| Green, orange | HP, low HP |
| Paper against ink | Separates a heading or the main choice from details |
