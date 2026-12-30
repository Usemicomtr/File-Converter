# Contributing to Usemi File Converter

Thank you for your interest in contributing!

## How to Contribute

1. Fork the repository and create a feature branch from `main`.
2. Make sure the .NET 10 SDK is installed (`dotnet --info`).
3. Keep platform-specific logic inside `Platform.Windows` or `Platform.Linux`.
4. Do not hardcode UI strings — add translation keys to `languages/en-US.json` and matching locale files.
5. Run the test suite before opening a Pull Request:
   ```bash
   dotnet test UsemiFileConverter.sln -c Release
   ```
6. Follow existing C# and XAML formatting conventions.
