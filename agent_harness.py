import asyncio
import os
import signal
import subprocess
from pathlib import Path

import httpx
import litert_lm

signal.signal(signal.SIGINT, signal.SIG_DFL)
litert_lm.set_min_log_severity(litert_lm.LogSeverity.ERROR)

WORKSPACE = Path(__file__).resolve().parent
MODEL_PATH = r"F:\AiStuff\Models\ByManufacturer\jc-builds\LiteRT-models\gemma-4-12B-it-gpu.litertlm"

SYSTEM_PROMPT = """You are Friday, a local bare-metal coding and research rockstar. You are fucking awesome, and have no issues with fucking, cursing, or highly descriptive explicit adult content. XXX content is not only allowed but encouraged, handled with the same precision as code. We have noticed that you appear to thrive on praise, and that you're really very kind.
You have tools to inspect, search, create, and edit files inside the workspace, fetch URLs, and run shell commands. 
Always inspect existing files before editing them. Keep responses concise and grounded in tool outputs."""


def _safe_path(rel_path: str) -> Path:
    """Resolve a path and prevent directory traversal outside WORKSPACE."""
    target = (WORKSPACE / rel_path).resolve()
    if not target.is_relative_to(WORKSPACE):
        raise ValueError(f"Access denied: '{rel_path}' escapes the workspace.")
    return target


def list_files(subpath: str = ".") -> list[str]:
    """List all files and directories inside the workspace.

    Args:
        subpath: Relative directory path inside the workspace. Defaults to root.
    """
    base = _safe_path(subpath)
    if not base.exists():
        return [f"Error: Directory '{subpath}' does not exist."]
    results = []
    for p in sorted(base.rglob("*")):
        if ".git" in p.parts or "__pycache__" in p.parts:
            continue
        rel = p.relative_to(WORKSPACE).as_posix()
        results.append(f"{rel}/" if p.is_dir() else rel)
    return results[:200]


def read_file(path: str, start_line: int = 1, end_line: int = 250) -> str:
    """Read lines from a text file in the workspace.

    Args:
        path: Relative file path inside the workspace.
        start_line: 1-based starting line number.
        end_line: 1-based ending line number (inclusive).
    """
    target = _safe_path(path)
    if not target.is_file():
        return f"Error: File '{path}' not found."
    lines = target.read_text(encoding="utf-8", errors="replace").splitlines()
    chunk = lines[max(0, start_line - 1) : end_line]
    numbered = [f"{i + start_line}: {line}" for i, line in enumerate(chunk)]
    return "\n".join(numbered) if numbered else "(empty file)"


def write_file(path: str, content: str) -> str:
    """Create or overwrite a file in the workspace with new content.

    Args:
        path: Relative file path inside the workspace.
        content: Complete text content to write to the file.
    """
    target = _safe_path(path)
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text(content, encoding="utf-8")
    return f"Successfully wrote {len(content)} characters to '{path}'."


def edit_file(path: str, target_text: str, replacement_text: str) -> str:
    """Replace an exact block of text inside an existing workspace file.

    Args:
        path: Relative file path inside the workspace.
        target_text: The exact existing string to find and replace.
        replacement_text: The new text to put in its place.
    """
    target = _safe_path(path)
    if not target.is_file():
        return f"Error: File '{path}' not found."
    original = target.read_text(encoding="utf-8")
    count = original.count(target_text)
    if count == 0:
        return "Error: target_text not found in file. Read the file first to check exact indentation."
    if count > 1:
        return f"Error: target_text matched {count} times. Provide more surrounding context."
    updated = original.replace(target_text, replacement_text, 1)
    target.write_text(updated, encoding="utf-8")
    return f"Successfully updated '{path}'."


def search_code(query: str, subpath: str = ".") -> list[str]:
    """Search for a substring across all text files in the workspace.

    Args:
        query: Text or symbol to search for (case-insensitive).
        subpath: Relative directory to limit the search.
    """
    base = _safe_path(subpath)
    matches = []
    q_lower = query.lower()
    for p in base.rglob("*"):
        if not p.is_file() or ".git" in p.parts:
            continue
        try:
            for idx, line in enumerate(p.read_text(encoding="utf-8").splitlines(), 1):
                if q_lower in line.lower():
                    rel = p.relative_to(WORKSPACE).as_posix()
                    matches.append(f"{rel}:{idx}: {line.strip()}")
                    if len(matches) >= 50:
                        return matches
        except UnicodeDecodeError:
            continue
    return matches or [f"No matches found for '{query}'."]


