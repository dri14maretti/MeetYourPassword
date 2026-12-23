# Follow-ups

Nothing here blocks daily use.

## Decisions for the maintainer

- **FU1 — Ratify the Constitution.** It was written with the first version. Read [`system_constitution.md`](system_constitution.md) and approve or change it.
- **FU2 — Backup.** The vault is a single file on one disk. If the disk dies, every password is lost. For now, copy `vault.db` by hand. Option: an "export copy" button.
- **FU4 — Password generator.** Not requested, so not built. It would be a small addition to the "Guardar nova senha" form.

- **FU10 — Article I of the Constitution names only the password types.** Sections 1.1 and 1.2 list `PasswordEntry` and `IPasswordEntryRepository`, not the new `Tip` and `ITipRepository`. No rule is broken. Changing the text needs the maintainer's approval.

## Known limits

- **FU5 — Descriptions are readable in the file.** Someone who copies it sees "Banco Itaú", but not the password. Encrypting them would need a master key to show the list.
- **FU11 — Tips are readable in the file.** Someone who copies it can read every tip and use them to guess keys. The application cannot detect a key written in a tip, because it does not know the keys.
- **FU6 — Secrets in memory.** .NET cannot reliably erase text from memory, and the interface needs text. Malware already running as your user could read a password while it is open. Byte arrays are erased.
- **FU7 — Clipboard after a crash.** The clipboard is cleared by the application. If Windows or Task Manager kills it within 30 seconds of a copy, the password stays there.
- **FU8 — Unsigned installer.** Fine on this computer. On others, Windows SmartScreen warns about an unknown publisher until the installer is signed with a certificate. The README explains this to people who download it. SignPath Foundation signs open source projects for free, if they accept the project.

## Engineering

- **FU9 — Automate the interface test round.** The round on the installed first version used a temporary script that is not in the repository.
