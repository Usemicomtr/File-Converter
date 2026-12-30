# Release Process

1. Update version numbers in `Directory.Build.props`, `AppMetadata.cs`, `scripts/build-deb.sh`, `installer/windows/UsemiFileConverter.iss`, and `installer/linux/usemi-file-converter.spec`.
2. Update `CHANGELOG.md`.
3. Tag and push the release:
   ```bash
   git tag v1.0.0
   git push origin v1.0.0
   ```
4. The `.github/workflows/release.yml` workflow builds Windows & Linux artifacts, generates `SHA256SUMS.txt`, and attaches them to the GitHub Release.
