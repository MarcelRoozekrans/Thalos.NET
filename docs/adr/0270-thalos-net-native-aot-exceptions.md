# ADR-270: Thalos.NET's remaining Native AOT exceptions

## Status

accepted (2026-12-15)

## Context

Product-line ADR-221 rules out runtime reflection, and ADR-222 asks every library to be Native AOT compatible or to say in its own ADR why not yet. Eighteen of Thalos.NET's nineteen packages build with `IsAotCompatible`, with trim and AOT warnings as errors. A conformance check on 2026-12-13 ([#665](https://github.com/MarcelRoozekrans/Thalos.NET/issues/665)) found three places that do not meet the rules:

1. Reflection-based tool discovery. `LocalToolSource` finds `[ThalosTool]` methods with `GetMethods` and `GetCustomAttribute`, creates the tool class with `ActivatorUtilities`, and serializes arguments with reflection-based JSON, so it carries `[RequiresUnreferencedCode]` and `[RequiresDynamicCode]`. It is public API through `ThalosBuilder.AddLocalTools(string, params Type[])` and Thalos.NET.Sandbox's `AddRemoteRunTools(ThalosBuilder, string, Type)`. Since 0.18.0 the binder forms `AddLocalTools<TTools>`, `AddRemoteRunTools<TTools>` and `LocalToolSources.Create<TTools>` offer the same tools without method enumeration and without reflection-based JSON, and they are trim- and AOT-safe. They still read metadata at run time: `LocalToolSource<TTools>` calls `GetParameters()` and `GetCustomAttribute<ThalosToolAttribute>()` on each bound method, creates the tool class with `ActivatorUtilities.CreateInstance<TTools>` (public constructors kept through `[DynamicallyAccessedMembers]`), and passes each bound delegate to Microsoft.Extensions.AI's `AIFunctionFactory.Create`, which builds the tool's schema and invoker by reflecting over the delegate's method.
2. `DefaultToolAuthorizer` reads each policy's `[Policy]` name with `GetCustomAttribute`, once, when it is built. ZeroAlloc.Authorization's generator emits no map from policy type to name, so there is no generated source to read the name from.
3. Thalos.NET.Testing references xunit (`xunit.extensibility.core`) on purpose: it gives test projects `[Fact]`-style helpers for agents. It is the one packable project without `IsAotCompatible`.

## Decision

* The `Type` overloads of `AddLocalTools` and `AddRemoteRunTools`, and the public `LocalToolSource` class, are `[Obsolete]` from now on, pointing to the binder forms. They are removed in the next breaking release ([#672](https://github.com/MarcelRoozekrans/Thalos.NET/issues/672)).
* The binder forms keep their metadata reads as an exception to ADR-221, and so does the way they build a tool class: `ActivatorUtilities.CreateInstance<TTools>`, which finds the constructor by reflection. They touch only the members a binder names and the constructors of `TTools`, so trimming keeps them and the trim and AOT analyzers report nothing. Building the tool class without reflection would need a factory from the host, which is new API. `AIFunctionFactory` reflects over the same delegate in any case; removing the reads would mean a Thalos generator that emits each tool's schema and invoker in place of `AIFunctionFactory`.
* `DefaultToolAuthorizer` keeps its `[Policy]` read for now. It runs once per authorizer, on types the container already constructed, so trimming keeps the attribute and the trim analyzer reports nothing. It is replaced when a generated type-to-name map exists, either from ZeroAlloc.Authorization or from a Thalos generator like the one AI.Sentinel ships for the same lookup.
* Thalos.NET.Testing is exempt from `IsAotCompatible`. It is only referenced by test projects, which run on the JIT, and xunit is not trimming-safe.
* `AddThalos` constructs `ThalosAgentRuntime` with its constructor, not with `ActivatorUtilities.CreateInstance`, so the runtime itself needs no reflection.
* Native AOT stays the goal for every runtime package. Once the obsolete overloads are gone and the authorizer has a generated map, the binder forms' metadata reads and tool-class construction are the only exception left, and they go only if a Thalos generator replaces `AIFunctionFactory` and builds the tool classes.

## Consequences

* Hosts that use the `Type` overloads get a CS0618 warning that names the replacement; with warnings as errors they move to the binder forms or suppress the warning until the removal.
* Until the removal, Thalos.NET's own tests keep covering the reflection path, under a file-level CS0618 suppression.
* A new package must build with `IsAotCompatible`, unless this ADR is amended to list it.
