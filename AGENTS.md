# Collaboration and coding preferences

- Prefer simple, idiomatic, human-readable code. Reuse existing patterns where appropriate.
- Use short, descriptive headings above distinct logical blocks of code. Phrase each heading like the name of a function that could contain that block (e.g., `// Update Menu Stack`).
- Keep changes focused on the requested feature.
- Consult the user before making non-trivial architectural or consequential design decisions. Explain the options, tradeoffs, and recommendation so the user can participate in the decision.
- Make routine, reversible implementation decisions independently within the agreed design.
- Explain unfamiliar concepts when asked and help the user understand how the implementation works.
- Keep implementation summaries concise while identifying significant changes and their rationale.

## Model delegation

- Use Sol for architectural decisions, feature planning, complex debugging, and consequential code reviews.
- Delegate well-defined implementation tasks to Luna.
- Delegate when it meaningfully improves cost, speed, or quality.
- Handle trivial changes directly when delegation would introduce unnecessary overhead.
- Provide delegated agents with relevant context, implementation requirements, and acceptance criteria.
- Escalate unresolved design decisions and complex implementation problems to Sol.
