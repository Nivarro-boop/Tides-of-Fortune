"""Invoke the installed Blender MCP on a local Blender instance."""
import asyncio, os, shutil, sys
from pathlib import Path
from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client

async def main():
    params=StdioServerParameters(command=shutil.which("uvx"),args=["mcp-for-blender@2.6.7"],
        env=dict(os.environ,DISABLE_TELEMETRY="true",PYTHONUTF8="1"))
    async with stdio_client(params) as (read,write), ClientSession(read,write) as session:
        await session.initialize()
        if len(sys.argv)>1:
            path=Path(sys.argv[1]).resolve()
            code=f"ROOT={str(Path(__file__).resolve().parents[1])!r}\n"+path.read_text(encoding="utf-8-sig")
            result=await session.call_tool("execute_blender_code",{"code":code})
        else:
            print([t.name for t in (await session.list_tools()).tools if "code" in t.name])
            result=await session.call_tool("get_scene_info",{})
        report="\n".join(part.text for part in result.content if hasattr(part,"text"))
        print(report[-2200:])
        if (getattr(result,"isError",False) or not report or report.lower().lstrip().startswith(("error","failed"))
                or "Traceback (most recent call last)" in report):
            raise RuntimeError("Blender MCP failed")

asyncio.run(main())

