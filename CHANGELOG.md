# Changelog

## [0.25.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.24.2...v0.25.0) (2026-12-16)


### Features

* obsolete the reflection-based tool discovery and record the AOT exceptions ([3969df2](https://github.com/MarcelRoozekrans/Thalos.NET/commit/3969df247f1e0e290283d9bb88f5b84427d654d3)), refs [#665](https://github.com/MarcelRoozekrans/Thalos.NET/issues/665)


### Bug Fixes

* **git:** wait for a killed git command to exit before returning ([bf84f7d](https://github.com/MarcelRoozekrans/Thalos.NET/commit/bf84f7d49d40c680523702933d9c199fe8755682))

## [0.24.2](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.24.1...v0.24.2) (2026-12-13)


### Bug Fixes

* **deps:** keep net10.0 on the 10.x runtime packages ([50ba45d](https://github.com/MarcelRoozekrans/Thalos.NET/commit/50ba45d3e1b85be874f45e160ddbd920f94cf139))
* **deps:** update Rag.NET to v3 ([#633](https://github.com/MarcelRoozekrans/Thalos.NET/issues/633)) ([841d4a6](https://github.com/MarcelRoozekrans/Thalos.NET/commit/841d4a64c6e6ef542a8a1c9a8db36a3249f77ae4))

## [0.24.1](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.24.0...v0.24.1) (2026-12-12)


### Bug Fixes

* Windows CI flakes from reused process ids and pipe reads that hold pool threads ([3b64e88](https://github.com/MarcelRoozekrans/Thalos.NET/commit/3b64e883c32253a3ad41a191465a4f3437292e9b)), closes [#591](https://github.com/MarcelRoozekrans/Thalos.NET/issues/591)

## [0.24.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.23.0...v0.24.0) (2026-12-09)


### ⚠ BREAKING CHANGES

* **mcp:** on Windows a stdio MCP server no longer runs under cmd.exe /c. Its command is found through the server's own PATH and PATHEXT, never the working directory first. An .exe or .com starts directly, and %NAME% in args is no longer expanded. A .cmd or .bat such as npx runs through cmd.exe, and an argument for it that contains a percent sign, a double quote or a line break fails the start. A cmd built-in is no longer a valid command. A run workspace path containing a percent sign no longer fails a run-scoped server's start.

### Bug Fixes

* **mcp:** start stdio MCP servers in a Windows job object, without cmd.exe ([#610](https://github.com/MarcelRoozekrans/Thalos.NET/issues/610)) ([c52d18b](https://github.com/MarcelRoozekrans/Thalos.NET/commit/c52d18bf2213e70b8163077bf407357f9077c2af))

## [0.23.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.22.0...v0.23.0) (2026-12-09)


### ⚠ BREAKING CHANGES

* **workflow:** Thalos.Workflow.Yaml.ProcessYamlContext and StaticTypeInspector are no longer public. Both were documented as generated plumbing, not a supported API.

### Bug Fixes

* **workflow:** make the YAML static context internal ([789e103](https://github.com/MarcelRoozekrans/Thalos.NET/commit/789e10396fa70f025ffb57e54fb8310669390c19))

## [0.22.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.21.3...v0.22.0) (2026-11-24)


### ⚠ BREAKING CHANGES

* the packages no longer ship a net8.0 build. Projects on .NET 8 or .NET 9 must move to .NET 10 or later, or stay on 0.21.x.

### Features

* drop net8.0, reject duplicate tool source names, seq-scope FailAsync ([#592](https://github.com/MarcelRoozekrans/Thalos.NET/issues/592)) ([34b0bb6](https://github.com/MarcelRoozekrans/Thalos.NET/commit/34b0bb6099bbb7f8ea04963abc67e120223514dc))

## [0.21.3](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.21.2...v0.21.3) (2026-11-19)


### Bug Fixes

* embed PDBs so Go to Definition shows the package source ([1a363e2](https://github.com/MarcelRoozekrans/Thalos.NET/commit/1a363e27a95799e0dd09f2846637a152f01d8c32))

## [0.21.2](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.21.1...v0.21.2) (2026-11-17)


### Bug Fixes

* **sentinel:** move to AI.Sentinel 5.2.1, which no longer pins exact versions ([#538](https://github.com/MarcelRoozekrans/Thalos.NET/issues/538)) ([b12eafd](https://github.com/MarcelRoozekrans/Thalos.NET/commit/b12eafd07d735bf7896b29232e25a9d1c7e26615))

## [0.21.1](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.21.0...v0.21.1) (2026-11-15)


### Bug Fixes

* **sandbox:** let the reconcile service stop after it was disposed ([1cea995](https://github.com/MarcelRoozekrans/Thalos.NET/commit/1cea995d535d79d0ce2d86d8638b8ed9a36a328a))

## [0.21.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.20.0...v0.21.0) (2026-11-12)


### Features

* support net11.0 ([56f764b](https://github.com/MarcelRoozekrans/Thalos.NET/commit/56f764b8f2fe61553dc302fa351473b50d0ffa3f))

## [0.20.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.19.0...v0.20.0) (2026-10-28)


### ⚠ BREAKING CHANGES

* **anthropic:** Thalos.NET.Anthropic no longer depends on the Anthropic SDK. RawRepresentation now holds ZeroAlloc.Rest.Anthropic types, and the SDK no longer flows transitively. Cache markers set by the caller are ignored: WithCacheControl, raw SDK content blocks, ToolUnion tools and a RawRepresentationFactory returning MessageCreateParams. The translator places every breakpoint from PromptCacheHints, up to four.

### Features

* **anthropic:** own Anthropic client over ZeroAlloc.Rest; add Thalos.NET.Ollama ([#431](https://github.com/MarcelRoozekrans/Thalos.NET/issues/431)) ([abf47c6](https://github.com/MarcelRoozekrans/Thalos.NET/commit/abf47c6b55eea92d6358f8ba5b62b66691ab6bbd))

## [0.19.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.18.0...v0.19.0) (2026-10-23)


### ⚠ BREAKING CHANGES

* **workflow:** a run variable must be a string, a number, a bool, null, a JsonElement, a JsonNode, or a list or string-keyed dictionary of those. Any other value, such as a Guid, a DateTime, an enum or a record, now throws ArgumentException where it enters, naming the variable's path and type.
* **deps:** move to AI.Sentinel 3.2.1
* Thalos.NET.Sentinel takes AI.Sentinel 3.x defaults. PII and credential detectors redact by default; set RedactByDefault = false in the UseAISentinel callback to restore the severity action. Every email address is now a Medium finding, so with OnMedium = Quarantine a recalled memory that contains one is quarantined. The memory scanner honours per-detector actions and quarantines on any quarantining detection. Host code that uses AI.Sentinel types directly meets the AI.Sentinel 3.0 breaking changes.

### Features

* mark every package except Thalos.NET.Testing AOT-compatible ([5de9989](https://github.com/MarcelRoozekrans/Thalos.NET/commit/5de99896b922c7ccbe3b528f4d8d6e992dfe7180))
* register Memory, Skills, Sandbox and Git tools without reflection ([5de9989](https://github.com/MarcelRoozekrans/Thalos.NET/commit/5de99896b922c7ccbe3b528f4d8d6e992dfe7180))
* **workflow:** accept JSON-shaped run variables only ([5de9989](https://github.com/MarcelRoozekrans/Thalos.NET/commit/5de99896b922c7ccbe3b528f4d8d6e992dfe7180))


### Bug Fixes

* **anthropic:** mark cache breakpoints without reflection ([5de9989](https://github.com/MarcelRoozekrans/Thalos.NET/commit/5de99896b922c7ccbe3b528f4d8d6e992dfe7180))
* bind configuration through the binder generator ([5de9989](https://github.com/MarcelRoozekrans/Thalos.NET/commit/5de99896b922c7ccbe3b528f4d8d6e992dfe7180))
* check a typed local source's name when it is registered ([5de9989](https://github.com/MarcelRoozekrans/Thalos.NET/commit/5de99896b922c7ccbe3b528f4d8d6e992dfe7180))
* **deps:** move to AI.Sentinel 3.2.1 ([5de9989](https://github.com/MarcelRoozekrans/Thalos.NET/commit/5de99896b922c7ccbe3b528f4d8d6e992dfe7180))
* **mcp:** parse .mcp.json through a JSON context ([5de9989](https://github.com/MarcelRoozekrans/Thalos.NET/commit/5de99896b922c7ccbe3b528f4d8d6e992dfe7180))
* read tool arguments through generated metadata ([5de9989](https://github.com/MarcelRoozekrans/Thalos.NET/commit/5de99896b922c7ccbe3b528f4d8d6e992dfe7180))
* **workflow:** load processes through a YAML static context ([5de9989](https://github.com/MarcelRoozekrans/Thalos.NET/commit/5de99896b922c7ccbe3b528f4d8d6e992dfe7180))
* **workflow:** report an empty process node instead of crashing ([5de9989](https://github.com/MarcelRoozekrans/Thalos.NET/commit/5de99896b922c7ccbe3b528f4d8d6e992dfe7180))

## [0.18.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.17.0...v0.18.0) (2026-10-18)


### ⚠ BREAKING CHANGES

* **sandbox:** SandboxHost.CreateBuilder now returns a slim builder: no HTTPS configuration, no hosting startup assemblies, console logging only. Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>

### Features

* **sandbox:** make the sandbox host AOT-clean ([#365](https://github.com/MarcelRoozekrans/Thalos.NET/issues/365)) ([8a6cf03](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8a6cf03ded044069e0d239b8fa102c409a0d0903))

## [0.17.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.16.0...v0.17.0) (2026-10-13)


### ⚠ BREAKING CHANGES

* IAgentFactory gained ValidateOverridesAsync; external implementers must add it.

### Features

* let a turn narrow its tools and pick an allowed model ([#325](https://github.com/MarcelRoozekrans/Thalos.NET/issues/325)) ([a398f64](https://github.com/MarcelRoozekrans/Thalos.NET/commit/a398f6493f3449592b09703cc7b09ee85701445c))

## [0.16.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.15.0...v0.16.0) (2026-10-12)


### Features

* **workflow:** list runs and observe their changes ([#321](https://github.com/MarcelRoozekrans/Thalos.NET/issues/321)) ([bd54210](https://github.com/MarcelRoozekrans/Thalos.NET/commit/bd542108d1da50517816153ee81101808b221029))

## [0.15.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.14.2...v0.15.0) (2026-10-10)


### Features

* **mcp:** record each run tool call's duration ([0e02a82](https://github.com/MarcelRoozekrans/Thalos.NET/commit/0e02a82b3fd3f4de08adcdf5a58729af796674a5))
* **workflow:** add the thalos.workflow source and meter, and a telemetry capture for tests ([0e02a82](https://github.com/MarcelRoozekrans/Thalos.NET/commit/0e02a82b3fd3f4de08adcdf5a58729af796674a5))
* **workflow:** count started and finished runs ([0e02a82](https://github.com/MarcelRoozekrans/Thalos.NET/commit/0e02a82b3fd3f4de08adcdf5a58729af796674a5))
* **workflow:** persist the starting traceparent on each run ([0e02a82](https://github.com/MarcelRoozekrans/Thalos.NET/commit/0e02a82b3fd3f4de08adcdf5a58729af796674a5))
* **workflow:** trace each node dispatch and link it to the run's start ([0e02a82](https://github.com/MarcelRoozekrans/Thalos.NET/commit/0e02a82b3fd3f4de08adcdf5a58729af796674a5))
* **workflow:** trace host actions through a generated proxy ([0e02a82](https://github.com/MarcelRoozekrans/Thalos.NET/commit/0e02a82b3fd3f4de08adcdf5a58729af796674a5))
* **workflow:** trace the state-changing workflow store calls ([0e02a82](https://github.com/MarcelRoozekrans/Thalos.NET/commit/0e02a82b3fd3f4de08adcdf5a58729af796674a5))

## [0.14.2](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.14.1...v0.14.2) (2026-10-03)


### Bug Fixes

* **mcp:** wait for a slow HTTP MCP server's discover answer instead of falling back to initialize ([#261](https://github.com/MarcelRoozekrans/Thalos.NET/issues/261)) ([ac49271](https://github.com/MarcelRoozekrans/Thalos.NET/commit/ac49271165df2c5bbda2db10fc34e88424826503))

## [0.14.1](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.14.0...v0.14.1) (2026-10-03)


### Bug Fixes

* **git:** commit a sandboxed publish worktree's staged index as it stands ([ca5f513](https://github.com/MarcelRoozekrans/Thalos.NET/commit/ca5f5132e75963c196386c28d05fed7a8c851ccc))
* **sandbox:** register IRunWorkspaceGit in UseSandboxRunWorkspaces ([ca5f513](https://github.com/MarcelRoozekrans/Thalos.NET/commit/ca5f5132e75963c196386c28d05fed7a8c851ccc))

## [0.14.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.13.0...v0.14.0) (2026-10-02)


### Features

* **sandbox:** run sandboxes - a per-run Docker container for a run's workspace and tools ([#247](https://github.com/MarcelRoozekrans/Thalos.NET/issues/247)) ([f0574c5](https://github.com/MarcelRoozekrans/Thalos.NET/commit/f0574c50809b9e01eb5c9ecec547371396de2375))

## [0.13.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.12.0...v0.13.0) (2026-10-02)


### ⚠ BREAKING CHANGES

* **mcp:** a server that relied on an inherited variable must list it in passEnvironment.

### Bug Fixes

* **mcp:** stdio servers no longer inherit the host environment ([#237](https://github.com/MarcelRoozekrans/Thalos.NET/issues/237)) ([3933468](https://github.com/MarcelRoozekrans/Thalos.NET/commit/3933468f15f2db04a6e4c4f7bf1f65f0ba29815d))

## [0.12.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.11.1...v0.12.0) (2026-10-01)


### ⚠ BREAKING CHANGES

* **workflow:** IWorkflowStore has a new required member, RetryFailedNodeAsync. Every implementation must add it. WorkflowRunEvent has a new trailing positional parameter, Actor, which defaults to null.

### Features

* **workflow:** retry a run that failed at a host-action node ([#228](https://github.com/MarcelRoozekrans/Thalos.NET/issues/228)) ([3d49750](https://github.com/MarcelRoozekrans/Thalos.NET/commit/3d49750835380f66b38284ab29653bb7a49f10f3))

## [0.11.1](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.11.0...v0.11.1) (2026-09-29)


### Bug Fixes

* **git:** an absent, untracked commit path contributes nothing ([#210](https://github.com/MarcelRoozekrans/Thalos.NET/issues/210)) ([352712e](https://github.com/MarcelRoozekrans/Thalos.NET/commit/352712e3d63f26d19a5f82c10debfff5459aa105))

## [0.11.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.10.0...v0.11.0) (2026-09-27)


### ⚠ BREAKING CHANGES

* **workflow:** WorkflowStartRequest.StartedBy is required; the positional IWorkflowStore.StartAsync overload is removed from IWorkflowStore and OrmWorkflowStore
* **workflow:** WorkflowRunStarter.StartAsync takes WorkflowRunStartOptions with a required StartedBy; the five-argument overload is removed
* **workflow:** IWorkflowStore.StartAsync returns Result<Guid>; an over-cap InitialVariables bag or a colliding caller-supplied RunId is a Result failure, not an exception
* **workflow:** IWorkflowStore.ResumeAsync takes a WorkflowResumeRequest whose ResumedBy is required; the positional ResumeAsync overload is removed from IWorkflowStore and OrmWorkflowStore
* **tools:** a ThalosTool parameter typed exactly ISecurityContext is bound to the turn's caller and left out of the schema; LocalToolSource, reached through AddLocalTools on first IToolSource resolution, throws ArgumentException for any other parameter whose System.Text.Json shape contains an ISecurityContext-assignable type. object, JsonElement, JsonNode and custom-converter types stay free-form
* **workflow:** WorkflowNodeDispatcher takes a required gates parameter after resolveCaller; pass an empty sequence for none
* **workflow:** IWorkflowReferenceResolver gains the abstract HostActionExistsAsync; every implementation must add it
* **workflow:** WorkflowReferenceResolver and WorkflowNodeDispatcher take a required hostActions parameter; pass an empty sequence for none
* **subagents:** SubagentRunner no longer fails a completed turn over budget; the runtime stops a turn before the model round trip that would start at or above MaxTotalTokens, and a non-positive MaxTotalTokens fails validation
* **abstractions:** the one-argument AgentError.SubagentBudgetExceeded is deleted; use SubagentBudgetExceeded with maxTokens, roundTrip and tokensSoFar
* **memory:** MemoryContextProvider places recalled memories in a transient user message before the latest user message instead of in the system instructions, and history stores skip it
* **workflow:** Thalos.NET.Workflow.Orm requires ZeroAlloc.Outbox and ZeroAlloc.Outbox.Orm 3.0.1 or later and ZeroAlloc.ORM 2.0.1 or later; outbox consumers must be on the lease-based 3.0, and outbox migration 2 add_outbox_lease must be applied before any 3.0 consumer starts
* **workflow:** a node's action key is now meaningful; a node that also names agent or skill, or declares no outcomes, fails validation
* **workflow:** a task node that leaves by next and declares outcomes now fails the run on an undeclared outcome instead of advancing

### Features

* **caching:** provider-neutral prompt caching with an Anthropic cache_control translator ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **mcp:** run-scoped MCP servers routed per call to the calling run's own server ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **runtime:** a turn stops before the model round trip that would start at its token ceiling ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **workflow:** dispatch gates, host action nodes and a run workspace sweeper ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **workflow:** per-node token usage on completion events, readable through IWorkflowRunHistory ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **workspaces:** run workspaces, one git worktree per run with confined workspace__* file tools ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))


### Code Refactoring

* **abstractions:** the one-argument AgentError.SubagentBudgetExceeded is deleted; use SubagentBudgetExceeded with maxTokens, roundTrip and tokensSoFar ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **memory:** MemoryContextProvider places recalled memories in a transient user message before the latest user message instead of in the system instructions, and history stores skip it ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **subagents:** SubagentRunner no longer fails a completed turn over budget; the runtime stops a turn before the model round trip that would start at or above MaxTotalTokens, and a non-positive MaxTotalTokens fails validation ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **tools:** a ThalosTool parameter typed exactly ISecurityContext is bound to the turn's caller and left out of the schema; LocalToolSource, reached through AddLocalTools on first IToolSource resolution, throws ArgumentException for any other parameter whose System.Text.Json shape contains an ISecurityContext-assignable type. object, JsonElement, JsonNode and custom-converter types stay free-form ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **workflow:** a node's action key is now meaningful; a node that also names agent or skill, or declares no outcomes, fails validation ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **workflow:** a task node that leaves by next and declares outcomes now fails the run on an undeclared outcome instead of advancing ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **workflow:** IWorkflowReferenceResolver gains the abstract HostActionExistsAsync; every implementation must add it ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **workflow:** IWorkflowStore.ResumeAsync takes a WorkflowResumeRequest whose ResumedBy is required; the positional ResumeAsync overload is removed from IWorkflowStore and OrmWorkflowStore ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **workflow:** IWorkflowStore.StartAsync returns Result&lt;Guid&gt;; an over-cap InitialVariables bag or a colliding caller-supplied RunId is a Result failure, not an exception ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **workflow:** Thalos.NET.Workflow.Orm requires ZeroAlloc.Outbox and ZeroAlloc.Outbox.Orm 3.0.1 or later and ZeroAlloc.ORM 2.0.1 or later; outbox consumers must be on the lease-based 3.0, and outbox migration 2 add_outbox_lease must be applied before any 3.0 consumer starts ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **workflow:** WorkflowNodeDispatcher takes a required gates parameter after resolveCaller; pass an empty sequence for none ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **workflow:** WorkflowReferenceResolver and WorkflowNodeDispatcher take a required hostActions parameter; pass an empty sequence for none ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **workflow:** WorkflowRunStarter.StartAsync takes WorkflowRunStartOptions with a required StartedBy; the five-argument overload is removed ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))
* **workflow:** WorkflowStartRequest.StartedBy is required; the positional IWorkflowStore.StartAsync overload is removed from IWorkflowStore and OrmWorkflowStore ([8f3b6d4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8f3b6d48da0c927b0b32e016ed2dfb4866db65d6))

## [0.10.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.9.0...v0.10.0) (2026-09-24)


### ⚠ BREAKING CHANGES

* ISkillStore has a new member; custom stores must implement GetVersionAsync.

### Features

* pin workflow runs to skill versions, charter revisions and documents ([#163](https://github.com/MarcelRoozekrans/Thalos.NET/issues/163)) ([97d584b](https://github.com/MarcelRoozekrans/Thalos.NET/commit/97d584b6a444cb530361d4a2efff590dd7a3af26))

## [0.9.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.8.0...v0.9.0) (2026-09-23)


### ⚠ BREAKING CHANGES

* **workflow:** IWorkflowStore.StartAsync takes an IReadOnlyDictionary<string, object?>? initialVariables parameter before its CancellationToken. Every implementer and every call site must pass it; pass null to keep the old behaviour. It throws ArgumentException for a bag over the run key cap.

### Features

* **workflow:** carry variables through the dispatch path ([#158](https://github.com/MarcelRoozekrans/Thalos.NET/issues/158)) ([8c5a7b4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8c5a7b40208f45e3f6548ab30dc2e4994bb803fb))

## [0.8.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.7.0...v0.8.0) (2026-09-23)


### ⚠ BREAKING CHANGES

* **memory:** IMemoryService.RecallAsync returns Result<MemoryRecallResult, AgentError> instead of Result<IReadOnlyList<RecalledMemory>, AgentError>. Callers read result.Value.Memories and result.Value.Tier. Every implementer and test fake is updated.

### Features

* **memory:** stable memory owner and degraded recall ([#151](https://github.com/MarcelRoozekrans/Thalos.NET/issues/151)) ([a8b9c60](https://github.com/MarcelRoozekrans/Thalos.NET/commit/a8b9c600de0508a0799fe3f8cd3e1209311af20a))

## [0.7.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.6.0...v0.7.0) (2026-09-22)


### Features

* **workflow:** durable process-graph engine for Thalos.NET ([#147](https://github.com/MarcelRoozekrans/Thalos.NET/issues/147)) ([960add9](https://github.com/MarcelRoozekrans/Thalos.NET/commit/960add9254ffb0920b676cceef79ed544daf1035))

## [0.6.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.5.1...v0.6.0) (2026-09-21)


### Features

* **git:** add local git write capability for agents ([#142](https://github.com/MarcelRoozekrans/Thalos.NET/issues/142)) ([b944d7a](https://github.com/MarcelRoozekrans/Thalos.NET/commit/b944d7af0d1a57f36b08d63c20144a81f5ea4f68))

## [0.5.1](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.5.0...v0.5.1) (2026-09-20)


### Bug Fixes

* **telegram:** resolve bot requests against the configured base address ([#120](https://github.com/MarcelRoozekrans/Thalos.NET/issues/120)) ([7a43da2](https://github.com/MarcelRoozekrans/Thalos.NET/commit/7a43da288247d12fab65b9c67ee1e54c3bcb549f))

## [0.5.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.4.0...v0.5.0) (2026-09-17)


### Features

* **subagents:** detached agent runs with depth, budget and deadline guards ([#99](https://github.com/MarcelRoozekrans/Thalos.NET/issues/99)) ([be07faf](https://github.com/MarcelRoozekrans/Thalos.NET/commit/be07faff2cb177f09e8e0d7c3262ef774427f411))


### Bug Fixes

* **tests:** unbreak main after the AI.Sentinel 2.3.0 and Rag.NET 1.0.0 bumps ([#100](https://github.com/MarcelRoozekrans/Thalos.NET/issues/100)) ([1147333](https://github.com/MarcelRoozekrans/Thalos.NET/commit/1147333da714509886fbf12f7aa5d5fa59b8bfde))


### Miscellaneous Chores

* set the release version ([edadac9](https://github.com/MarcelRoozekrans/Thalos.NET/commit/edadac9030d265f00c380ebe31c9cf77b5488732))

## [0.4.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.3.0...v0.4.0) (2026-08-21)


### ⚠ BREAKING CHANGES

* **abstractions:** `IChannelAdapter.DeliverAsync` is re-keyed from `SessionId` to `ConversationId`.
  An adapter addresses a *conversation* — a chat, a socket, a terminal — and most of what a channel
  must say (`/help`, an unknown command, the busy notice, "that session had already ended") belongs
  to a conversation with **no** session, or none by the time the notice is sent. The session-keyed
  seam could only carry those by inventing a `SessionId` bound to nothing, which an adapter then
  failed to resolve and dropped **silently** — every operator notice lost. A `ConversationId` comes
  from the `InboundMessage` the channel produced, or from the binding.
  `IConversationMap.GetBySessionAsync`, which existed only to serve the old key, is **removed**.
  0.3.0 shipped `IChannelAdapter` as a declared seam with zero implementations, so nothing was
  running against the old signature.

### Features

* **channels:** Thalos.NET.Channels and Thalos.NET.Channels.Telegram ([#41](https://github.com/MarcelRoozekrans/Thalos.NET/issues/41)) ([9bf872c](https://github.com/MarcelRoozekrans/Thalos.NET/commit/9bf872caa5bc0b763af3dfd4646754267c20bfd0))


### Bug Fixes

* **ci:** read release-please config so 0.x breaking changes bump minor ([03ad60a](https://github.com/MarcelRoozekrans/Thalos.NET/commit/03ad60a36504963a399ed0c29e60bc8aff37ef6f))

## [0.3.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.2.0...v0.3.0) (2026-08-18)


### Features

* **skills:** Thalos.NET.Skills — agent-scoped procedure documents ([#28](https://github.com/MarcelRoozekrans/Thalos.NET/issues/28)) ([904cbf5](https://github.com/MarcelRoozekrans/Thalos.NET/commit/904cbf571a3429de93c2db7f57e44ae45a87f772))
* **abstractions:** `AgentDefinition` gains `Skills`, a glob allow-list over skill names. It is additive
  and defaults to **empty**, so definitions written for 0.2.0 behave exactly as before — unlike `Tools`,
  an agent opts into a skill catalogue explicitly, because a catalogue costs tokens on every turn.
* **memory:** `MemoryRecallBlock` now neutralises `<skills` and `</skills` as well as its own tag.
  Recalled memory text is untrusted, and from 0.3.0 the `<skills>` block carries meaning in the prompt,
  so without this a stored memory could forge a skill entry beside the real catalogue. The pattern also
  gained a word boundary, which stops it over-escaping unrelated text such as `<memoriesX`. Escaping is
  therefore slightly different from 0.2.0 for text that was never a tag.

### Bug Fixes

* unbreak main after the AwesomeAssertions v9 major bump ([#25](https://github.com/MarcelRoozekrans/Thalos.NET/issues/25)) ([119375d](https://github.com/MarcelRoozekrans/Thalos.NET/commit/119375dd9afe969e5c48baf92c0fa302c71be96c))


### Miscellaneous Chores

* set the release version ([e60209c](https://github.com/MarcelRoozekrans/Thalos.NET/commit/e60209ce49000569c8d2c65c9a3c977d7d80aff5))

## [0.2.0](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.1.1...v0.2.0) (2026-08-17)


### Features

* **abstractions:** MemoryId, memory error codes/events, AgentMemorySettings, content scanner port ([69673cd](https://github.com/MarcelRoozekrans/Thalos.NET/commit/69673cd2c17c32b73de737791e9b1f427f19cc89))
* **core:** AgentFactory attaches IAgentContextProviderSource providers; memory settings in identity ([a3aadef](https://github.com/MarcelRoozekrans/Thalos.NET/commit/a3aadefe9fb53c0ff7dc039e8c038b2df7119489))
* **core:** TurnScope carries the agent id and accepts events from extensions ([aea1290](https://github.com/MarcelRoozekrans/Thalos.NET/commit/aea129012bcfd6db90c05d70358835a3a161fdf5))
* **memory-ragnet:** probe with dimension check; Postgres/transport error mapping, no raw messages ([97d5e9b](https://github.com/MarcelRoozekrans/Thalos.NET/commit/97d5e9b42f97d28b46d73aa6710ab1db6baefbdf))
* **memory-ragnet:** RagNetMemoryIndex — upsert/search/remove over PgVectorStore, owner partitions ([ace072e](https://github.com/MarcelRoozekrans/Thalos.NET/commit/ace072e525607d664b86b46afb8c4a0b953f395a))
* **memory-ragnet:** UseRagNetMemory with keyed PgVectorStore and fail-fast schema initializer ([7dfa66f](https://github.com/MarcelRoozekrans/Thalos.NET/commit/7dfa66f8983a785968ffca0de79ffd8f2966e369))
* **memory:** dedupe on remember — same owner, threshold 0.95, refresh instead of insert ([629f511](https://github.com/MarcelRoozekrans/Thalos.NET/commit/629f511442dbb7d8a000c305b48ab8d78ed36fe0))
* **memory:** forget (soft/hard, owner check), list, reindex with batched upsert ([9ceb9e5](https://github.com/MarcelRoozekrans/Thalos.NET/commit/9ceb9e50da3b7ad78bc054d41f0c1f43809a9322))
* **memory:** IMemoryIndex, InMemoryMemoryIndex (cosine), UnavailableMemoryIndex, contract tests ([ad47a76](https://github.com/MarcelRoozekrans/Thalos.NET/commit/ad47a76ecb6d5e85ecf3df4d7811e52678de8d1c))
* **memory:** IMemoryService and MemoryService.RememberAsync with index-pending fallback and events ([a631390](https://github.com/MarcelRoozekrans/Thalos.NET/commit/a631390ee26b2506ce11623b214ae5cebacdea4b))
* **memory:** IMemoryStore port, InMemoryMemoryStore and reusable MemoryStoreContractTests ([e6ecb27](https://github.com/MarcelRoozekrans/Thalos.NET/commit/e6ecb27ead3931138956d322acb9e65482610724))
* **memory:** memory model — kinds, validated record, scope, queries, requests, options, rules ([a7fb623](https://github.com/MarcelRoozekrans/Thalos.NET/commit/a7fb6239e31fe610675dc79c7554789d0dbcfef7))
* **memory:** memory tool source with remember/recall scoped to the turn caller ([b5afebe](https://github.com/MarcelRoozekrans/Thalos.NET/commit/b5afebe38a2e322a76cbc38fdca9046a7efdce8b))
* **memory:** memory__forget and memory__list; anonymous refusal; authorization through the catalog ([02915d7](https://github.com/MarcelRoozekrans/Thalos.NET/commit/02915d79d80aeb79c61b33432dfd17262e7075e0))
* **memory:** MemoryContextProvider injects a delimited, budgeted memories block per turn ([c6f290b](https://github.com/MarcelRoozekrans/Thalos.NET/commit/c6f290b397065dcdf0e908db1664dc17b3c8b66c))
* **memory:** recall failure isolation, quarantine drop, per-agent MemoryContextProviderSource ([3f2e905](https://github.com/MarcelRoozekrans/Thalos.NET/commit/3f2e905bf4a27bec28bf312b6ea5a1dc21bf67c2))
* **memory:** RecallAsync — scoped search, hydration, ordering, TopK/MaxChars budget, MarkRecalled ([9022d16](https://github.com/MarcelRoozekrans/Thalos.NET/commit/9022d16cdb33ba0c78d8d46b42783407fdf63e2b))
* **memory:** Thalos.NET.Memory and Thalos.NET.Memory.RagNet (phase 1.2) ([b639b34](https://github.com/MarcelRoozekrans/Thalos.NET/commit/b639b3462952baee9abde57cbbb1f4675df201d0))
* **memory:** UseMemory/UseMemoryStore/UseMemoryIndex builder extensions with generated registration ([c3a6e2f](https://github.com/MarcelRoozekrans/Thalos.NET/commit/c3a6e2f243df803cf1cad17a4f9042aae5506701))
* **sentinel:** IUntrustedContentScanner over the detection pipeline for recalled memories ([f111406](https://github.com/MarcelRoozekrans/Thalos.NET/commit/f111406e02ed57ab83cfea21240406af859fd760))
* **testing:** deterministic HashedBagOfWordsEmbeddingGenerator for memory tests ([55338ac](https://github.com/MarcelRoozekrans/Thalos.NET/commit/55338acf507ce8a07a9c975f0d5893f266e9b3c2))


### Bug Fixes

* **memory-ragnet:** last-wins re-registration, accurate init errors, batch dedupe, lifecycle init ([979a70d](https://github.com/MarcelRoozekrans/Thalos.NET/commit/979a70db989d7483e89f0b009b4145eaebcba939))
* **memory-ragnet:** order equal-score hits by id like InMemoryMemoryIndex ([bfce3b3](https://github.com/MarcelRoozekrans/Thalos.NET/commit/bfce3b3fc1b15625c2996d5690b6d54dc8730a47))
* **memory:** log clear-pending failures, guard dedupe threshold and MaxChars, deterministic ties ([f5397a9](https://github.com/MarcelRoozekrans/Thalos.NET/commit/f5397a927f5de9f68787d9f3e6887fc3130bd4d9))
* **memory:** normalise tags to lower-case, cap Source, harden model tests (review follow-ups) ([3fbb61e](https://github.com/MarcelRoozekrans/Thalos.NET/commit/3fbb61ea230ae4e3033da733066ce2368ee2162b))
* **memory:** reindex maps a store that throws mid-stream to MemoryStoreFailed instead of throwing ([1412b78](https://github.com/MarcelRoozekrans/Thalos.NET/commit/1412b78c6fa5af811ea0328f8254b02a8f317f9a))
* **memory:** soft forget marks IndexPending, TopK &lt;= 0 means 1, StreamAsync and text-copy contracts ([7a54d6f](https://github.com/MarcelRoozekrans/Thalos.NET/commit/7a54d6feb185ece78cbb78703d8e5f142f2190f5))
* **memory:** store contract hardening — query-tag normalisation, delete race, tie-break docs ([0fa994d](https://github.com/MarcelRoozekrans/Thalos.NET/commit/0fa994d6db1fefdf864e9ad9cda5674a0e063eed))
* **memory:** tool list honours scope visibility, recall/list scanned and delimited, sanitiser fixes ([52c3cf8](https://github.com/MarcelRoozekrans/Thalos.NET/commit/52c3cf8ac7cd091d6c24f61d2f669f5fe1b94509))


### Miscellaneous Chores

* set the release version ([4f06277](https://github.com/MarcelRoozekrans/Thalos.NET/commit/4f06277408e9d62fc8bc87cec45473b31721620b))

## [0.1.1](https://github.com/MarcelRoozekrans/Thalos.NET/compare/v0.1.0...v0.1.1) (2026-08-17)


### Bug Fixes

* **release:** honour the release tag on a detached checkout so a tag dispatch can publish ([67fbfb7](https://github.com/MarcelRoozekrans/Thalos.NET/commit/67fbfb72ed8993a9d6f65c8ddaca6c20b1227b13))

## 0.1.0 (2026-08-17)


### Features

* **abstractions:** AgentError, AgentErrorCode, AgentTurnException ([dc786ca](https://github.com/MarcelRoozekrans/Thalos.NET/commit/dc786caa37bbff291934ce9b4f7fb36089453dc4))
* **abstractions:** AgentTurnRequest/Result and AgentEvent hierarchy ([ab5ea55](https://github.com/MarcelRoozekrans/Thalos.NET/commit/ab5ea55fbdded93ea4e7ca38d6c0cd03d67a5382))
* **abstractions:** runtime, store, tool, provider, decorator, authorizer, publisher, channel ports and notifications ([498ddf1](https://github.com/MarcelRoozekrans/Thalos.NET/commit/498ddf111b2e62dc8fc77306bbc2829664cb2912))
* **abstractions:** session record, turn usage, tool-call summary, validated AgentDefinition ([750cfef](https://github.com/MarcelRoozekrans/Thalos.NET/commit/750cfef22797b424cce91cb7a2844f1460f0364c))
* **abstractions:** typed ids AgentId, SessionId, TurnId, ToolCallId ([c286c67](https://github.com/MarcelRoozekrans/Thalos.NET/commit/c286c67ddb733ab6706cfe64e44d14eedf6a04f8))
* **anthropic:** Anthropic chat-client provider and UseAnthropic builder extension ([02124bb](https://github.com/MarcelRoozekrans/Thalos.NET/commit/02124bb7719043aacd6d80a455425ed799a9f628))
* **core:** AgentEventHub (ZeroAlloc.AsyncEvents) and null notification publisher ([7884ba1](https://github.com/MarcelRoozekrans/Thalos.NET/commit/7884ba174f96f628de6f673b2414de8ac04cd69c))
* **core:** AgentFactory composing provider, decorators and MAF ChatClientAgent ([9afff07](https://github.com/MarcelRoozekrans/Thalos.NET/commit/9afff07f9440cdd57967ef7e1f40dfa0d38c35c9))
* **core:** AuthorizingAIFunction — tool authorization + events at the function boundary ([cf0db95](https://github.com/MarcelRoozekrans/Thalos.NET/commit/cf0db95630f5ac85b2261441d704a067278e2097))
* **core:** glob matcher, ToolPolicyBinding, DefaultToolAuthorizer over ZeroAlloc.Authorization policies ([8e0298b](https://github.com/MarcelRoozekrans/Thalos.NET/commit/8e0298b148288a2dba91fb329a6a03baa3ac8114))
* **core:** InMemorySessionStore + reusable SessionStoreContractTests in Thalos.NET.Testing ([647b477](https://github.com/MarcelRoozekrans/Thalos.NET/commit/647b477d587d0aaff1f16ee8cb8838de50803f0d))
* **core:** LocalToolSource — in-process [ThalosTool] methods with per-invocation DI scope ([f49e1c5](https://github.com/MarcelRoozekrans/Thalos.NET/commit/f49e1c5d0bbc15519d17329d55d5a5ec466f9067))
* **core:** SessionStoreChatHistoryProvider bridging MAF sessions to IAgentSessionStore ([42d0c2a](https://github.com/MarcelRoozekrans/Thalos.NET/commit/42d0c2a96d636f5687d04d82e86a85208df01dc0))
* **core:** source-generated AgentSessionMachine with rehydration ([7b16323](https://github.com/MarcelRoozekrans/Thalos.NET/commit/7b163232c62b725f7d22203dac37e2cb4fa26485))
* **core:** ThalosAgentRuntime — sessions, buffered + streaming turns, telemetry ([65fb059](https://github.com/MarcelRoozekrans/Thalos.NET/commit/65fb05993361ec9d3e736ab353c2a013f7743671))
* **core:** ThalosOptions, ThalosBuilder, AddThalos with Inject-generated core registration and telemetry-wrapped store ([c923e9c](https://github.com/MarcelRoozekrans/Thalos.NET/commit/c923e9cb4312612c27552bd4ccee6054229d380e))
* **core:** ToolCatalog with source prefixing, allow-list globs and authorization wrapping ([b4ddd49](https://github.com/MarcelRoozekrans/Thalos.NET/commit/b4ddd49e899c3aa3895210aa8f6faeabf698511b))
* **core:** TurnScope ambient turn context with tool-event channel ([3b67eee](https://github.com/MarcelRoozekrans/Thalos.NET/commit/3b67eee134d957611afff08da2ba46ff2134a523))
* **mcp:** McpToolSource (stdio/http), .mcp.json loader, builder extensions, stdio test server ([fa7c8cd](https://github.com/MarcelRoozekrans/Thalos.NET/commit/fa7c8cd73a25c724e421531bca956641b9fe47a0))
* **sentinel:** AI.Sentinel decorator with quarantine → AgentError mapping ([522045c](https://github.com/MarcelRoozekrans/Thalos.NET/commit/522045c04ff7b1a912dc5846ea880ef00e1b8df4))
* **testing:** ScriptedChatClient deterministic IChatClient ([a00645e](https://github.com/MarcelRoozekrans/Thalos.NET/commit/a00645ec7cf59bb1c65d541e963a4b7a50af1b0c))


### Bug Fixes

* **anthropic,mcp:** shared AnthropicClient ownership, MCP source lifecycle hardening, shutdown timeout, injectable env ([184ffd2](https://github.com/MarcelRoozekrans/Thalos.NET/commit/184ffd2b3730ec98f790b7068b94a3d1811cfcac))
* **build:** Testing package via xunit.extensibility.core (no runtimeconfig; pack --no-build works on CI); SDK pin resolvable locally, renovate ignores dotnet-sdk ([603b5d9](https://github.com/MarcelRoozekrans/Thalos.NET/commit/603b5d9e463a1196d9c5cde87682f2a3e2332d66))
* **core:** fail agent build on tool-source failure, CAS session claim, no raw exception detail, usage on failed turns ([9df7937](https://github.com/MarcelRoozekrans/Thalos.NET/commit/9df79374a46405730f763ea12df6b609996ed765))
* **core:** hub isolates foreign OCEs, factory survives thrown builds, value-compare definitions ([f0f7e1e](https://github.com/MarcelRoozekrans/Thalos.NET/commit/f0f7e1e6b7f0f7c256d76fa15eae80cb5e0124a6))
* **core:** isolate hub subscribers, single-flight AgentFactory with pipeline ownership, history-provider hardening, docs ([ab0b5ed](https://github.com/MarcelRoozekrans/Thalos.NET/commit/ab0b5ed4ddc7cac112eee8c69e595cc24ceb07e6))
* **core:** linear glob, audit tool-internal cancellations, safe previews, strict policy table, docs ([7edb6aa](https://github.com/MarcelRoozekrans/Thalos.NET/commit/7edb6aaeaadd27dc4f602ec58990aa331bb8d574))
* **core:** logging-optional runtime, post-persist close notification, clear duplicate-agent error, store fail-fast, TryAddEnumerable registrations ([ccd1976](https://github.com/MarcelRoozekrans/Thalos.NET/commit/ccd197668e3cf5e7771ad4cc91ea379acd8008d3))
* **core:** runtime session integrity on exceptional paths, provider-timeout mapping, telemetry, tests ([948fcc5](https://github.com/MarcelRoozekrans/Thalos.NET/commit/948fcc5f5586b27a1f9506b697d9ff484abffab3))
* **core:** tolerate post-persist notification failures; count last-resort failures ([63d2d8e](https://github.com/MarcelRoozekrans/Thalos.NET/commit/63d2d8ed95e0fa655cb21779f97f0c93dc73b804))
* **mcp:** connect-failure detail carries the exception type, not its message ([0f3a337](https://github.com/MarcelRoozekrans/Thalos.NET/commit/0f3a337d72332d23b58d491daa05560e2e562c74))
* **sentinel:** no reason text in AgentError detail, unwrap Sentinel wrapper, rate limit → ProviderError, innermost order, mapper unit tests ([c8e0ef4](https://github.com/MarcelRoozekrans/Thalos.NET/commit/c8e0ef4798c461e221b1bc6ccb919e135259ea10))


### Miscellaneous Chores

* set the first release version ([b0dd362](https://github.com/MarcelRoozekrans/Thalos.NET/commit/b0dd3626120fe33da2f783e91b8d8c62e0116261))
