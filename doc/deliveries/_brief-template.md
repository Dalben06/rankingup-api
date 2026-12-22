# <Step>: <subject>

**Approved on:** (empty until the owner approves)
**Step:** `doc/plan-main-workflow.md`, <step>
**Context:** `doc/business-map.md`, <section>
**Rules and decisions:** R__, tech plan decision __

## Goal
What will be ready, in two or three lines.

## Rules
Given / When / Then of each rule, copied from the spec, with limits and refusals (error code of each).

## Done when
The checks of the plan, one per line, each with the test that proves it.

## Decisions
What was agreed with the owner and is not in the docs yet, with the reason.

## Domain (`domain-developer`)
"None" if the business rules do not change.
- Types and methods to create or change, and the file to imitate.
- Error codes, events, persisted properties.
- Unit tests, by rule.

## Application, persistence and API (`api-developer`)
- Migration: next free number, tables, columns, constraints, effect on existing data.
- Repository methods and what they lock.
- Use cases, view models and mappings.
- Routes: method, path, who can call, status, body.
- Journeys and `.http` file.

## Reuse and delete
Existing code to reuse, and what this delivery makes useless. New packages with the reason, or "None".

## Contract changes for the web app
Routes and fields that are new, changed or removed. "None" if there are none.

## Out of this delivery

## Extra checks
What the verifier runs besides its full list.

## How I check it
Requests for the owner to run from the `.http` file, and what to expect.

## Progress
- [ ] domain-developer
- [ ] api-developer
- [ ] verifier
- [ ] checklist and docs

Questions answered during the delivery:
