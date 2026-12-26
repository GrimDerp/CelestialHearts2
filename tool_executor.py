#!/usr/bin/env python3
"""
Tool Executor: Invoke tools on MCP servers with error handling.
"""

from typing import Dict, List, Any, Optional
import json


def invoke_tool_on_server(
    server_name: str,
    tool_name: str,
    params_json: str,
    url: str,
    timeout: int = 30
) -> Dict[str, Any]:
    """
    Invoke a tool on an MCP server.
    
    Args:
        server_name: Name of the server (for logging)
        tool_name: Name of the tool to invoke
        params_json: JSON string of parameters
        url: Server URL
        timeout: Request timeout in seconds
    
    Returns:
        Dict with 'status' ('success'/'error') and either 'data' or 'message'
    """
    
    try:
        import requests
        
        params = json.loads(params_json) if params_json else {}
        
        # Try common invocation endpoints
        endpoints = [
            f"{url}/tools/{tool_name}",
            f"{url}/mcp/tools/{tool_name}",
        ]
        
        for endpoint in endpoints:
            try:
                response = requests.post(
                    endpoint,
                    json=params,
                    timeout=timeout
                )
                
                if response.status_code == 200:
                    return {
                        "status": "success",
                        "server": server_name,
                        "tool": tool_name,
                        "data": response.json()
                    }
                    
            except Exception as e:
                continue
        
        return {
            "status": "error",
            "message": "No endpoints responded"
        }
        
    except json.JSONDecodeError as e:
        return {
            "status": "error",
            "message": f"Invalid JSON params: {e}"
        }
    
    except Exception as e:
        return {
            "status": "error",
            "message": str(e)
        }


def list_tools_for_server(
    server_name: str,
    url: str,
    timeout: int = 10
) -> List[Dict[str, Any]]:
    """
    List available tools on an MCP server.
    
    Args:
        server_name: Name of the server (for logging)
        url: Server URL
        timeout: Request timeout in seconds
    
    Returns:
        List of tool dictionaries with name, description, parameters
    """
    
    try:
        import requests
        
        # Try common tool listing endpoints
        endpoints = [
            f"{url}/tools",
            f"{url}/mcp/tools",
            url  # Fallback to root for SSE introspection
        ]
        
        for endpoint in endpoints:
            try:
                response = requests.get(endpoint, timeout=timeout)
                
                if response.status_code == 200:
                    data = response.json()
                    
                    # Normalize response format
                    if "tools" in data:
                        return [
                            {
                                "name": tool.get("name", "unknown"),
                                "description": tool.get("description", ""),
                                "parameters": tool.get("parameters", {})
                            }
                            for tool in data["tools"]
                        ]
                    elif isinstance(data, list):
                        return [
                            {
                                "name": item.get("name", "unknown"),
                                "description": item.get("description", ""),
                                "parameters": item.get("parameters", {})
                            }
                            for item in data
                            if isinstance(item, dict) and "name" in item
                        ]
                    
                continue
                
            except Exception:
                continue
        
        return []
        
    except Exception as e:
        print(f"[ToolExecutor] Failed to list tools: {e}")
        return []


def subscribe_to_server(
    url: str,
    callback: callable,
    timeout: int = 30
) -> None:
    """
    Subscribe to SSE events from an MCP server.
    
    Args:
        url: Server URL (should end with /sse)
        callback: Function to call for each event: callback(data_dict)
        timeout: Request timeout in seconds
    """
    
    try:
        import requests
        
        headers = {"Accept": "text/event-stream"}
        
        response = requests.get(
            url,
            stream=True,
            timeout=timeout,
            headers=headers
        )
        
        if response.status_code != 200:
            print(f"[ToolExecutor] SSE connection failed: {response.status_code}")
            return
        
        for line in response.iter_lines():
            if line:
                try:
                    data = json.loads(line.decode('utf-8'))
                    callback(data)
                except json.JSONDecodeError as e:
                    print(f"[ToolExecutor] Failed to parse event: {e}")
                    
    except Exception as e:
        print(f"[ToolExecutor] SSE subscription error: {e}")


# Convenience wrapper for CLI integration
def execute_tool(
    server_name: str,
    tool_name: str,
    params: Dict[str, Any],
    config_path: str
) -> Dict[str, Any]:
    """
    Execute a tool using the server registry.
    
    Args:
        server_name: Name of the server
        tool_name: Name of the tool
        params: Tool parameters as dict
        config_path: Path to server config file
    
    Returns:
        Result dictionary with status and data/error
    """
    
    from server_registry import ServerRegistry
    
    registry = ServerRegistry(config_path=config_path)
    server_cfg = registry.get_server(server_name)
    
    if not server_cfg:
        return {
            "status": "error",
            "message": f"Server '{server_name}' not found"
        }
    
    params_json = json.dumps(params)
    
    # Use MCP client or HTTP client based on transport
    from mcp_client import MCPSSEClient, MCPHTTPClient
    
    if server_cfg.transport and server_cfg.transport.lower() == "sse":
        sse_client = MCPSSEClient(url=server_cfg.url, timeout=server_cfg.timeout)
        if sse_client.connect():
            tools = sse_client.list_tools()
            sse_client.disconnect()
            
            if tools:
                for tool in tools:
                    if tool["name"] == tool_name:
                        result = invoke_tool_on_server(
                            server_name=server_name,
                            tool_name=tool_name,
                            params_json=params_json,
                            url=server_cfg.url
                        )
                        return result
    
    # Fallback to HTTP client
    http_client = MCPHTTPClient(url=server_cfg.url, timeout=server_cfg.timeout)
    tools = http_client.list_tools()
    
    if not tools:
        return {
            "status": "error",
            "message": "No tools found"
        }
    
    for tool in tools:
        if tool["name"] == tool_name:
            result = invoke_tool_on_server(
                server_name=server_name,
                tool_name=tool_name,
                params_json=params_json,
                url=server_cfg.url
            )
            return result
    
    return {
        "status": "error",
        "message": f"Tool '{tool_name}' not found"
    }


if __name__ == "__main__":
    # Demo usage
    print("Tool Executor loaded successfully.")
