#!/usr/bin/env python3
from __future__ import annotations
import argparse, json
from context_builder import FACTORY_ROOT, ROOT, build, validate_task_id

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
            m = json.loads(manifest_path.read_text(encoding="utf-8"))
            if m.get("task_id") != task_id:
                errors.append("context.json task_id mismatch")
            for key in ("read_paths", "write_paths", "validation"):
                if key not in m:
                    errors.append(f"Missing manifest key: {key}")
        except Exception as e:
            errors.append(f"Invalid context.json: {e}")
    content = task.read_text(encoding="utf-8")
    if "DRAFT" not in content and "Status" not in content:
        errors.append("Task status is not explicit")
    if errors:
        print("\n".join(f"- {e}" for e in errors))
        return 1
    print(f"Task {task_id}: basic structure valid. Human approval and repository scope still require review.")
    return 0

def check():
    required = ["AGENTS.md", "CLAUDE.md", "DECISION-LOG.md", "docs/FACTORY-CONTRACT.md",
                "docs/CONTEXT-MAP.md", "skills/grilling/SKILL.md",
                "skills/grill-with-docs/SKILL.md", "skills/to-spec/SKILL.md"]
    missing = [p for p in required if not (FACTORY_ROOT / p).is_file()]
    if missing:
        print("Missing:\n" + "\n".join(missing)); return 1
    print("Factory structure: OK")
    return 0

def main():
    ap = argparse.ArgumentParser(description="RP.RAG Software Factory")
    sub = ap.add_subparsers(dest="cmd", required=True)
    sub.add_parser("check")
    for name in ("context", "validate", "report"):
        p = sub.add_parser(name); p.add_argument("task_id")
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

