# 0001. The language model never calculates or validates the CUFE

- Status: accepted
- Date: 2026-12-30

## Context

The CUFE is a SHA-384 hash. One different character changes the whole value.
Language models can explain a rule well, but they do not calculate hashes reliably
and can sound certain when they are wrong.

## Decision

Deterministic code decides whether each rule passes. The model receives that result and explains it.
It cannot change a rule status.

## Consequences

- Every validation result can be tested and repeated.
- The API is useful even when the model is unavailable.
- Each new rule needs code. The model cannot cover a missing one.
