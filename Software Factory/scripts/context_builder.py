#!/usr/bin/env python3
"""Assemble selected RP.RAG repository context for a Factory task."""
from __future__ import annotations
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
FACTORY_ROOT = ROOT / "Software Factory"
ALWAYS = [
    "Software Factory/AGENTS.md",
    "Software Factory/DECISION-LOG.md",
    "Software Factory/docs/FACTORY-CONTRACT.md",
]
SENSITIVE_DIRS = {
    ".agents", ".aws", ".azure", ".docker", ".gapcode", ".git", ".kube", ".ssh", ".vs",
    ".venv", "bin", "node_modules", "obj",
}
SENSITIVE_NAMES = {".netrc", ".npmrc", ".pypirc", "id_ed25519", "id_ecdsa", "id_rsa"}
SENSITIVE_SUFFIXES = {".key", ".pem", ".p12", ".pfx"}

def validate_task_id(task_id: str) -> None:
    if not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9._-]{0,63}", task_id):
        raise ValueError("Task ID must be 1-64 characters: letters, digits, dot, underscore, or hyphen")

def configured_limits() -> tuple[int, int]:
    config_path = FACTORY_ROOT / ".factory" / "config.json"
    try:
        config = json.loads(config_path.read_text(encoding="utf-8-sig"))
        context = config["context"]
        max_files = context["max_files"]
        max_bytes = context["max_bytes"]
    except (OSError, KeyError, TypeError, json.JSONDecodeError) as exc:
        raise ValueError(f"Invalid Factory context configuration: {exc}") from exc
    if type(max_files) is not int or max_files < 1:
        raise ValueError("context.max_files must be a positive integer")
    if type(max_bytes) is not int or max_bytes < 1:
        raise ValueError("context.max_bytes must be a positive integer")
    return max_files, max_bytes

def safe_repo_file(rel: str) -> Path:
    p = (ROOT / rel).resolve()
    if ROOT.resolve() not in p.parents and p != ROOT.resolve():
        raise ValueError(f"Path escapes repository: {rel}")
    relative = p.relative_to(ROOT.resolve())
    if any(part.casefold() in SENSITIVE_DIRS for part in relative.parts):
        raise ValueError(f"Sensitive or generated paths cannot be added to context: {rel}")
    name = p.name.casefold()
    if (
        name.startswith(".env")
        or name in SENSITIVE_NAMES
        or "secret" in name
        or "credential" in name
        or "private-key" in name
        or name.startswith("appsettings") and name.endswith(".json")
        or p.suffix.casefold() in SENSITIVE_SUFFIXES
    ):
        raise ValueError(f"Potentially sensitive files cannot be added to context: {rel}")
    if not p.is_file():
        raise FileNotFoundError(rel)
    return p

def build(task_id: str) -> Path:
    validate_task_id(task_id)
    task_dir = FACTORY_ROOT / "tasks" / task_id
    manifest_path = task_dir / "context.json"
    if not manifest_path.is_file():
        raise FileNotFoundError(f"Missing {manifest_path.relative_to(ROOT)}")
    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    if not isinstance(manifest, dict):
        raise ValueError("context.json must contain a JSON object")
    if manifest.get("task_id") != task_id:
        raise ValueError("context.json task_id does not match directory name")

    read_paths = manifest.get("read_paths", [])
    if not isinstance(read_paths, list) or not all(isinstance(item, str) for item in read_paths):
        raise ValueError("context.json read_paths must be an array of repository-relative paths")

    paths = []
    for item in [f"Software Factory/tasks/{task_id}/TASK.md"] + ALWAYS + read_paths:
        if item not in paths:
            paths.append(item)
    max_files, max_bytes = configured_limits()
    if len(paths) > max_files:
        raise ValueError(f"Too many context files ({len(paths)} > {max_files})")

    chunks, total = [], 0
    for rel in paths:
        try:
            p = safe_repo_file(rel)
        except FileNotFoundError:
            chunks.append(f"\n## NOT FOUND: {rel}\n")
            continue
        data = p.read_bytes()
        total += len(data)
        if total > max_bytes:
            raise ValueError(f"Context exceeds {max_bytes} bytes; narrow read_paths")
        chunks.append(f"\n\n---\n\n# SOURCE: {rel}\n\n")
        chunks.append(data.decode("utf-8", errors="replace"))

    out_dir = FACTORY_ROOT / ".factory" / "cache"
    out_dir.mkdir(parents=True, exist_ok=True)
    out = out_dir / f"{task_id}-context.md"
    out.write_text("".join(chunks), encoding="utf-8")
    print(f"Created {out.relative_to(ROOT)} ({len(paths)} paths, {total} source bytes).")
    print("Token count is not measured; byte count is reported only.")
    return out

