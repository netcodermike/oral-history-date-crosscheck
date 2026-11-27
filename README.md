# Oral History Date Crosscheck

Turn differently precise dates from oral histories and records into comparable windows and surface incompatible accounts.

![Sample run from Oral History Date Crosscheck](docs/demo.webp)

## Run

Install .NET 8 SDK and runtime. Run these commands from the repository root.

```sh
dotnet build --nologo
dotnet bin/Debug/net8.0/App.dll sample.json
```

Replace `sample.json` with a JSON file following the same structure. The app prints a JSON report to standard output.

Use a year, month, full date, or two dates separated with two dots. Partial dates expand to the entire year or month. A shared window contains dates supported by every claim for an event. The conflict list includes each pair of source windows with no overlap. Each source can appear once per event.

## Verify

Run `python check.py` with Python 3.11 or newer after the build step when applicable. The check verifies the bundled scenario and confirms that an invalid input returns an error.
