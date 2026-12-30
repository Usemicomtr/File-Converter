# CLI Reference (`usemi-converter`)

```bash
usemi-converter --help
usemi-converter --version
usemi-converter formats
usemi-converter hardware
usemi-converter dependencies --check --info
usemi-converter info input.mp4
usemi-converter convert input.mp4 --to mkv --resolution 1080p --fps 60 --quality high --encoder cpu
usemi-converter convert input.wav --to mp3 --output ./converted/
usemi-converter convert input.png --to webp --no-metadata
usemi-converter batch ./videos/ --to mp4 --recursive
```

## Exit Codes

| Code | Meaning |
|------|---------|
| `0` | Success |
| `1` | Conversion or runtime error |
| `2` | Invalid command or arguments |
| `3` | Missing or unusable FFmpeg/FFprobe dependency |
| `130` | Cancelled by user (`Ctrl+C`) |
