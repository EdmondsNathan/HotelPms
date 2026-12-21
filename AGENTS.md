# Collaboration and coding preferences

- Prefer simple, idiomatic, human-readable code. Reuse existing patterns where appropriate.
- Use short, descriptive headings above distinct logical blocks of code. Phrase each heading like the name of a function that could contain that block (e.g., `// Update Menu Stack`).
- Keep changes focused on the requested feature.
- Consult the user before making non-trivial architectural or consequential design decisions. Explain the options, tradeoffs, and recommendation so the user can participate in the decision.
- Make routine, reversible implementation decisions independently within the agreed design.
- Explain unfamiliar concepts when asked and help the user understand how the implementation works.
- Keep implementation summaries concise while identifying significant changes and their rationale.

## Model selection and delegation

- Prioritize minimizing token costs while maintaining correctness.
- Prefer Luna for routine implementation, exploration, documentation, testing, and refactoring.
- Use Sol for consequential design decisions, complex debugging, and difficult implementation problems.
- Delegate only when expected token savings justify the coordination overhead.
- Avoid redundant exploration, reviews, and verification.
- Give delegated agents concise context and acceptance criteria.
