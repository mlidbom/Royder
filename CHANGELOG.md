# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project aims to follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Versions up to 0.12.0 are Joshua Light's MCP Server for Code Intelligence (`com.j-light.resharper-mcp`), which this
plugin is a fork of.

## [Unreleased]

## [0.16.0]

### Before you update

- **The plugin is called Royder now.** It was .NET Analysis&Refactoring MCP. Rider updates it as usual, and your settings go on working. Only its widget in the status bar has to be hidden once more if you had hidden it.
- **The environment variable for its port is `ROYDER_PORT`.** The old one, `DOTNET_ANALYSIS_AND_REFACTORING_MCP_PORT`, still works while `ROYDER_PORT` isn't set. If you also use the .NET Terminal Symbol Linker and have set a port of your own, keep the old variable: the symbol linker reads only that one, and would look at the wrong port.
- **The README now has the server under the key `royder` in your MCP client's configuration.** You don't have to change yours: the old key, `dotnet-analysis-and-refactoring`, still works. If you change it, your client names the tools after the new key, such as `mcp__royder__find_usages`. Then change those names in your permissions and instructions too.
- **Wrong arguments are refused.** A call with an argument that its tool doesn't have, or with a value of the wrong type, is answered with an error that names the argument and what the tool takes. Unknown arguments used to be ignored.
- **More tools answer in text instead of JSON:** `get_diagnostics`, `get_symbol_source`, `get_call_hierarchy`, `get_type_hierarchy` and `rename_symbol`. Their answers are shorter. `get_call_hierarchy` still has a JSON form, with `format: "json"`.
- **`rename_symbol` refuses a rename that would break code:** when ReSharper reports an error conflict, or when the new name would hide an inherited protected member. Pass `applyDespiteConflicts: true` to apply it anyway, as it always did before.

### Added

- `rename_symbol` renames up to 100 symbols in one call, with `renames`. Each item has its own result, and a conflict refuses only its own item. A batch that runs out of time, after about 40 seconds, says which renames to send again.
- `rename_symbol` also renames namespaces, named tuple elements and the properties of anonymous types.
- `rename_symbol` says what it couldn't rename: code that still uses the old name and doesn't resolve, and `<see cref>` tags that Rider doesn't resolve.
- Every edit checks the files it changed, and its answer lists new errors and broken `<see cref>` tags in them.
- `get_diagnostics` takes several files in one call, with `filePaths`, and `get_symbol_source` several symbols, with `symbols`.
- `get_call_hierarchy` can narrow the tree to some `namespaces`, and include calls into compiled `assemblies`.
- A repository with several solutions can say which one its files belong to, in a file `.royder.json` at its root: `{"solution": "Everything.slnx"}`.
- MCP clients can see which tools only read and which change files. Claude Code, from version 2.1.285 on, loads the four tools that look up code when a session starts, so that the agent doesn't have to search for them first.
- `/health` says of each solution whether Rider has the output of its source generators, as `sourceGeneratorsReady`, and whether Rider's caches are damaged, as `cachesCorrupted`. For damaged caches, every answer warns too.
- Royder records how long each call took, in `%LOCALAPPDATA%\Royder\calls`: the tool, the solution and the times, never the arguments. The records stay on your machine and take at most 20 MB.

### Changed

- `rename_symbol` renames a parameter in the whole hierarchy of its member: the interface, the overrides and every implementation. Set `renameParameterInHierarchy` to false for just the one.
- `get_call_hierarchy` follows more than calls by name: constructors, properties, indexers, operators and methods passed as delegates. It also follows the calls of members with an expression body, lists the implementations under a call to an interface, and shows the line of each incoming call.
- A member's name stands for all of its overloads in the tools that look symbols up. They used whichever overload came first. A position still means the one that is there.
- Most tools give paths relative to the repository instead of full ones.
- Signatures show what tells overloads apart: access, `ref`, `out`, `params` and default values.
- `go_to_definition` and `find_implementations` show the summary of a doc comment instead of the raw comment.
- `find_usages` includes the usages in code that source generators wrote, and answers name such code by its generated file and its generator.
- `search_symbol` lists symbols in libraries by their full names, which the other tools then find as they are.
- `inspect_code` stops after about 50 seconds instead of 100, before most MCP clients give up on a call, and says how many files are left. Call it again for the rest.
- Long lists of files are cut: a rename lists the first 20 files that it changed, and says how many more there are.
- With several solutions open, a call for a file goes to the one that has the file's project. A call for a file in a repository that isn't open in Rider is refused at once.
- A type that is declared in several files is shown by the file named after it.

