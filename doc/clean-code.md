# Rank Up — Clean Code Standard

What "clean" means in this repository, for people and agents. The goal is **less code that is easier to
change**: every line earns its place. Fewer lines never at the cost of a clear name, a test, or the
transaction order.

Applies to new code and to the code a delivery touches. Do not clean unrelated files in the same pull
request: cleanups have their own (see item 8 of [tech-backlog.md](tech-backlog.md)).

## SOLID, here

| | In this repository |
|---|---|
| **S** — one responsibility | The controller speaks HTTP, the application service coordinates a use case, the aggregate decides, the repository speaks SQL. A service with more than about six dependencies is usually two services. |
| **O** — open to extension | A new variation (ranking kind, match origin, group tie-break) enters as a new type or as data, not as one more `bool` parameter or a `switch` repeated in several places. |
| **L** — substitution | An override keeps the promise of its base. One that does nothing or throws means the base is wrong. |
| **I** — small interfaces | An interface has what its callers use. No method "for later". |
| **D** — depend on abstractions | Domain and Application own the interfaces that Infrastructure and Api implement. An interface that crosses no layer and has one implementation is not needed (`SessionQueueMatchmaker` has none). |

**Flexibility comes from small parts, not from predictions.** Create an abstraction when the second real case
exists; extract duplication when it appears the third time, or the second if it is a business rule.

## Fewer lines

- **Primary constructors** instead of a field, a parameter and an assignment per dependency:
  `public sealed class ClubAppService(IClubRepository clubs, IUnitOfWork unitOfWork) : IClubAppService`.
- **Load or refuse** in one line:
  `var club = await clubs.GetById(id) ?? throw new BusinessRuleException(ClubErrors.NotFound);`
- **Leave early.** Refuse first, then the happy path without nesting. No `else` after a `return`.
- **No condition that is always true**, such as checking `Valid` on a `Notifiable` nobody added to.
- **Decide once.** When several properties repeat the same comparison, compute the decision in one and derive
  the others from it.
- **Expression body** for a single expression. No `this.`. Collection expressions (`[]`).
- **Value objects** instead of loose parameters that travel together (address, point, money).
- **Base class or extension method** for what every entity or service repeats word for word.
- File-scoped namespace in new files; in an existing file, keep its style.
- Delete what the change made useless: methods, parameters, `using`s, tests of removed behavior.

## Readable

- Names from the spec: `Skip`, `CloseSession`, `Confirm`. No abbreviations, no Portuguese.
- A method does one thing and fits on a screen. A `bool` argument that changes what it does is two methods.
- Comments say **why**, or which rule (`R23`), never what the line does.
- No dense one-liners: if it needs explaining, it is two lines.

## Never trade for brevity

- `BeginTransactionAsync` → writes → `CommitAsync` → `PublishDomainEvents`, explicit in each write use case.
- Explicit mapping, SQL with parameters, and `IsDeleted = FALSE` in every read.
- Error codes from the catalog, and a test for each refusal.

## Checklist before finishing

1. Can something in the diff be deleted, or replaced by code that already exists?
2. Is each rule in one place, in the domain?
3. Does any class now have two reasons to change?
4. Is there a parameter, interface or option only a future feature would use?
5. Would a new reader understand each name without the brief?
