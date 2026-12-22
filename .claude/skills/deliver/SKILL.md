---
name: deliver
description: Runs one step of doc/plan-main-workflow.md from the brief to the pull request, with the planner, domain-developer, api-developer, verifier and reviewer agents.
argument-hint: <step, for example 5.1a>
disable-model-invocation: true
---

# Deliver: from the plan to the pull request

Step requested: $ARGUMENTS

You coordinate. **Do not write code, and do not read the spec or the code in this conversation**: the agents do, each in its own context. Keep here only paths, decisions and short reports. Talk to the owner in Portuguese; files are in English.

Call one agent at a time and wait for it. Run one step only: never start the next one unasked.

If no step was given, show the ones not done in `doc/checklist.md` and ask which.

## 1. Check that it can start

- The step exists in `doc/plan-main-workflow.md`, is not done, and does not depend on one that is not. Otherwise stop and say so; for something new, suggest `/plan-delivery`.
- `git status` is clean. If there are changes on another subject, stop and ask.
- `gh run list --workflow ci.yml --branch main --limit 1` is green. If not, stop: `main` is fixed first, in its own pull request.
- If `doc/deliveries/<step>-brief.md` exists, resume from its progress.

## 2. Brief

1. Create the branch `feat/<step>-<subject>` (lowercase) from an updated `main`, if not already on it.
2. Call **`planner`** with the step. Take its questions to the owner, a few at a time, with its recommendations, and send the answers back to the same agent until no question changes the result.
3. If the planner split the step, this delivery is the first part only.
4. **Stop, show the summary and ask for approval.** Say that approving authorizes this delivery up to the reviewer opening the pull request. Call no other agent before that.

Once approved, write the date in the brief.

## 3. Implement

1. **`domain-developer`** with the path of the brief, if its Domain part is not empty.
2. **`api-developer`** with the path of the brief and the contract the first one returned.

Update the brief's progress after each.

- **A question came back:** answer if the brief does; otherwise ask the owner. Record the answer in the brief and continue the same agent.
- **It failed twice at the same point:** stop and show the owner what happened, with your hypothesis.

## 4. Verify

1. Call **`verifier`** with the path of the brief. A failure goes back to the developer of that layer with the exact error. Repeat until every check is `passed` or `not needed`.
2. A vulnerability in a package the delivery did not touch is not part of it: stop and propose a separate pull request, merged first.
3. An agent's summary is not proof: read `git diff --stat` and confirm that only what should change did.
4. Update `doc/checklist.md`: tick an item only if its check ran and passed, with its evidence line; leave the pull request number out for now. Update `doc/current-state.md`, `doc/business-map.md`, `CLAUDE.md` and `AGENTS.md` only where they became false.

## 5. Review and publish

Call **`reviewer`** with the path of the brief, the verifier's full report and the explicit request to **review and, if approved, publish**. Approving the brief already authorized this; do not ask again.

- **Only the reviewer commits, pushes and opens the pull request**, even if it cannot.
- **Rejected:** send the findings to the developer of that layer, run `verifier` again and return to the reviewer with the new report. A change of behavior is the owner's decision.
- **Rejected three times, or the push or CI failed for something outside the delivery:** stop and show the owner.
- **Published:** add the pull request number to the evidence lines and ask the reviewer to publish that documentation-only commit. Then show the owner the link, the CI result, test numbers, minor findings, pending items, the contract changes for the web app and "How I check it".

The merge is always the owner's. If they ask for changes, use the same agents and go through the verifier and the reviewer again; the same pull request is updated.