### Fixed

- `format_file`, `fix_usings`, `generate_members` and `apply_quick_fix` changed files even when they were called with `dryRun: true`, which they don't have. They refuse it now.
- An edit right after a file changed on disk could land in the wrong place or be lost. Edits now wait until Rider has the new text, and answer once the files are written.
- An edit that took too long was reported as failed, and could still change files minutes later. One that Rider hasn't begun in time is now cancelled for good, and one that Rider is still applying is reported as that.
- Right after a file was changed, added or deleted on disk, a call could still answer with the old code. So could a call after a NuGet restore or a change of a project file.
- A rename or move that failed halfway left the code half changed. It now changes nothing, or says which files to check. ReSharper's move still fails at times on a partial class that a source generator adds to. The answer then says how to move the class by hand.
- `rename_symbol` missed the uses of range variables in LINQ queries, and named arguments in calls of C# 14 extension methods.
- `rename_symbol` changed or dropped the parameter lists of `<see cref>` tags, which could make them ambiguous.
- `rename_symbol` reported a conflict for a lambda parameter if another lambda in the same expression had one of that name.
- `rename_symbol` wrote tuples with the same element name twice, which doesn't compile.
- `rename_symbol` failed when Rider refused to rename the type's file, although the code was renamed. It tries again, and otherwise says so in a warning.
- `move_type_to_namespace` refused generic types.
- `apply_quick_fix` and `apply_suggestions` left out files that a fix changed, added or removed besides the one it was found in.
- `find_usages` found no calls of a method in a C# 14 extension block when asked by name, and none that C# makes to an interpolated string handler. It gave a usage in a doc comment the line on which the comment begins.
- The properties of C# 14 extension blocks weren't found by name.
- A symbol's full name, such as `System.IDisposable`, could give another symbol, whose longer name ends in the same way.
- A name in a library could resolve to an older version of a package than the one your projects use.
- `get_diagnostics`, `inspect_code` and `get_file_errors` say which findings ReSharper is known to get wrong, such as `<see cref>` tags to C# 14 extension members.
- `inspect_code` could report old results after a project was reloaded.
- Code that a source generator writes, such as an Avalonia view's `InitializeComponent`, was reported as unresolved while Rider was still generating it. Answers wait for it briefly, and otherwise say that it may be missing.
- An edit of a file that one project compiles and another only lists could stop Rider at a message box.
- `list_symbols_in_file` put the members that follow a generic method under the wrong heading.
- A Rider that had crashed stayed in the list of open solutions, and calls to it failed.

## [0.15.1]

### Fixed

- A rename right after a dry run of it could leave doc comments stale: renaming a type parameter of Compze's `TeventApplyingPart` renamed every use in code, and none of its `<typeparamref>` tags. A dry run's rollback left the file's tree without its doc comments' references; ReSharper now parses the files a dry run changed anew, for `rename_symbol` and `move_type_to_namespace`
- `rename_symbol` failed with "OperationCanceledException: The operation was canceled.", dry runs included, on a type in a project that references ASP.NET Core, whenever ReSharper hadn't yet cached the project's controllers: Rename looks for them, to find the files to rename with the type, with a search on several threads, which can't read while the tool holds the write lock. It now runs as Rider's Rename does, under a read lock, and so does `move_type_to_namespace`

## [0.15.0]

### Added

- A JSON form of `go_to_definition` and `browse_namespace`, for programs to read, such as the .NET Terminal Symbol Linker: `format: "json"` answers one JSON object, with 1-based lines and columns, bare C# names, and kinds from a fixed set of C# words. `go_to_definition` gives every declaration a name stands for, one shape whether found, ambiguous or unknown; `browse_namespace` gives each namespace's types, the types nested in them, and with `includeMembers`, their declared members, extension blocks with their receivers among them. A solution still loading answers an error rather than a partial result
- `browse_namespace` takes `includeMembers`, in the text form too: each type's declared members under it
- `inspect_code` takes `changedSince` (a git ref) or `changed: true`, as `get_file_errors` does: it inspects every source file changed since then, committed or not, and the untracked ones. The guide a client gets on connecting says which tools take it: it read as `get_diagnostics`' before

### Fixed

