# THE CONSTITUTION OF MEET YOUR PASSWORD

> **Preamble**
>
> We the Architects, Engineers, and Artificial Coding Agents of **Meet Your Password**, in Order to keep every password unreadable without its key, keep the business rules independent of any interface, and keep the application simple enough to be trusted, do ordain and establish this Constitution for the `MeetYourPassword.slnx` repository.

Every review checks a change against every Article below.

---

## ARTICLE I — Architecture

### Section 1. The Layers

The solution runs on **.NET 10** under Clean Architecture:

1. **Domain (`src/MeetYourPassword.Domain`)**: the `PasswordEntry` entity, the `EncryptedSecret` value object and the rules of Article III. Pure C#.
2. **Application (`src/MeetYourPassword.Application`)**: the use cases (`IPasswordVaultService`), the DTOs, and the abstractions the infrastructure implements (`ISecretCipher`, `IPasswordEntryRepository`).
3. **Infrastructure (`src/MeetYourPassword.Infrastructure`)**: encryption (`Security/`) and SQLite storage (`Persistence/`).
4. **Desktop (`src/MeetYourPassword.Desktop`)**: the WPF interface and the composition root (`App.xaml.cs`).

### Section 2. The Dependency Rules

Enforced by `MeetYourPassword.ArchitectureTests`:

1. `Domain` references no project and no NuGet package.
2. `Application` references only `Domain` and interface-only `Microsoft.Extensions.*.Abstractions` packages.
3. `Infrastructure` references only `Application` (and `Domain` through it).
4. A front end uses `Infrastructure` only in its composition root.
5. `Domain`, `Application` and `Infrastructure` never target Windows or reference a user interface framework.

### Section 3. Replaceable Front Ends

1. A front end calls `IPasswordVaultService` and nothing deeper. A new one must be possible without changing the three inner layers.
2. No business rule lives in a front end. Checking that two typed keys match is interface behaviour, not a business rule.
3. The core reports a broken rule as a `VaultRule` code, never as text for the user. Each front end translates the codes into its own language.

### Section 4. Code

1. Entity properties have no public setters. Constructors validate everything; state changes only through methods.
2. DTOs are immutable `record` types and never expose a domain entity.

---

## ARTICLE II — Secrets

This Article outranks every other Article and every feature request.

1. **The key is never stored.** Not in plain text, not encrypted, not hashed, not as a check value, on disk or anywhere else. The only test of a key is trying to decrypt with it. The user may write tips under *Dicas* (Article III, Section 10). The application never creates a tip, never fills one in from a key, and never links one to an entry.
2. **There is no recovery.** No master key, back door, recovery code or reset may exist. An entry whose key is forgotten can only be deleted, and the interface must say so where the key is chosen.
3. **Passwords are stored only encrypted.** Entry descriptions, folder names and tips are the only user text stored readable, and the interface must say so where they are typed.
4. **One key per password.** Each entry is encrypted on its own, with its own salt. Opening one entry never opens another, even when the user reuses a key.
5. **Secrets never leave the process** except through the clipboard, at the user's request (Article IV). They never appear in logs, exception messages, `ToString()` output, window titles, file names or command lines.
6. **No network.** The application makes no network call of any kind. This includes telemetry, update checks and crash reports.
7. **Byte arrays holding a key or a password are zeroed after use.** Secrets are referenced for as short a time as possible.

---

## ARTICLE III — Business Rules

1. An entry has a description, an encrypted password, a creation time and an update time. Times are UTC. An entry may be in one folder, or in none.
2. **Description**: required, trimmed, at most 120 characters. It need not be unique.
3. **Password**: required, at most 1024 characters, stored exactly as typed, including spaces at the ends.
4. **Key**: at least 8 characters when it is chosen, and not only spaces. The minimum is not checked when unlocking, so raising it never locks an older entry.
5. **Key comparison** is exact: letter case, accents and spaces count. Only the Unicode form is normalized (NFC), so the same letters typed on another keyboard still match.
6. **Changing the description** needs no key. **Changing the password or the key** needs the current key, and a wrong one changes nothing at all.
7. **Deleting** needs a confirmation but no key, so entries with a forgotten key can be removed.
8. A wrong key and damaged data give the same error, because they cannot be told apart.
9. The application has no users, accounts or sign-in.
10. **Tip**: a tip has a description (required, trimmed, at most 120 characters) and a text (required, at most 500 characters), and nothing else. It must never contain a key, and the interface must say so where it is typed. Deleting one needs a confirmation.
11. **Folder**: a folder has only a name (required, trimmed, at most 60 characters, unique ignoring letter case). Folders do not contain other folders. Moving an entry needs no key. Deleting a folder needs a confirmation and never deletes an entry: its entries go back to the main list.

