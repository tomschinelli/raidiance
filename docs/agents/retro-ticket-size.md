# Ticket size in a retro

Do this check in every `/retro` of a session that implemented a ticket or a group, in addition to the skill's own categories. The makers use it to learn to write smaller tickets.

## Measure

1. Run `python tools/usage.py [session]`. It shows the share, cost, peak context, context at the first edit and model of each agent and of each command in the main session.
2. Read the text of each ticket that the session implemented.
3. For each ticket with a **peak above 150k**, or with much more cost than the other tickets, find what filled the context. Name the jobs that the agent did, also those that the ticket does not name, such as "make the path search faster".

**1st edit** is the size of the context when the agent first edited or wrote a file. It shows how much the agent read before its work began. The difference to the peak is the context that the work added.

- A large number shows much reading before the work. A smaller ticket does not always decrease it.
- The number is empty for a part that edited no file.
- The script does not see an edit through the shell. Then the number is too large, or it is empty.
- A file outside the repo also counts, such as a note in the scratchpad. Then the number can be too small.

The script and the tickets are usually sufficient. Read a part of an agent's log only to explain a large ticket.

## Find the cause

Give each large part of the usage one cause:

- **Ticket too large**: it contained two or more jobs that can each be tested alone.
- **Hidden job**: a short sentence in the ticket needed a new system or algorithm.
- **Wrong model**: Opus did clear work that agrees with the signs for Sonnet in `issue-tracker.md`.
- **Overhead**: the orchestrator, the reviews, the review fixes or the retro used it. Smaller tickets do not decrease this, and each new ticket adds about 30k tokens of start context and must read the code again. Say so, and do not suggest a split.

## Report

Write this part in ASD-STE100 Simplified Technical English: active voice, one idea in each sentence, a maximum of 20 words in an instruction and 25 in a description, and one word for one meaning. Keep the terms of `GLOSSARY.md`. Use these headings:

### What was bad and why

A table with one row for each ticket: ticket, model, peak, share, result (`good` or `too large`). Below it, for each ticket that was too large: the cause, and the sentence in the ticket that caused it. If all tickets were good, write that in one sentence and stop here.

### How to make better tickets for this

For each ticket that was too large:

- **Better split**: the smaller tickets, in order. Give each one a title, 1 to 3 acceptance criteria, its blockers and its model. Each must be playable or testable alone.
- **Sign to see before the start**: the words in the ticket that showed the problem.
- **Next tickets**: open tickets in the same group or epic that have the same sign.

If the signs under **Ticket size** in `issue-tracker.md` did not catch the ticket, suggest one changed or new sign. A maker decides on it.
