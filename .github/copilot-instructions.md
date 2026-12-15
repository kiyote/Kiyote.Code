# Copilot instructions for Kiyote.Code

- **API compatibility:** This is a personal library collection. Breaking public API changes are acceptable when they improve the design. Update affected callers, tests, and documentation in this repository rather than keeping old signatures solely for compatibility.
- **Design and dependencies:** Keep types focused, hide implementation details, and expose only what consumers need. Prefer the .NET runtime, standard libraries, and existing Kiyote libraries. Add third-party dependencies only when justified, and favor widely used, well-supported packages.
- **Performance:** Consider allocations, execution cost, and testability when changing hot paths. Benchmark meaningful tradeoffs. Prefer DI-friendly designs, but avoid abstractions that introduce needless allocation, boxing, or dispatch in tight loops.
- **Workflow and style:** Prefer IDE-aware tools for edits, refactoring, builds, and diagnostics. Prefer one class per file and name tests `Method_Condition_Expectation`. Prefer block-bodied methods.
- **Mathematics:** Prefer explicit interface implementations and collection expressions. When explicit implementations share logic, put it in a private `Do<MethodName>` helper.