---

## ARTICLE IV — Behaviour of a Front End

1. A revealed password hides itself after at most **30 seconds**, and at once when the user hides it, opens another entry, or minimizes or closes the window.
2. The typed key is cleared as soon as it opens the entry.
3. A copied password is removed from the clipboard after at most **30 seconds** and when the application closes, unless something else was copied since. It must be excluded from clipboard history and cloud sync.
4. Key and password fields are masked by default.
5. An unexpected error shows its type only, never its message.
6. The interface is in **Portuguese (`pt-BR`)**, sober and simple, usable with only the keyboard, and has names for screen readers.

---

## ARTICLE V — Encryption Format

1. Only algorithms from .NET's `System.Security.Cryptography` and an established Argon2 library are used. Nobody writes their own.
2. **Format 1**: the key, in NFC and UTF-8, goes through **Argon2id** (64 MiB, 3 iterations, 4 lanes, 16-byte random salt) to give a 256-bit key for **AES-256-GCM** (12-byte random nonce, 16-byte tag).
3. The entry id, format version and Argon2 cost are authenticated with the password, so a secret cannot be moved to another entry or have its cost altered.
4. Passwords are padded to a multiple of 64 bytes, so the file does not reveal their exact length.
5. Salt and nonce are new and random (`RandomNumberGenerator`) on every encryption.
6. **A published format is frozen.** A change needs a new format version, and every older version stays readable. The test with the independently generated vector must never be edited to make it pass.
7. The Argon2 cost may be raised for new entries, never lowered.

---

## ARTICLE VI — Storage and Installation

1. The vault is one SQLite file, `%LOCALAPPDATA%\MeetYourPassword\vault.db`. It holds everything needed to read it except the keys.
2. The schema version is in `PRAGMA user_version`. A schema change raises it and migrates existing vaults without losing entries. A vault from a newer version is refused, not modified.
3. `PRAGMA secure_delete` stays on, so replaced and deleted data is overwritten.
4. Installing, upgrading and uninstalling never delete or change the vault.
5. The installer is per user and needs no administrator rights. Its `UpgradeCode` never changes.
6. No vault file is ever committed to the repository.

---

## ARTICLE VII — Testing and Definition of Done

1. The suites and their rules are in [`testing/testing-standards.md`](testing/testing-standards.md).
2. A change is done when:
   * `dotnet build MeetYourPassword.slnx -c Release -warnaserror` gives zero errors and zero warnings;
   * `dotnet test MeetYourPassword.slnx -c Release` passes completely;
   * a new rule, error or secret-handling path has a test;
   * the review checklist in [`AGENTS.md`](AGENTS.md) was answered.
3. Tests never touch the real vault.

---

## ARTICLE VIII — Quality

1. Keep it simple. A feature that is not needed is not added.
2. Every new NuGet package needs a reason, because every package can see the secrets.
3. Code, comments and commits are in **English**. Commits are Conventional Commits in the imperative, one concern each.
4. Nullable reference types stay enabled.

---

## ARTICLE IX — Amendments

Only the human maintainer may amend this Constitution. An AI agent that finds a conflict between a request and this Constitution stops before writing code and presents a Constitutional Amendment Proposal.

| Amendment | Date | Summary |
| :--- | :--- | :--- |
| — | 2026-12-23 | First version, written with the application. Awaiting the maintainer's review. |
| 1 | 2026-12-23 | Allowed user-written tips (*Dicas*): Article II, Sections 1 and 3; Article III, Section 10. Approved by the maintainer. |
| 2 | 2026-12-23 | Allowed folders for entries: Article II, Section 3; Article III, Sections 1 and 11. Approved by the maintainer. |
