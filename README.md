# Low-Ram-Apps

Lower-resource options and builds for everyday apps.

## Downloading

Open **Releases** on this repository and download the `.exe` attached to the release you want. Check the release notes for the app version, Windows requirements, and known limitations before running it.

## Publishing a build

You can attach executables directly in the GitHub website—there's no need to commit `.exe` files into the repository:

1. Open this repository and select **Releases** → **Create a new release**.
2. Create a version tag, for example `notepad-lite-v1.0.0` (use a new tag for each release).
3. Add a clear release title and notes. Include the app/version, what was changed, supported Windows versions, and any known issues.
4. Drag and drop the `.exe` into the **Attach binaries** area (or choose the file picker) and wait for the upload to finish.
5. Review the tag, notes, and uploaded files, then select **Publish release**.

Use descriptive asset names such as `app-name-1.0.0-windows-x64.exe`. For each executable, state where it came from and whether it is modified. Consider publishing a SHA-256 checksum so users can verify downloads. To calculate one on Windows PowerShell, run:

```powershell
Get-FileHash .\app-name-1.0.0-windows-x64.exe -Algorithm SHA256
```

## Redistribution and safety

Only upload software you created or are authorized to distribute. Check the original app's license and redistribution terms before sharing its installer or a modified build; a public repository does not grant those rights. Explain modifications and provenance, and don't imply an official affiliation with the original app. Executables may be flagged by security software, especially if unsigned, so explain signing status and provide verifiable checksums where possible.
