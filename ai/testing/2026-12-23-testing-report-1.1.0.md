# Testing report — tips and dark mode (1.1.0)

**Date**: 2026-12-23. **Result: everything passed.** The tests used throwaway vaults, never the real one.

| What | Result |
| :--- | :--- |
| Build | 0 errors, 0 warnings |
| Automated tests | 89 of 89 passed (71 before) |
| Upgrade from 1.0.0 | The real 1.0.0 files created a vault with 3 passwords. Version 1.1.0 kept all 3, and each opened with its key |
| Tip rules | Blank description, blank text and 501 characters refused, with messages in Portuguese |
| Tips | Created, edited, deleted, found by description or text. Deleted text is gone from the file |
| Separation | Creating or opening a password never creates a tip, and tips have no link to a password |
| Opening "Dicas" with a password on screen | The password is hidden |
| Dark mode | Changes at once, is remembered, and leaves an open password open |
| Contrast | Text at least 4.5:1, borders at least 3:1, in both modes |

## Screens

![New tip](screenshots/1.1.0/tip-form-light.png)
![Tip in dark mode](screenshots/1.1.0/tip-detail-dark.png)
![Open password in dark mode](screenshots/1.1.0/open-dark.png)
![New password in dark mode](screenshots/1.1.0/new-password-dark.png)

The application's own interface drew these images outside the screen, which shifts them slightly to the left.

## Not tested

- The title bar color in dark mode, which Windows paints.
- Clicking and typing by hand. The checks called the same commands the buttons call.
- A screen reader, other computers and Windows 10.
