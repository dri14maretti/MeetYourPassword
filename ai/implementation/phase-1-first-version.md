# Phase 1 — First version

## Requirements

1. Save passwords, each with a description and its own encryption key.
2. Show a password only when its key is typed. The key is stored nowhere.
3. Runs locally, without users or accounts.
4. Business rules detached from the interface.
5. A sober, modern interface, installable and found in the Start menu.
6. A constitution that every review enforces.

## Decisions

| Topic | Decision | Why |
| :--- | :--- | :--- |
| Key storage | None, not even a hash (maintainer's choice) | AES-GCM already rejects a wrong key, so a hash would add nothing except something to attack |
| Key length | At least 8 characters (maintainer's choice) | Balance between safety and typing it every time |
| Language | Portuguese interface (maintainer's choice), English code | The interface is for Brazilian users, the code for any developer |
| Key derivation | Argon2id, 64 MiB, 3 iterations, 4 lanes | Second recommended option of RFC 9106. Makes guessing keys slow if the file is stolen |
| Encryption | AES-256-GCM | Built into .NET, and detects altered data |
| Storage | One SQLite file | No server, safe writes, one file to back up |
| Interface | WPF with its own theme | Native, and enough for this design without a browser engine |
| Installer | Per-user MSI built with WiX 5 | No administrator rights, listed in Settings > Apps, upgrades in place. WiX 6 and later ask some users for a fee |
| .NET runtime | Shipped inside the application | Keeps working if the installed .NET changes |

## Added beyond the request

Small things a password manager needs to be safe or usable: automatic hiding, clipboard clearing, search, editing, and deleting.
