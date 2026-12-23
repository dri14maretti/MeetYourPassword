# AGENTS.md — Mandatory Operating Protocol for AI Coding Agents

This file applies to **every task** in Meet Your Password.

## 1. The Constitution is binding

[`system_constitution.md`](system_constitution.md) is the **Supreme Law of this repository**. Read it in full before your first action, comply with every Article, and never edit it without explicit human approval.

If a request conflicts with it, stop before writing code and present a **Constitutional Amendment Proposal**: the Article, the conflict, a compliant alternative, and the proposed amendment. Wait for approval.

## 2. Review checklist

Answer these on every change:

1. Could a key, or anything derived from one, reach the disk, a log, an error message or `ToString()`? (Article II)
2. Does a business rule sit outside `Domain` or `Application`? (Article I)
3. Can vaults saved by the previous version still be opened? (Articles V and VI)
4. Is every secret on screen or on the clipboard still limited in time? (Article IV)
5. Is there a new package or any network access? (Articles II and VIII)
6. Does every new `VaultRule` have a Portuguese message and a test? (Article III)

## 3. Definition of Done

Article VII. Open items go to `local-notes/follow-ups.md`, which git ignores, so it exists only on the maintainer's computer.

## 4. Common commands

```powershell
dotnet build MeetYourPassword.slnx -c Release -warnaserror
dotnet test MeetYourPassword.slnx -c Release

# Run against a throwaway vault. Never test on the real one.
dotnet run --project src/MeetYourPassword.Desktop -- --vault=C:\Temp\test-vault.db

# Test, build the installer into artifacts\installer, and install it
powershell -ExecutionPolicy Bypass -File scripts\build-installer.ps1 -Install
```

To release a new version, raise `Version` in `Directory.Build.props` and run the last command.
