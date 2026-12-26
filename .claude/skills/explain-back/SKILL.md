---
name: explain-back
description: A session in which a maker reads code of this project and explains back what it does, to understand what agents build and to find code that is hard to read. Use when a maker wants an understanding session, or wants to be quizzed on the code.
argument-hint: "[topic, class or file]"
---

The maker reads and explains; you choose, ask and correct. Their first reading is the measurement: where they stumble, the code may be hard to read. So say what the code does only after they have tried.

1. **Choose a topic** that fits half an hour: one path through the code, such as "a player presses E next to a Downed Raider". Take the maker's topic if they gave one. Otherwise prefer code that agents changed lately (`git log`) and that a coming ticket builds on, and skip what your memory lists as done with this maker. Read all of the path yourself, up to every method it calls.
2. **Ask.** Name one to three places as `file:line`, in the order in which the code runs. Give each a small imagined change, such as "a Raider should walk slower while carrying something", so that the maker reads with a purpose. Ask what each place does, on which computer it runs, and where they stopped, reread or had to jump to another file. Then wait.
3. **Answer each explanation** against the code: what is right, what is different and why, with `file:line`. Explain a term from Godot or C# in one or two sentences. Ask again about a part that was wrong, until the maker can explain the whole path in their own words.
4. **Sort each stumble** together with the maker:
   - **To learn**: Godot, C# or networking itself. Having to think for a while is fine. Explain it and leave the code.
   - **To fix**: the code misleads, such as a name that promises something else, or a flow without a clear direction. Propose the better version in a few lines.
5. **Finish** with a short list of what goes where, and do only what the maker agrees to:
   - A stumble that will come back in other code becomes a rule in `CODING_STANDARDS.md`, with a short good and bad example.
   - Code to fix becomes one `Task`, as in `docs/agents/issue-tracker.md`.
   - Remember the topic, the date and what the maker now understands as a memory about this maker.
