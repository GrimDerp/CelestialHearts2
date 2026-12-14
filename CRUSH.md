- **Persistent Memory:** Query `local-rag` via MCP (`http://localhost:8000/sse`). Never create local `chroma.sqlite3` databases inside `WorkBench1` without asking first. Write mcp is on `8001` (`http://localhost:8001/sse`)
- **Reserved Ports:** Do not bind to ports `8000` (RAG/UI), `8001` (Browser MCP), or `11434` (Ollama). Use ports `8010–8099` for all playground microservices, webhook producers, and packet interceptors.
- **Multi-Service Sandboxes:** When spinning up multiple services together, write a `Procfile.sandbox` in `WorkBench1` and run `honcho -f Procfile.sandbox start`.

### Code Comments ✅
Good comments keep us all sane; funny/sassy ones make reading the code fun. Add both, always:
- Explain **why**, not what — a comment that just restates the code is noise.
- Doc comments on public APIs; inline snark where a decision needs context.
- Lean into the project's character names (SpitefulCartographer, PainterAdeptRydia, LithoForgeBasalt) for flavor.

### Morning Coffee Rules ✅
Always check & reset MCP servers before starting work:
```python
from friday_core.src.agent import Agent
a = Agent("friday-core/config/settings.yaml")
status = a.check_mcp_health()  # Check health
for server, healthy in status.items():
    if not healthy:
        print(f"{server}: unhealthy - reset needed")
```

Add this to your morning routine to catch stale connections and auto-reload MCP servers.




When using terminal/shell tools:
- Use Windows-compatible commands (PowerShell or CMD syntax) and Windows file paths (backslashes or properly quoted paths).
- Avoid Linux-only utilities (such as grep, sed, awk, rm -rf, or chmod) unless using cross-platform flags or PowerShell equivalents (Select-String, Remove-Item -Recurse -Force, Get-ChildItem).
- Chain commands using ';' in PowerShell or '&&' carefully depending on shell behavior, and ensure non-interactive flags are passed so commands never hang waiting for user input.


# 4. ChatML, XML Tool Calling, and Thinking Template
TEMPLATE """{{- if or .System .Tools }}<|im_start|>system
{{- if .System }}
{{ .System }}
{{- end }}
{{- if .Tools }}

# Tools

You may call one or more functions to assist with the user query.

You are provided with function signatures within <tools></tools> XML tags:
<tools>
{{- range .Tools }}
{"type": "function", "function": {{ .Function }}}
{{- end }}
</tools>

For each function call, return a json object with function name and arguments within <tool_call></tool_call> XML tags:
<tool_call>
{"name": <function-name>, "arguments": <args-json-object>}
</tool_call>
{{- end }}<|im_end|>
{{ end }}
{{- range $i, $msg := .Messages }}
{{- $last := eq (len (slice $.Messages $i)) 1 -}}
{{- if eq $msg.Role "user" }}<|im_start|>user
{{ $msg.Content }}<|im_end|>
{{ else if eq $msg.Role "assistant" }}<|im_start|>assistant
{{- if $msg.Thinking }}
<think>
{{ $msg.Thinking }}
</think>
{{- end }}
{{- if $msg.Content }}
{{ $msg.Content }}
{{- end }}
{{- if $msg.ToolCalls }}
{{- range $msg.ToolCalls }}
<tool_call>
{"name": "{{ .Function.Name }}", "arguments": {{ .Function.Arguments }}}
</tool_call>
{{- end }}
{{- end }}{{ if not $last }}<|im_end|>
{{ end }}
{{- else if eq $msg.Role "tool" }}<|im_start|>user
<tool_response>
{{ $msg.Content }}
</tool_response><|im_end|>
{{ end }}
{{- if and (ne $msg.Role "assistant") $last }}<|im_start|>assistant
{{ end }}
{{- end }}
"""
