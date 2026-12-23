# Testing report — first version (1.0.0)

**Date**: 2026-12-23. **Result: everything passed.** The 20 test passwords were deleted afterwards and the vault is empty.

| What | Result |
| :--- | :--- |
| Automated tests (`dotnet test`) | 71 of 71 passed |
| Checks on the installed application | 77 of 77 passed |
| Build | 0 errors, 0 warnings |

The installed application was tested through its real interface: a script filled the fields and pressed the buttons, on the same vault you will use.

## The 20 test passwords

Each one was opened with its own key, and the text had to match character by character. Each was also tried with another entry's key, which had to be refused.

| Description | What it tries | Password length | Right key opens it | Wrong key refused |
| :--- | :--- | ---: | :--- | :--- |
| Gmail pessoal | accents and symbols | 14 | Pass | Pass |
| Outlook trabalho | classic password | 13 | Pass | Pass |
| Banco Itaú | digits only | 12 | Pass | Pass |
| Banco Nubank | key with hyphens | 12 | Pass | Pass |
| Cartão São João | spaces inside | 19 | Pass | Pass |
| Netflix da família | symbols | 11 | Pass | Pass |
| Spotify | accents in the key | 16 | Pass | Pass |
| GitHub | access token | 17 | Pass | Pass |
| Wi-Fi de casa | single and double quotes | 22 | Pass | Pass |
| Servidor SQL | SQL injection text | 34 | Pass | Pass |
| XML e HTML | markup and escape characters | 23 | Pass | Pass |
| Espaços nas pontas | spaces at both ends of password and key | 21 | Pass | Pass |
| Um caractere só | shortest password | 1 | Pass | Pass |
| Oito é o mínimo | key with exactly 8 characters | 13 | Pass | Pass |
| Emoji e ideogramas | emoji and ideograms in both | 13 | Pass | Pass |
| Senha gigante | longest password | 1024 | Pass | Pass |
| Chave gigante | key with 480 characters | 13 | Pass | Pass |
| Mesma senha A | same password as B, other key | 12 | Pass | Pass |
| Mesma senha B | same password as A, other key | 12 | Pass | Pass |
| Chave repetida | same key as Gmail pessoal | 14 | Pass | Pass |

## Everything else

All of these passed.

| Area | Check | Detail |
| :--- | :--- | :--- |
| First start | Empty vault shows the welcome screen |  |
| Business rules | Key with 5 characters refused |  |
| Business rules | Key with 7 characters refused |  |
| Business rules | Different key confirmation refused |  |
| Business rules | Blank description refused |  |
| Business rules | Description with 121 characters refused |  |
| Business rules | Empty password refused |  |
| Business rules | Password with 1025 characters refused |  |
| Business rules | Nothing was stored by the refused attempts |  |
| Create | 20 passwords created, all in the list | 20 in the list |
| Almost-right keys | Key 'Girassol amarelo' refused | right key: 'girassol amarelo' |
| Almost-right keys | Key 'girassol amarelo ' refused | right key: 'girassol amarelo' |
| Almost-right keys | Key 'girassolamarelo' refused | right key: 'girassol amarelo' |
| Almost-right keys | Key 'girassol amarel' refused | right key: 'girassol amarelo' |
| Almost-right keys | Key without its accents refused |  |
| Almost-right keys | Empty key refused |  |
| Vault file | No password or key readable in the file |  |
| Vault file | Control: descriptions are readable, so the search works |  |
| Search | "SAO joao" finds "Cartão São João" |  |
| Search | No result shows a message |  |
| Edit | Rename without a key, password intact |  |
| Edit | New password with wrong current key refused |  |
| Edit | Password changed, key kept |  |
| Edit | Key changed: old key refused, new key opens |  |
| Privacy | Minimizing hides the password |  |
| Clipboard | Copy puts the exact password on the clipboard |  |
| Clipboard | Marked to stay out of Win+V history and cloud sync |  |
| Privacy | Password hides itself after 30 s | hidden about 30 s after opening |
| Clipboard | Clipboard cleared after 30 s |  |
| Clipboard | Closing the app clears a copied password |  |
| Installer | Uninstall removes the app and keeps the vault |  |
| Installer | Installs again |  |
| Restart | All 20 passwords open after uninstall, reinstall and restart | 20 of 20 |
| Delete | "Manter senha" keeps the entry |  |
| Delete | All 20 test passwords deleted one by one | 0 left |
| Delete | Welcome screen is back |  |
| Delete | Deleted descriptions are erased from the file too |  |

Opening a password takes about a tenth of a second. That delay is deliberate: it makes guessing keys slow for someone who steals the file.

## Is the encryption right?

- A password encrypted by a **separate implementation** (Python) was opened correctly by this application, so the encryption follows the standards and not only itself.
- The vault file was searched for all the test keys and every password with 6 or more characters. None was found. The same search did find a description, which proves the search works.

## Problems found and fixed

1. The installer was marked as 32-bit while the application is 64-bit. Now both are 64-bit, and installing the corrected version over the first one worked.
2. Text in the fields started too far from the left edge, and the scroll bar was too thick.

The test script itself stopped a few times because of its own mistakes. It was corrected and the whole round was repeated from an empty vault. The numbers above are from that last complete run.

## Not tested

- **The window on a physical screen.** Capturing windows did not work in this session, not even for a trivial test window. The pictures below were drawn by the application's own interface code instead, without the title bar.
- **Typing in the Start menu.** Windows lists the application there as "Meet Your Password - Password Manager", but nobody typed the search.
- **Other computers**, Windows 10, and other screen scales.
- **Screen readers.** Fields and buttons have names for them, but none was run.

## Pictures

| | |
| :--- | :--- |
| ![Empty vault](screenshots/1-vazio.png) | ![Key too short](screenshots/2-nova-senha.png) |
| ![Locked](screenshots/3-trancada.png) | ![Wrong key](screenshots/4-chave-errada.png) |
| ![Open](screenshots/5-aberta.png) | ![Deleting](screenshots/6-excluir.png) |
| ![Editing](screenshots/7-editar.png) | |