- Rider 2026.3 started a second MCP server for each Rider, with no solution, on a port of its own: in the lightweight backend it runs beside the solution's. Whenever that one got the base port first, it served as the primary. The plugin now loads only where ReSharper's inspections run
- `get_symbol_info` with `includeMembers` lists a C# 14 extension block as C# declares it, `extension(circle:Circle)`, with its members under it. It listed the block as a class named `$extension`, and each member as the static method the compiler makes of it, such as a property `Diameter` as `get_Diameter(circle:Circle)`. A member's containing type is the block in its class
- A C# 14 extension block's member is named as C# names it, `ShapeExtensions.Grown`, wherever a qualified name is given, and naming it finds it. Its name was ambiguous with the static method it compiles to, and showed ReSharper's `$extension` (`search_symbol` printed `$extension.Grown`)
- A call that reaches a new file's types by name, such as `search_symbol`, finds them right after the file is created on disk in a project's folder. The call waited for a new file only when it named the file, and found nothing until Rider had taken it in
- A delegate's members are no longer listed as declared: its constructor, `Invoke`, `BeginInvoke` and `EndInvoke` are the compiler's
- `get_symbol_info`'s doc lines keep the names a doc comment links to: every `<see cref>`, `<paramref>` and `<typeparamref>` was left out, so "The sum of the areas of `<paramref name="shapes"/>`." read "The sum of the areas of ."

## [0.14.1]

### Fixed

- Rider logged an error at every start, "Unknown element: getting-started": the plugin's descriptor had an element Rider doesn't know. What it held, how to configure an MCP client, is in the README

### Changed

- The plugin's description on the Marketplace lists every tool: `move_type_to_namespace`, `inspect_code` and `reload_projects` were missing

## [0.14.0]

### Changed

- Requires Rider 2026.3 or later: the plugin is built against its SDK, so it no longer bridges API changes between Rider versions by reflection, and every Rider it supports is the one it is tested on. Rider 2025.3 to 2026.2 keep version 0.13.0
- `rename_symbol` renames a type's file named after it, as Rider's Rename does, and lists it in `renamedFiles`; the file kept the old name. A dry run renames no file
- Edit tools save the files they changed before they answer, so that a build started right after the answer builds the edit: Rider saved them a while later. Files with unsaved changes before the edit, such as someone's typing in Rider, are left for Rider to save. A file Rider hasn't saved within 10 seconds is named in a note, which says how the file differs from Rider's copy
- No use of deprecated platform API: the Kotlin compiler no longer generates a forwarding method for the deprecated `StatusBarWidget.getPresentation(PlatformType)` into the status-bar widget, which the Marketplace's verifier reported as two usages of deprecated API

### Added

- `move_type_to_namespace`: ReSharper's Move to Another Namespace, checked: if the declaration didn't move, nothing is changed and the answer says so. Files that call the type's extension methods get the `using` the move gives them no other way. The file moves to the folder of the new namespace, made if missing, once it holds only types of that namespace, and its namespace is made file-scoped again when the code style has it so. A dry run says where the file would go
- `apply_suggestions` takes a `scope`: `file` (the default), or the file's `folder`, `project` or the whole `solution`, as Rider's Fix in folder/project/solution. The file is where the fix is found
- `apply_suggestions` says how many files each fix changed. A fix in a wider scope skips the files in which Rider's solution-wide analysis found no such issue, and those results lag a change of settings, such as a new `.editorconfig`: with no file changed, the answer says so and why
- `inspect_code`: ReSharper's inspections over files, folders, projects or the whole solution, run by the engine of Rider's Inspect Code against its live model, in parallel. With Rider's solution-wide analysis on and complete, its inspections are in too, such as `UnusedMember.Global`: the whole-solution sweep that took `jb inspectcode`. Counts per inspection, then rg-style lines; filters by severity and inspection id
- `reload_projects`: Rider's Reload Project for the projects of the given files, project files or folders, and a wait until Rider has loaded them and ReSharper has indexed the result. For a project whose model in Rider is stale, such as a new view's code-behind that reports `InitializeComponent` unresolved
- The server tells connected clients when its tools change, with `notifications/tools/list_changed` on the event stream they hold open, so a new tool appears without a reconnect

### Fixed

