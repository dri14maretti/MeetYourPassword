# Meet Your Password

A free, open source password manager for Windows that works only on your computer. Every password is encrypted with its own key, and **the key is never stored**.

No account, no cloud, no telemetry: the application makes no network calls at all. The interface is in Brazilian Portuguese.

![Passwords grouped in folders, with one open in dark mode](docs/screenshot.png)

> [!WARNING]
> If you forget the key of a password, that password is lost. There is no reset, no recovery code and no master key.

## How it works

1. You save a description, a password, and a key you make up, with at least 8 characters.
2. The key is used to encrypt the password, and is then forgotten. Not even a hash of it is kept.
3. To see the password, you type its key again. A wrong key simply fails to decrypt.

### Features

- Light and dark mode. It follows Windows until you choose one.
- Folders to group passwords, if you want them. Drag a password into a folder, to another one, or back out. A folder has no key: each password keeps its own.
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

- **Descriptions, folder names and tips are stored readable.** Never write a password or a key in them.
- Malware already running under your Windows account could read a password while it is open.
- If Windows or the Task Manager kills the application within 30 seconds of a copy, the password stays on the clipboard.
- There is no automatic backup. See [Your data](#your-data).

The code has not had an independent security audit.

## Install

You need 64-bit Windows. The application was tested on Windows 11. There are two ways to install it, and both give you the same application:

| | Download the installer | Build it yourself |
| :--- | :--- | :--- |
| **Best for** | Anyone who just wants to use it | Developers, or anyone who wants to check the code first |
| **You need** | Nothing else, .NET is included | Git and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) |
| **What you trust** | That the published file was built from this code | The code you can read, compiled on your own computer |
| **Windows warning** | Likely, because the installer is not signed | Normally none |
| **To update** | Download and run the new version | `git pull` and build again |

The application itself needs no administrator rights to install.

### Download the installer

1. Open the [latest release](https://github.com/dri14maretti/MeetYourPassword/releases/latest) and download the `.msi` file.
2. Run it. Windows may say that it protected your PC, because the publisher is unknown. To continue, choose **More info**, then **Run anyway**.

To check that the download is intact, run this in the folder where you saved it and compare the result with the SHA-256 on the release page:

```powershell
Get-FileHash *.msi
```

### Build it yourself

```powershell
git clone https://github.com/dri14maretti/MeetYourPassword.git
cd MeetYourPassword
powershell -ExecutionPolicy Bypass -File scripts\build-installer.ps1 -Install
```

This downloads the libraries, compiles the code, runs the tests, builds the installer into `artifacts\installer`, and installs the application.

### After installing

Open the Start menu and type `meet your password` or `password manager`. Close the application before updating it. To remove it, use Settings > Apps. Updating and removing both keep your passwords.

## Your data

Everything is in one file: `%LOCALAPPDATA%\MeetYourPassword\vault.db`. To back it up, close the application and copy that file somewhere safe. You still need your keys to open what is inside.

A new version may upgrade this file the first time it opens it, and older versions then refuse to open it. Updating from version 1.1.0 or older does this, to add folders, so make a copy first.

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

The libraries included in the installer have their own licenses, listed in [`THIRD-PARTY-NOTICES.txt`](THIRD-PARTY-NOTICES.txt).
