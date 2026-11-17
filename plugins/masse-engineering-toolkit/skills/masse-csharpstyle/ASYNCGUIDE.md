# C# async implementation

Read the relevant sections when writing or reviewing asynchronous C# code. [C# Style](SKILL.md) owns these implementation conventions; [Software Architecture](../masse-softwarearchitecture/SKILL.md#cancellation-and-consistency) owns cancellation, concurrency, and commit/recovery design across boundaries. Scope changes to the task and preserve existing contracts.

## Async scheduling and task consumption

- Start independent asynchronous operations as early as possible once their inputs and preconditions are available; await them just before their results are needed.
- Preserve ordering, cancellation, resource lifetimes, and domain invariants. Do not overlap operations on non-thread-safe resources such as a shared EF Core `DbContext`, or start dependent work before its prerequisites complete.
- Retain and observe every started task, including failure or cancellation when another operation fails. Do not create fire-and-forget work or let it outlive its owning scope.
- Join independent tasks with `Task.WhenAll` where appropriate and bound fan-out to dependency capacity. Do not wrap naturally asynchronous I/O in `Task.Run` merely to make it concurrent.
- A `Task` or `Task<T>` can be awaited repeatedly without rerunning the operation. Consume each `ValueTask` or `ValueTask<T>` only once; do not mix awaiting it with `AsTask()`. For sharing or repeated awaits, call `AsTask()` once and reuse that `Task`.

## Async forwarding and await boundaries

- If refactoring leaves work entirely synchronous, suggest a synchronous signature only when the owned contract can safely change, updating its callers. Never replace genuine async I/O with blocking calls; preserve async signatures required by interfaces or frameworks.
- For a synchronous implementation of an async contract, use `Task.FromResult`, `Task.CompletedTask`, or a completed `ValueTask` matching the existing return type. Do not add `Task.Run` or change to `ValueTask` merely to avoid a completed task. Require a concrete allocation benefit before introducing `ValueTask`, considering every implementation and caller.
- Return a compatible task directly when only forwarding a call with no completion-scoped responsibility. A `Task<T>` can be returned as `Task` without awaiting just to discard the value.
- Retain awaits for result transformation, dependent work, completion-time exception handling, `finally` cleanup, and resource lifetimes. Returning an unfinished task from `using`/`await using` can dispose resources too soon. An outer forwarding await can be redundant while awaits inside delegates remain necessary.
- Do not remove awaits mechanically: argument evaluation, validation, or a dependency can throw before returning a task. Removing `async` can turn a faulted/canceled task into a synchronous exception. Preserve diagnostic boundaries and exception/cancellation timing rather than adding a workaround solely to remove an await.
- Keep tokens and forwarding unchanged. Verify completion ordering, synchronous and asynchronous failures, cancellation, and resource cleanup with focused tests. Do not claim a measured speedup from this readability change.

## Async names and cancellation

- Suffix application-owned methods returning `Task`, `Task<T>`, `ValueTask`, or `ValueTask<T>` with `Async`, including interfaces and direct forwarding methods without the `async` keyword. Async test methods are exempt. Preserve externally required names and established event/async-stream conventions; public renames are compatibility changes.
- Every application-owned async method and matching contract must accept a `CancellationToken`, including private helpers and task-returning methods without the `async` keyword. Optional defaults can preserve call compatibility, not excuse discarding an available request token.
- Follow existing parameter conventions. Explicitly forward the caller's token to capable operations: context creation, queries, saves, HTTP sends/reads, storage, locks, and retry infrastructure.
- Check cancellation before expensive work, inside long loops, and between tokenless calls. These checks do not interrupt an in-flight tokenless dependency; document its limitation.
- Recheck cancellation after awaited reads before applying results or starting later work. After writes/uploads, follow the domain's commit/recovery semantics instead of blindly throwing and obscuring a completed side effect.
- Honor framework-mandated override, event, test, and delegate signatures that cannot accept another parameter. Document exceptions and obtain a request/lifetime token from the supplied context where supported; do not invent invalid signatures.
- Keep purely synchronous work synchronous. If an application-owned async contract remains, its cancellation parameter is still required.
- Propagate caller cancellation as cancellation, not fabricated success, empty domain data, or an error-level log. Distinguish independent timeouts/failures when the caller has not canceled. Do not silently substitute `CancellationToken.None` for critical work.
- Verify already-canceled requests, in-flight cancellation, forwarding, and absence of unintended later side effects or misleading diagnostics. Report remaining signature/propagation gaps and tokenless boundaries.
