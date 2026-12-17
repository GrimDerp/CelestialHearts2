import os
import re

SIG_PATTERN = re.compile(
    r"^\s*(?:\[.*?\]\s*)*(?:public|private|protected|internal|static|virtual|override|async|partial|class|struct|interface|enum|delegate)\b.*"
)

EXCLUDE_DIRS = {".godot", ".mono", "bin", "obj", "builds", ".git"}


def build_map(root="."):
    lines = ["# C# Repo Map\n"]
    file_count = 0

    for dirpath, dirnames, filenames in os.walk(root):
        # Skip build and engine cache folders
        dirnames[:] = [d for d in dirnames if d not in EXCLUDE_DIRS]

        for f in sorted(filenames):
            if not f.endswith(".cs"):
                continue

            file_count += 1
            path = os.path.join(dirpath, f)
            lines.append(f"\n## {path}")

            with open(path, "r", encoding="utf-8", errors="ignore") as file:
                for idx, line in enumerate(file, 1):
                    clean = line.strip()
                    if SIG_PATTERN.match(clean) and not clean.endswith(";"):
                        lines.append(f"- L{idx}: `{clean}`")
                    elif "[Signal]" in clean or "[Export]" in clean:
                        lines.append(f"- L{idx}: `{clean}`")

    with open("REPO_MAP.md", "w", encoding="utf-8") as out:
        out.write("\n".join(lines) + "\n")

    print(f"Done! Mapped {file_count} C# files into REPO_MAP.md")


if __name__ == "__main__":
    build_map(".")
