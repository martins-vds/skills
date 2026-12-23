# Model overlap

Use [xUnit integration](https://microsoft.github.io/coyote/how-to/unit-testing/) with `TestingEngine.Create(configuration, scenario)`, `Run()` and `ThrowIfBugFound()` for application cases. Emit reports before propagating a bug. A Coyote test attribute alone does not register an xUnit test. Avoid simultaneous engines in one process.

Create fresh mutable state inside each iteration. Warm expensive immutable fixtures before scheduling; delegate-based engines may not discover CLI initialization hooks. Use controlled tasks, explicit gates and observable milestones, not sleeps or immediate-success stubs. Await every task and release gates even on failure.

Example: block a shared producer after it starts, join a second consumer, cancel one waiter, then finish the producer. Verify the other consumer and a later cache read succeed with one production operation. Separately fail a producer and verify concurrent retries can share a new attempt. Advance an injected clock across expiry rather than sleeping.

Model only the external boundary. Verify the [double](https://microsoft.github.io/coyote/tutorials/mocks/mock-dependencies/) preserves cancellation and failure timing. Check rewriter support for the exact overload: if a controlled semaphore wait drops a cancellation token, keep a real-runtime queued cancellation test. Do not label a modeling artifact a production deadlock.
