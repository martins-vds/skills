---
description: "Choose object boundaries and design patterns that simplify real changes."
applyTo: "**/*.cs,**/*.java,**/*.py,**/*.js,**/*.jsx,**/*.ts,**/*.tsx"
---

# Object-oriented design

- Start with the responsibility and the invariant it protects. Keep state changes beside the rules that make them valid. Prefer a simple function or value when no object lifecycle is needed.
- Separate independently changing policies from stable coordination. Use small contracts shaped by consumers, not an interface for every class.
- Prefer composition when behaviors vary independently. Use inheritance only when every subtype honors the same preconditions, results, error semantics and resource ownership.
- Choose a pattern for a demonstrated need. An adapter can translate an external API into local terms; a strategy can isolate interchangeable policies; a factory can centralize construction that must enforce shared invariants. Keep a straightforward conditional when it is clearer.
- Make dependencies and lifetimes visible. Avoid global mutable state and hidden service lookups. Keep infrastructure details out of business decisions.
- Refactor in small steps against tests of public behavior. Explain the trade-off if a new abstraction adds indirection, and remove layers that only forward calls without protecting a contract.
