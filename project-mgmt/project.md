---
name: Albatross.Config
status: active
created: 2026-12-28T00:10:00-05:00
updated: 2026-12-28T00:10:00-05:00
---

## Business Requirements

.NET applications need the same few things before they can do any work: their settings as typed, validated objects, the name of the environment they run in, and the folders where their configuration, data and logs live. Albatross.Config supplies these once, so that each application does not write its own version.

The folders matter most for software installed on someone else's machine. The same build can be installed for the whole machine or for one user, on Windows, Linux or macOS, and has to find the right folders in each case without the operator setting anything up.

## Technical Design

The library is a single package with three parts:

- **Typed configuration.** A configuration class is bound to one section of the application's configuration, validated when it is created, and injected directly.
- **Hosting environment.** The environment name is read from the standard .NET variables. When none is set the environment is unknown rather than production.
- **Application paths.** One interface gives an application its configuration, data and log folders. The general-purpose implementation uses the operating system's standard locations, under the machine-wide root in system mode or the user's own root in user mode. The enterprise implementation keeps configuration beside the binaries and takes the data and log roots from machine-wide environment variables.

Application paths are resolved first, before the application's configuration is loaded, because they say where that configuration is.

## Key Design Decisions

### The install decides user or system mode

Whether an application uses the user's folders or the machine's is decided when it is installed, and recorded in `install.json` beside its binaries. For example, `{ "userMode": true }` makes every program in that folder use the user's folders, whoever starts it and from wherever.

- **The file is the only source.** An environment variable reaches every copy the account runs, so a user and a machine install could not sit side by side, and a command line argument has to be repeated at every start.
- **System mode is the default** when the file is missing or gives no usable mode, so an application runs without an installer. Refusing to start on a damaged file was rejected in favour of this one documented default.
- **It is a file of its own** because the application's settings file is found through the mode and so cannot hold it, and the settings shipped beside the binaries belong to the application, not to the install.
- **An application that chooses its own mode in code** keeps that choice, and the file is not read.

Guessing the mode from the install folder was rejected: moving an application could silently point it at different data.

## Dependencies & Constraints

- The package targets .NET 10 and makes no trimming or NativeAOT safety claim ([make-config-aot-safe.tsk.md](make-config-aot-safe.tsk.md)).
- The package is public and used by many applications, so an application compiled against an earlier release of a major version must still run with a later one.
