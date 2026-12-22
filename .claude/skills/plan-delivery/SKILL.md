---
name: plan-delivery
description: Works a new idea or a cleanup out with the owner and, once approved, turns it into spec rules, decisions and build plan steps, with the planner agent.
argument-hint: <idea, or path of a draft in doc/ideas>
disable-model-invocation: true
---

# Plan: from the idea to the documentation

Request: $ARGUMENTS

You talk to the owner; the **`planner`** agent reads and thinks. **No code is written here.** The result is rules and steps clear enough for `/deliver` to run in another session. Talk to the owner in Portuguese; files are in English.

If the request is empty, list the drafts in `doc/ideas/`, if any, and ask which to resume or what the new idea is.

## 1. Discuss

1. Call **`planner`** with the owner's words, unchanged, and the draft's path if there is one.
2. Take its questions to the owner, a few at a time, with its recommendation. Point out conflicts with rules, decisions and scope. If the idea is bad or too big, say so and propose a smaller one.
3. Send the answers back to the same agent, and repeat until no question changes the behavior.
4. If it will not end in this session, ask the planner to save `doc/ideas/<subject>.md`: problem, proposal, options considered, decisions, open questions.

## 2. Propose and wait

Show the new and changed rules with their criteria, the steps with dependencies and order, what the web app will notice, and what is left out.

**Stop and ask for approval.** Until the owner approves in this conversation, only the draft may change.

## 3. Document, once approved

If on `main` or on a branch of another subject, create `docs/<subject>` from an updated `main`. Then ask the same `planner`, saying the owner approved, to write:

1. **`doc/spec-main-workflow.md`:** rules, behavior only. R1–R31 are shared with the web app: list a change to them as pending there, and do not edit that repository.
2. **`doc/product-decisions.md`** or **`doc/tech-plan.md`:** each decision, with date and reason.
3. **`doc/plan-main-workflow.md`** and **`doc/checklist.md`:** the new steps with "Done when", unticked. One step is one small pull request.
4. **`doc/business-map.md`**, **`doc/future-feature.md`**, **`doc/tech-backlog.md`:** only if they change.

Read `git diff` as someone who did not see the conversation: is every decision in some document? Show a summary and say which step to `/deliver`. Do not commit unless the owner asks.
