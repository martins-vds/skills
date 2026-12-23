---
description: "Protect identities, data boundaries and credentials in code, configuration and examples."
applyTo: "**,.github/**"
---

# Security and privacy

- Keep secrets in the project's approved secret store. Treat browser bundles and build-time client variables as public. Use synthetic examples and redact sensitive fields from diagnostics, reports and traces.
- Derive identity and permissions from trusted server-side context. Check the requested action and resource together. A client-supplied identifier or a hidden button is not authorization.
- In multi-tenant systems, constrain reads, writes, aggregates, exports, cache keys and background jobs to the authorized scope. Verify denied access has no unintended side effects.
- Validate type, size, allowed values and relationships at input boundaries. Parameterize database queries and use context-appropriate output encoding. Prefer safe rendering APIs over raw markup.
- Preserve existing transport, cookie, request-forgery and origin protections. For cookie-authenticated writes, use the established anti-forgery flow. Keep server-held provider tokens out of browser storage.
- Fail closed when authorization is missing or cannot be established. Return useful public errors without exposing private records, credentials or internal traces. Keep audit events limited to the necessary metadata.
- Use maintained libraries and approved dependency sources. Do not disable verification or weaken security checks to resolve a setup failure.
