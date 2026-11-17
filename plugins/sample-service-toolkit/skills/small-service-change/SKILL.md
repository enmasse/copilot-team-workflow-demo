---
name: small-service-change
description: Make a bounded change to the synthetic Node.js sample service while following its existing structure and tests.
---

# Small service change

Use this guidance when making a small, well-scoped change to the sample service.

1. Read the relevant source and tests before editing. Treat the repository as the source of truth for its current behavior.
2. Restate the requested behavior and identify the smallest set of files needed.
3. Keep the change consistent with the existing Node.js built-in-only implementation. Do not add a package or external service for this demo.
4. Add or update a test for observable behavior. Keep unrelated routes and response formats unchanged.
5. Run `node --test` from `sample-project/` and report the exact result. If it fails, explain the failure rather than claiming success.
6. Summarize the behavior changed, files touched, and any remaining limitation.

This is fictional example guidance, not a company or production standard.
