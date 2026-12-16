#!/usr/bin/env python3
from __future__ import annotations
import argparse, json
import re
from context_builder import FACTORY_ROOT, ROOT, build, configured_limits, validate_task_id

def task_id_argument(value):
    try:
        validate_task_id(value)
    except ValueError as e:
        raise argparse.ArgumentTypeError(str(e)) from e
    return value

def load_task(task_id):
    validate_task_id(task_id)
    p = FACTORY_ROOT / "tasks" / task_id / "TASK.md"
    if not p.is_file():
        raise SystemExit(f"Task file not found: {p.relative_to(ROOT)}")
    return p

def validate(task_id):
    task = load_task(task_id)
    manifest_path = task.parent / "context.json"
    errors = []
    if not manifest_path.is_file():
        errors.append("Missing context.json")
    else:
        try:
            m = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
            if not isinstance(m, dict):
                errors.append("context.json must contain an object")
            else:
                if m.get("task_id") != task_id:
                    errors.append("context.json task_id mismatch")
                for key in ("read_paths", "write_paths", "validation"):
                    value = m.get(key)
                    if not isinstance(value, list):
                        errors.append(f"{key} must be an array")
                    elif not all(isinstance(item, str) for item in value):
                        errors.append(f"{key} must contain only strings")
        except Exception as e:
            errors.append(f"Invalid context.json: {e}")
    content = task.read_text(encoding="utf-8-sig")
    task_id_match = re.search(r"(?m)^- \*\*ID:\*\*\s*(.*?)\s*$", content)
    if not task_id_match or task_id_match.group(1) != task_id:
        errors.append("Task ID is missing or does not match the task directory")
    status_match = re.search(r"(?m)^- \*\*Status:\*\*\s*(.*?)\s*$", content)
    valid_statuses = {
        "DRAFT", "GRILLING", "SPEC_READY", "APPROVED_FOR_WORK", "IN_PROGRESS",
        "REVIEW", "APPROVED_FOR_HUMAN_REVIEW", "HUMAN_APPROVED", "DONE"
    }
    if not status_match or status_match.group(1) not in valid_statuses:
        errors.append("Task status is missing or not recognized")
    if errors:
        print("\n".join(f"- {e}" for e in errors))
        return 1
    print(f"Task {task_id}: basic structure valid. Human approval and repository scope still require review.")
    return 0

def check():
    required = ["AGENTS.md", "CLAUDE.md", "DECISION-LOG.md", ".factory/config.json",
                "tasks/_template/TASK.md", "tasks/_template/context.json",
                "scripts/context_builder.py", "docs/FACTORY-CONTRACT.md",
                "docs/CONTEXT-MAP.md", "skills/grilling/SKILL.md",
                "skills/grill-with-docs/SKILL.md", "skills/to-spec/SKILL.md"]
    missing = [p for p in required if not (FACTORY_ROOT / p).is_file()]
    if missing:
        print("Missing:\n" + "\n".join(missing)); return 1
    try:
        configured_limits()
    except ValueError as e:
        print(f"Invalid context configuration: {e}"); return 1
    try:
        config = json.loads((FACTORY_ROOT / ".factory" / "config.json").read_text(encoding="utf-8-sig"))
        if config.get("context", {}).get("builder") != "scripts/context_builder.py":
            print("Invalid context configuration: unexpected builder path"); return 1
        template = json.loads((FACTORY_ROOT / "tasks" / "_template" / "context.json").read_text(encoding="utf-8-sig"))
        if not isinstance(template, dict) or template.get("task_id") != "TASK-ID":
            print("Invalid task context template"); return 1
    except (OSError, AttributeError, TypeError, json.JSONDecodeError) as e:
        print(f"Invalid Factory JSON file: {e}"); return 1

    rule_files = ("guardrails.md", "procedures.md", "response-style.md")
    for name in rule_files:
        source = ROOT / "Rules" / name
        reference = FACTORY_ROOT / "rules" / name
        if not source.is_file() or not reference.is_file():
            print(f"Missing runtime rule or Factory reference copy: {name}"); return 1
        if source.read_bytes() != reference.read_bytes():
            print(f"Factory rule reference is out of sync: {name}"); return 1
    print("Factory structure: OK")
    return 0

def main():
    ap = argparse.ArgumentParser(description="RP.RAG Software Factory")
    sub = ap.add_subparsers(dest="cmd", required=True)
    sub.add_parser("check")
    for name in ("context", "validate", "report"):
        p = sub.add_parser(name); p.add_argument("task_id", type=task_id_argument)
    args = ap.parse_args()
    if args.cmd == "check": return check()
    if args.cmd == "context":
        load_task(args.task_id); build(args.task_id); return 0
    if args.cmd == "validate": return validate(args.task_id)
    if args.cmd == "report":
        task = load_task(args.task_id)
        print(f"Task: {args.task_id}\nTask file: {task.relative_to(ROOT)}")
        print("Review status, Evidence, changed files, and Human Approval manually; no status is inferred.")
        return 0
    return 2

if __name__ == "__main__":
    raise SystemExit(main())