- `rename_symbol` renames a positional record's property, through the record's parameter that declares it, as Rider's Rename does; it answered that the property "has no source file"
- `rename_symbol`'s `changedFiles` left out the files of the implementations and overrides it renamed with the symbol: it is now the files the rename changed
- Answers ended with `(index still building — results may be incomplete)` though the solution was indexed: every edit tool's, as the edit's own changes, and a dry run's rolling them back, set ReSharper indexing the files they changed; and most answers right after a file was edited on disk, as reloading it does too, for tens of milliseconds. The note now says that ReSharper was indexing as the call's work began, for longer than the second the call waits for it
- Failures are reported, not hidden. `get_diagnostics`, `list_quick_fixes`, `apply_quick_fix` and `apply_suggestions` answered an empty or partial list when ReSharper failed to read a highlighting or a fix, or a daemon stage failed; they now say what was skipped, and when the list may be incomplete. `apply_quick_fix`, `complete_at` and `generate_members` answered a failure as an ordinary result; it is now an error, logged
- An edit tool went ahead on a file it couldn't read from disk, such as one another process was writing, as if Rider's copy matched it; such a file now counts as differing, and edits wait for it
- `/health` read as ready when a solution's own health check failed; such a solution now counts as not ready, and says why
- The primary server dropped a peer Rider whose call was slow or answered an HTTP error; it now drops one only when nothing listens on its port
- A line or column outside the file is answered with what's out of range, by every tool that takes a position
- `search_symbol` finds a type by its qualified name, `Shapes.Circle` or `System.IO.MemoryStream`, and a member through a qualified type, `Shapes.IShape.Area`; a qualified name was taken for `Type.Member` and found nothing
- `get_symbol_info`'s member listing says each member's access, `private`, `public` and so on: a compiled type's listing holds its private members too, and nothing told them apart
- `get_call_hierarchy` on an implementation finds the callers that call it through its interface or base member, and says which member each was found through; it found none before
- `get_call_hierarchy` finds callers that are properties, fields or constructors, such as an expression-bodied property; only method callers were found before
- `find_usages` follows the source members a member implements or overrides, through ReSharper's own super-member search instead of a match by name and parameter count, and no longer follows compiled ones: following `IDisposable.Dispose` listed every `using` in the solution. It names the compiled ones it didn't follow
- A position on the variable of a `using var` line resolves to the variable, not to the `Dispose` the `using` calls: `rename_symbol` there renamed the type's `Dispose` method. Generally, only a reference whose own text holds the position counts
- Declaration locations (`get_symbol_info`'s `declared:`, `go_to_definition`, `search_symbol`, `find_usages`, `find_implementations`, `get_type_hierarchy`, `browse_namespace`, `generate_members`) are the line and column of the declaration's name, not the first line of its doc comment

## [0.13.0]

Forked and renamed.

- Forked from Joshua Light's MCP Server for Code Intelligence 0.12.0 as .NET Analysis&Refactoring MCP, with an id, a default port (23751) and a port variable (`DOTNET_ANALYSIS_AND_REFACTORING_MCP_PORT`) of its own, so it can be installed beside the original
- Works on Rider 2026.3: every tool call failed there with a `MethodAccessException`, because `AllDocumentsAreCommittedReadConstraint` became internal
- No more "Multiple solutions are open" for calls that name no file when only one solution is open: Rider 2026.3's lightweight backend registered a solution without a file, which is now skipped
- Type headers in `get_symbol_info`, `go_to_definition`, `list_symbols_in_file` and `flow` say `sealed`, `static` or `abstract` as declared, instead of `static` for every type; an interface no longer lists `object` as its base type

## [0.12.0]

Trustworthy after disk edits.

- Files edited on disk (by scripts, `sed`, heredocs) are synced before every call: the server watches the work tree, reconciles stale documents with disk the way Rider's file watcher does, and asks Rider to rescan new files so they join their project. Documents with unsaved edits in Rider are never touched
- Edit tools (`fix_usings`, `format_file`, `rename_symbol`, `generate_members`, `apply_quick_fix`, `apply_suggestions`) refuse while Rider's copy of a file differs from disk, instead of saving old text over a newer edit. Dry runs are never refused
- One element ReSharper cannot read no longer fails a whole call: solution-wide and file-wide walks skip it and say so in one line, and every batch tool isolates its items
- `go_to_definition` and other position-based tools no longer crash near string literals; when resolution still fails, the identifier is resolved by name
- `get_file_errors`: one error per unresolved reference, inspection failures collapsed into one line, one line for a project that is not loaded, `maxDiagnostics` (errors first), and likely source-generator false positives marked as unverified
- `get_file_errors` `changedSince: "<git ref>"` / `changed: true` checks every changed source file in one call
- Symbols compiled into referenced DLLs resolve by name; `get_symbol_source` and `go_to_definition` return ReSharper's decompiled source; `search_symbol` has `includeLibraries`
- Names like `Type.Member`, `Wait<M>`, `Execute(int)` work in every by-name tool, with a case-insensitive fallback
- Errors name the next step: "did you mean" candidates for unknown symbols, whether a missing file exists on disk, and one-line crash reports (the stack trace goes to the IDE log)
- `find_usages` prints rg-shaped output by default (relative path, then `line: code`), with `mode: "files"`, `pathPrefix`, `excludeTests`, and a top-files summary for popular symbols
- `initialize` returns usage instructions; `GET /health` reports open solutions, indexing and pending disk changes; results note when the index is still building
- With several solutions open, a `filePath` picks the solution that contains it; relative paths may start at the repository root or the solution's folder

## [0.11.2]

- Fix `get_file_errors` failing with an `IndexOutOfRangeException` from ReSharper's injected-language scan: the tool no longer asks string literals for references (an injected regex or HTML is never a compile error), so the scan is not triggered
- `get_file_errors` now isolates failures per node and per file: a node ReSharper cannot inspect is reported as a warning and a file that fails no longer loses the rest of the batch

## [0.11.1]

- Keep Rider navigation responsive during MCP searches and usages by running read operations as interruptible background work
- Prevent daemon analysis under a write lock in `apply_suggestions` and `apply_quick_fix`, addressing the reported navigation deadlock
- Revalidate prepared fixes when IDE writes intervene before application; keep suggestion listing and dry runs read-only
- Use indexed lookup for absolute and solution-relative file paths

## [0.11.0]

- Fix `rename_symbol` failing with a NullReferenceException on newer Rider builds (e.g. 2026.2): the rename machinery reads the ambient `CompilationContextCookie`, which the IDE establishes but a headless caller must set up itself
- Fix `list_quick_fixes` and `apply_quick_fix` on newer Rider builds: expand quick-fixes via the stable `IQuickFix.CreateBulbItems()` instead of an internal API whose signature differs across builds
- `apply_quick_fix` now accepts the `fixId` that `list_quick_fixes` reports (e.g. `OptimizeImportsFix`) as well as the fix's display text — previously the two tools disagreed on what a fix id was
- Better bug reports: tool errors now include the full exception with stack trace, and exceptions crossing from the R# thread keep their original stack

## [0.10.0]

- New `apply_suggestions` tool: apply inspection quick-fixes across a whole file by inspection id — e.g. convert every explicit constructor into a primary constructor. Position-free and file-wide (complements `apply_quick_fix`), driving ReSharper's "Fix all in file" engine headlessly. Filter with `inspectionIds` or pass `all`; preview with `dryRun`; batch via `filePaths`

## [0.9.0]

- Nine new agentic tools for navigation, diagnostics, and refactoring
- Read/navigation: `get_symbol_source` (full declaration source), `get_call_hierarchy` (incoming/outgoing callers), `get_type_hierarchy` (super/subtype tree)
- Diagnostics: `get_diagnostics` (daemon inspections with severity and quick-fix availability), `list_quick_fixes` (available bulb actions at a position), `complete_at` (code completion suggestions)
- Write/refactoring: `rename_symbol` (semantic solution-wide rename with dry-run support), `generate_members` (generate constructors/overrides/etc.), `apply_quick_fix` (apply a bulb action at a position)

## [0.8.0]

- New `flow` tool: describe the control flow of a method or type — execution steps, branch conditions, loops, try/catch paths, inlined call targets (configurable depth), and why-hints from code comments

## [0.7.0]

- Batch mode: most tools now accept multiple inputs in a single call, reducing round-trips when querying several symbols or files at once
- Symbol-based tools (`find_usages`, `get_symbol_info`, `find_implementations`, `go_to_definition`) accept a `symbols` array
- File-based tools (`get_file_errors`, `list_symbols_in_file`, `fix_usings`, `format_file`) accept a `filePaths` array
- `search_symbol` accepts a `queries` array; `browse_namespace` accepts a `namespaceNames` array
- `find_usages` now supports `maxResults` parameter to cap results on widely-used symbols

## [0.6.1]

- Fix deprecated `URL(String)` constructor usage — replaced with `URI(String).toURL()` for Java 20+ compatibility

## [0.6.0]

- New **format_file** tool: format, clean up, or apply code style to files using ReSharper's CodeCleanupRunner
- Peer-to-primary promotion: when the primary Rider instance closes, a peer automatically takes over the primary port
- Watchdog health checks: periodic self-checks detect unresponsive servers and trigger recovery
- find_usages now transitively searches interface/base method usages — finds call sites through abstractions
- find_implementations supports `maxResults` parameter to prevent overflow on widely-implemented interfaces
- Smarter file resolution: relative paths, case-insensitive matching, and suffix/partial path matching
- Better error messages: unresolvable symbols show the reference name; wrong-kind symbols suggest the correct kind
- HttpListener robustness: consecutive errors trigger in-place listener recovery; restart waits for old thread to exit
- Source-generated and sourceless types handled gracefully instead of crashing
- Symbol resolution reordered: references resolved before declarations for correct cursor-on-usage behavior

## [0.5.1]

- Streamable HTTP transport: upgrade MCP protocol from 2024-11-05 to 2025-03-26, enabling compatibility with clients like Codex that use the newer transport
- GET requests now return a valid SSE stream (text/event-stream) instead of 405, so clients that probe with GET during discovery work correctly
- DELETE requests accepted for session termination per Streamable HTTP spec
- Mcp-Session-Id header sent on all responses; mismatched session IDs rejected with 404 per spec
- JSON-RPC notifications (no id) now correctly return 202 Accepted with no body
- Protocol version negotiation: server accepts both 2024-11-05 and 2025-03-26 clients
- Proper Allow header (GET, POST, DELETE, OPTIONS) on 405 responses

## [0.5.0]

- New **fix_usings** tool: automatically adds missing using directives in C# files by resolving unresolved type references against the solution and referenced assemblies
- Unambiguous types (single candidate namespace) are auto-fixed; ambiguous types are reported with candidates
- Interactive disambiguation: call again with `resolutions` parameter to resolve ambiguous imports (e.g. `{"ILogger": "Microsoft.Extensions.Logging"}`)
- First write-capable tool — introduces IMcpWriteTool marker interface and write lock dispatch infrastructure

## [0.4.1]

- Fix symbol-by-name resolution for partially qualified names (e.g. "MyClass.MyMethod") — previously failed when the input wasn't a full namespace path

## [0.4.0]

- Compact text output: all tools now return concise plain-text instead of verbose JSON, significantly reducing token usage for LLM consumers
- New FormatSignature helper produces one-line signatures like "static method DoStuff(x:int) : void"
- Members in get_symbol_info shown as compact signature lines instead of nested JSON objects
- search_symbol, find_usages, find_implementations, list_symbols_in_file, browse_namespace, get_solution_structure, get_file_errors all use compact text format

## [0.3.1]

- Path-segment matching for solutionName: use a unique directory name (e.g. "my-repo") instead of the full path to target a solution
- list_solutions now includes uniquePathSegment hints for solutions with duplicate names
- Increase default snippet length from 200 to 2000 characters for richer context in tool results

## [0.3.0]

- Multi-solution support: multiple Rider instances accessible through a single MCP endpoint using primary/peer architecture
- New list_solutions tool to discover all open solutions
- Optional solutionName parameter on all tools for targeting a specific solution
- Automatic stale peer cleanup when a Rider instance closes or crashes

## [0.2.1]

- Performance: search_symbol and symbol-by-name resolution now use R#'s symbol cache instead of brute-force PSI tree walking — orders of magnitude faster on large solutions
- Fix cascading timeout bug: timed-out requests no longer block the R# thread, preventing snowball failures when parallel tool calls queue up
- Increase tool execution timeout from 30s to 120s to handle queued parallel requests
- Fix macOS plugin install path (plugins/ subdirectory)

## [0.2.0]

- find_usages: results grouped by project and file with counts; excludeDeclarationFile option; per-line deduplication
- find_implementations: direct vs indirect classification with via chain
- get_symbol_info: filter compiler-generated record members (operators, accessors, parameterless ctors)
- search_symbol: dot-qualified queries (e.g. "IProfile.Fake") match by ContainingType.MemberName
- list_symbols_in_file: filter get_/set_/add_/remove_ accessor methods
- browse_namespace: flag generated source files

## [0.1.0]

- Initial release with 9 MCP tools
- Language-agnostic PSI support (C#, F#, VB)
- Symbol resolution by name or file position
- Ambiguity detection with candidate list
