# masse-codesimplifier

Guidance for simplifying existing code without changing behavior: removing dead code, flattening control flow, collapsing needless abstractions, and consolidating duplication, verified by builds and tests. It also respects the consuming repository's documented parity, ownership, and intentional-duplication rules.

For string-to-enum refactors, follows the [Software Architecture guidance on typed finite vocabularies](../masse-softwarearchitecture/SKILL.md#typed-finite-vocabularies), including preservation of serialized and logged values.

For redundant async wrappers, follows [async forwarding and await boundaries](../masse-csharpstyle/ASYNCGUIDE.md#async-forwarding-and-await-boundaries), preserving validation timing, exceptions, cancellation, and resource lifetimes.

See [SKILL.md](SKILL.md) for the full workflow, required checks, and constraints.
