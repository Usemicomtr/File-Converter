# Security Policy

## Reporting a Vulnerability

If you discover a security vulnerability in Usemi File Converter, please do **not** open a public GitHub issue. Report it privately through GitHub Security Advisories on the repository.

## Security Practices

- All external media commands use `ProcessStartInfo.ArgumentList` (never shell string interpolation).
- Existing user FFmpeg installations are never modified, overwritten, or deleted.
- Downloaded binaries must be verified with SHA-256 before execution.
- User configuration and local history databases are stored strictly outside the source repository.
