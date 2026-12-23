# Phase 2 — Tips and dark mode (1.1.0)

## Requirements

1. A "Dicas" section where the user registers tips about their keys.
2. A tip has a "Descrição" and a "Dica", nothing else, and is not tied to a password.
3. Tips are written only by the user and never contain a key.
4. A dark mode.

## Decisions

| Topic | Decision | Why |
| :--- | :--- | :--- |
| Constitution | Amendment 1, approved by the maintainer | Article II did not allow hints or other readable text |
| Tip storage | Readable, in a `tips` table with only an id, a description and a text | Encrypting them would need a key to read a tip about a key |
| Vault schema | Version 2. Version 1 is upgraded when first opened | Existing passwords are kept. Version 1.0.0 refuses an upgraded vault |
| Use cases | Added to `IPasswordVaultService` | Article I, Section 3: front ends call only that interface |
| First mode shown | The one Windows uses, until the user picks one | Matches the rest of the computer |
| Remembering the mode | `theme.txt` beside the vault | It belongs to this interface, not to the vault |
| Colors | `Palette.Light.xaml` and `Palette.Dark.xaml` with the same keys | A test fails if they differ or if a color cannot change while running |
