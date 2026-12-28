"""Shows what each agent of a Claude Code session used, to judge the size of its tickets.

Usage: python tools/usage.py [SESSION]   SESSION is (the start of) a session id; default: this one.
"""

import json
import os
import re
import sys
from collections import defaultdict
from pathlib import Path

PROJECTS = Path.home() / ".claude" / "projects"

# Dollars per million tokens: input, 5 minute cache write, 1 hour cache write, cache read, output.
# On a subscription they only serve to compare agents. https://platform.claude.com/docs/en/about-claude/pricing
PRICES = {
    "opus": (4, 5, 8, 0.2, 20),
    "sonnet": (2, 2.5, 4, 0.1, 10),
    "haiku": (0.1, 0.125, 0.2, 0.01, 0.5),
}
EDITING_TOOLS = {"Edit", "Write", "NotebookEdit"}
NOT_WORK = {"clear", "compact", "context", "cost", "effort", "model", "usage"}


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    log = find_log(sys.argv[1] if len(sys.argv) > 1 else os.environ.get("CLAUDE_CODE_SESSION_ID"))
    agents = sorted((log.with_suffix("") / "subagents").glob("*.jsonl"), key=started)
    rows = [row for path in [log, *agents] for row in usage_by_part(path, is_agent=path != log)]
    total = sum(row["cost"] for row in rows) or 1

    print(f"Session {log.stem}\n")
    print(f"{'share':>5} {'cost':>6} {'peak':>5} {'1st edit':>8} {'calls':>5}  {'model':<7} part")
    for row in rows:
        first_edit = f"{row['first_edit'] // 1000}k" if row["first_edit"] is not None else ""
        print(f"{row['cost'] / total:>5.0%} {row['cost']:>6.2f} {row['peak'] // 1000:>4}k {first_edit:>8} {row['calls']:>5}"
              f"  {'+'.join(sorted(row['models'])):<7} {row['part']}")
    print("\npeak: the most tokens in the context at once. cost: API prices in dollars, to compare parts.")
    print("1st edit: the context at the first call that edits or writes a file. An edit through the shell is not seen.")


def find_log(session):
    if not session:
        sys.exit("Give a session id: this shell does not know its own.")
    logs = list(PROJECTS.glob(f"*/{session}*.jsonl"))
    if len(logs) != 1:
        sys.exit(f"{len(logs)} sessions start with {session}.")
    return logs[0]


def usage_by_part(path, is_agent):
    """An agent is one part; the main session is one part for each command the user started."""
    part = agent_name(path) if is_agent else "main: no command"
    calls = {}
    editing_calls = set()
    for entry in entries(path):
        message = entry.get("message")
        if not isinstance(message, dict):
            continue
        if entry.get("type") == "user" and not is_agent:
            command = re.search(r"<command-name>/?([^<]+)</command-name>", text_of(message))
            if command and (name := command[1].split(":")[-1]) not in NOT_WORK:
                part = f"main: {name}"
        # A reply is logged once per content block, each time with the usage so far.
        if entry.get("type") == "assistant" and message.get("usage"):
            calls[message["id"]] = (part, message["model"], message["usage"])
            if any(block.get("type") == "tool_use" and block["name"] in EDITING_TOOLS for block in message["content"]):
                editing_calls.add(message["id"])

    rows = defaultdict(lambda: {"cost": 0, "peak": 0, "first_edit": None, "calls": 0, "models": set()})
    for call_id, (part, model, usage) in calls.items():
        family = next((name for name in PRICES if name in model), None)
        if model == "<synthetic>":
            continue
        written = usage.get("cache_creation_input_tokens", 0)
        written_1h = (usage.get("cache_creation") or {}).get("ephemeral_1h_input_tokens", 0)
        read = usage.get("cache_read_input_tokens", 0)
        tokens = (usage["input_tokens"], written - written_1h, written_1h, read, usage["output_tokens"])
        row = rows[part]
        row["cost"] += sum(n * price for n, price in zip(tokens, PRICES[family or "opus"])) / 1e6
        context = usage["input_tokens"] + written + read
        row["peak"] = max(row["peak"], context)
        if row["first_edit"] is None and call_id in editing_calls:
            row["first_edit"] = context
        row["calls"] += 1
        row["models"].add(family or f"{model} (priced as opus)")
    return [{"part": part, **row} for part, row in rows.items()]


def agent_name(path):
    meta = path.with_suffix(".meta.json")
    return json.loads(meta.read_text(encoding="utf-8")).get("description", path.stem) if meta.exists() else path.stem


def started(path):
    # Agents of one run can share the time of their first entry, so use that of their first reply.
    return next((e["timestamp"] for e in entries(path) if e.get("type") == "assistant"), "")


def entries(path):
    with path.open(encoding="utf-8", errors="replace") as lines:
        for line in lines:
            try:
                yield json.loads(line)
            except json.JSONDecodeError:
                pass  # The last line of a running session can be half written.


def text_of(message):
    content = message.get("content") or ""
    if isinstance(content, str):
        return content
    return " ".join(block.get("text", "") for block in content if block.get("type") == "text")


if __name__ == "__main__":
    main()
