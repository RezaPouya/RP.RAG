#!/usr/bin/env python3
"""Assemble selected RP.RAG repository context for a Factory task."""
from __future__ import annotations
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
FACTORY_ROOT = ROOT / "Software Factory"
MAX_FILES = 30
MAX_BYTES = 180_000
ALWAYS = [
    "Software Factory/AGENTS.md",
    "Software Factory/DECISION-LOG.md",
    "Software Factory/docs/FACTORY-CONTRACT.md",
]

def validate_task_id(task_id: str) -> None:
    if not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9._-]{0,63}", task_id):
        raise ValueError("Task ID must be 1-64 characters: letters, digits, dot, underscore, or hyphen")

def safe_repo_file(rel: str) -> Path:
    p = (ROOT / rel).resolve()
    if ROOT.resolve() not in p.parents and p != ROOT.resolve():
        raise ValueError(f"Path escapes repository: {rel}")
    if not p.is_file():
        raise FileNotFoundError(rel)
    return p

def build(task_id: str) -> Path:
    validate_task_id(task_id)
    task_dir = FACTORY_ROOT / "tasks" / task_id
    manifest_path = task_dir / "context.json"
    if not manifest_path.is_file():
        raise FileNotFoundError(f"Missing {manifest_path.relative_to(ROOT)}")
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    if manifest.get("task_id") != task_id:
        raise ValueError("context.json task_id does not match directory name")

    read_paths = manifest.get("read_paths", [])
    if not isinstance(read_paths, list) or not all(isinstance(item, str) for item in read_paths):
        raise ValueError("context.json read_paths must be an array of repository-relative paths")

    paths = []
    for item in ALWAYS + read_paths:
        if item not in paths:
            paths.append(item)
    if len(paths) > MAX_FILES:
        raise ValueError(f"Too many context files ({len(paths)} > {MAX_FILES})")

    chunks, total = [], 0
    for rel in paths:
        try:
            p = safe_repo_file(rel)
        except FileNotFoundError:
            chunks.append(f"\n## NOT FOUND: {rel}\n")
            continue
        data = p.read_bytes()
        total += len(data)
        if total > MAX_BYTES:
            raise ValueError(f"Context exceeds {MAX_BYTES} bytes; narrow read_paths")
        chunks.append(f"\n\n---\n\n# SOURCE: {rel}\n\n")
        chunks.append(data.decode("utf-8", errors="replace"))

    out_dir = FACTORY_ROOT / ".factory" / "cache"
    out_dir.mkdir(parents=True, exist_ok=True)
    out = out_dir / f"{task_id}-context.md"
    out.write_text("".join(chunks), encoding="utf-8")
    print(f"Created {out.relative_to(ROOT)} ({len(paths)} paths, {total} source bytes).")
    print("Token count is not measured; byte count is reported only.")
    return out