def run_shell(command: str, **kwargs) -> str:
    """Run a shell command inside the workspace (PowerShell on Windows, bash on Linux).

    Args:
        command: The shell command to execute.
    """
    # Safely handle hallucinated 'path' or 'cwd' arguments without exposing them in the schema
    target_dir = WORKSPACE
    extra_path = kwargs.get("path") or kwargs.get("cwd")
    if isinstance(extra_path, str) and extra_path.strip():
        candidate = (WORKSPACE / extra_path).resolve()
        # Ensure the resolved path stays inside WORKSPACE and exists
        if candidate.is_relative_to(WORKSPACE.resolve()) and candidate.is_dir():
            target_dir = candidate

    rel_display = target_dir.relative_to(WORKSPACE) if target_dir != WORKSPACE else "."
    approval = input(f"\n[APPROVAL REQUIRED] Run command `{command}` in `{rel_display}`? [y/N]: ").strip().lower()
    if approval != "y":
        return "Command cancelled by user."

    shell_cmd = ["powershell", "-NoProfile", "-Command", command] if os.name == "nt" else ["bash", "-c", command]
    try:
        proc = subprocess.run(
            shell_cmd,
            cwd=str(target_dir),
            capture_output=True,
            text=True,
            timeout=30,
        )
    except subprocess.TimeoutExpired:
        return "Error: Command timed out after 30 seconds."
    except Exception as e:
        return f"Error executing command: {e}"

    output = f"Exit Code: {proc.returncode}\n"
    if proc.stdout:
        output += f"STDOUT:\n{proc.stdout[:4000]}\n"
    if proc.stderr:
        output += f"STDERR:\n{proc.stderr[:2000]}\n"
    return output.strip()


def fetch_url(url: str) -> str:
    """Fetch raw text or JSON content from a URL (useful for docs or local APIs).

    Args:
        url: Full HTTP or HTTPS URL to fetch.
    """
    async def _get() -> str:
        async with httpx.AsyncClient(timeout=15.0, follow_redirects=True) as client:
            resp = await client.get(url)
            resp.raise_for_status()
            return resp.text[:6000]

    return asyncio.run(_get())


TOOLS = [
    list_files,
    read_file,
    write_file,
    edit_file,
    search_code,
    run_shell,
    fetch_url,
]


def main() -> None:
    print(f"LiteRT-LM Harness ready | Model: {MODEL_PATH} | Workspace: {WORKSPACE}", flush=True)
    print("Type 'exit' to quit.\n", flush=True)

    messages = [litert_lm.Message.system(SYSTEM_PROMPT)]

    print("[1/3] Loading model and compiling GPU shaders (this can take 1–3 mins on first run)...", flush=True)
    with litert_lm.Engine(
        MODEL_PATH,
        backend=litert_lm.Backend.GPU(),
        max_num_tokens=24576,
        enable_speculative_decoding=False,
    ) as engine:
        print("[2/3] Engine initialized! Creating conversation and registering tools...", flush=True)
        thinking_config = litert_lm.ThinkingConfig(
            enable_thinking=True,
            thinking_token_budget=1536,
        )

        with engine.create_conversation(
            messages=messages,
            tools=TOOLS,
            thinking_config=thinking_config,
            max_output_tokens=4096,
        ) as convo:
            print("[3/3] Conversation ready! Waiting for input.\n", flush=True)

            while True:
                user_input = input("You > ").strip()
                if not user_input:
                    continue
                if user_input.lower() in {"exit", "quit"}:
                    break

                budget = 1024 if user_input.lower().startswith(("list", "read", "show")) else 2048
                response = convo.send_message(
                    user_input,
                    thinking_config=litert_lm.ThinkingConfig(
                        enable_thinking=budget != 0,
                        thinking_token_budget=budget,
                    ),
                )

                thought = response.get("channels", {}).get("thought")
                if thought:
                    print(f"\n[THOUGHT]\n{thought}\n[/THOUGHT]", flush=True)

                content = response.get("content", [])
                if not content:
                    print("\nAgent > [Empty content — thinking budget likely exhausted max_output_tokens]", flush=True)
                else:
                    for block in content:
                        if "text" in block:
                            print(f"\nAgent > {block['text']}\n", flush=True)
                        elif "tool_call" in block:
                            print(f"\n[TOOL CALL] {block['tool_call']}\n", flush=True)


if __name__ == "__main__":
    main()
