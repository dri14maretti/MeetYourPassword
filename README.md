# Meet Your Password

A free, open source password manager for Windows that works only on your computer. Every password is encrypted with its own key, and **the key is never stored**.

No account, no cloud, no telemetry: the application makes no network calls at all. The interface is in Brazilian Portuguese.

![An open password in dark mode](ai/testing/screenshots/1.1.0/open-dark.png)

> [!WARNING]
> If you forget the key of a password, that password is lost. There is no reset, no recovery code and no master key.

## How it works

1. You save a description, a password, and a key you make up, with at least 8 characters.
2. The key is used to encrypt the password, and is then forgotten. Not even a hash of it is kept.
3. To see the password, you type its key again. A wrong key simply fails to decrypt.

### Features

- Light and dark mode. It follows Windows until you choose one.
- Search, editing and deleting.
- An open password hides itself after 30 seconds, or when the window is minimized.
- A copied password is cleared from the clipboard after 30 seconds, and is marked to stay out of the Windows clipboard history and cloud sync.
- **Dicas** (tips): notes that help you remember your keys.

### Encryption

| Step | What is used |
| :--- | :--- |
| Turning the key into an encryption key | Argon2id, 64 MiB, 3 iterations, 4 lanes, random 16-byte salt |
| Encrypting the password | AES-256-GCM, random 12-byte nonce |
| Hiding the password's length | Padding to a multiple of 64 bytes |
| Preventing tampering | The entry id, format version and Argon2 cost are authenticated |

### What it does not protect

- **Descriptions and tips are stored readable.** Never write a password or a key in them.
- Malware already running under your Windows account could read a password while it is open.
- There is no automatic backup. See [Your data](#your-data).

The code has not had an independent security audit. Known limits are listed in [`ai/follow-ups.md`](ai/follow-ups.md).

## Install

You need 64-bit Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). It was tested on Windows 11. Administrator rights are not needed to install the application itself.

```powershell
git clone https://github.com/dri14maretti/MeetYourPassword.git
cd MeetYourPassword
powershell -ExecutionPolicy Bypass -File scripts\build-installer.ps1 -Install
```

This runs the tests, builds the installer into `artifacts\installer`, and installs the application. Then open the Start menu and type `meet your password` or `password manager`.

To update, close the application, run `git pull`, and run the last command again. To remove it, use Settings > Apps. Both keep your passwords.

## Your data

Everything is in one file: `%LOCALAPPDATA%\MeetYourPassword\vault.db`. To back it up, close the application and copy that file somewhere safe. You still need your keys to open what is inside.

## Development

```powershell
dotnet build MeetYourPassword.slnx -c Release -warnaserror
dotnet test MeetYourPassword.slnx -c Release

# Run with a separate vault, so your real one is never touched
dotnet run --project src/MeetYourPassword.Desktop -- --vault=C:\Temp\test-vault.db
```

| Project | Role |
| :--- | :--- |
| `src/MeetYourPassword.Domain` | Entities and business rules, no dependencies |
| `src/MeetYourPassword.Application` | Use cases and the interfaces they need |
| `src/MeetYourPassword.Infrastructure` | Encryption and SQLite storage |
| `src/MeetYourPassword.Desktop` | WPF interface |

The business rules do not depend on the interface. Another front end (web, mobile, command line) calls `AddVaultApplication()` and `AddVaultInfrastructure(path)`, initializes `VaultDatabase`, and uses `IPasswordVaultService`.

Contributions are welcome. Every change must follow the rules in [`ai/system_constitution.md`](ai/system_constitution.md).

## License

This project is open source under the [MIT License](LICENSE). You can freely use, copy, change and share it, including commercially, as long as you keep the copyright and license notice. It comes without any warranty.
