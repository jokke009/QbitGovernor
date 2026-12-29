"""Start a published build outside its install directory and check the Blazor host."""
import os
import socket
import subprocess
import sys
import tempfile
import time
from pathlib import Path
from urllib.error import URLError
from urllib.request import Request, urlopen


def check(url):
    with urlopen(url, timeout=3) as response:
        if b"blazor.webassembly.js" not in response.read():
            raise RuntimeError("Missing Blazor entry point")
    with urlopen(url + "/_framework/blazor.webassembly.js", timeout=3) as response:
        if "javascript" not in response.headers["Content-Type"]:
            raise RuntimeError("Missing Blazor runtime")
    request = Request(url + "/governorHub/negotiate?negotiateVersion=1", data=b"")
    with urlopen(request, timeout=3) as response:
        if b"connectionToken" not in response.read():
            raise RuntimeError("Missing SignalR endpoint")


def smoke(executable):
    with tempfile.TemporaryDirectory() as directory:
        with socket.socket() as sock:
            sock.bind(("127.0.0.1", 0))
            url = f"http://127.0.0.1:{sock.getsockname()[1]}"
        env = dict(os.environ, QBITGOVERNOR_DATA_DIR=directory, APPIMAGE_EXTRACT_AND_RUN="1")
        process = subprocess.Popen([str(executable.resolve()), "--urls", url], cwd=directory, env=env)
        try:
            for _ in range(120):
                if process.poll() is not None:
                    raise RuntimeError(f"Exited early with code {process.returncode}")
                try:
                    check(url)
                    return
                except URLError as error:
                    if not isinstance(error.reason, ConnectionRefusedError):
                        raise
                    time.sleep(0.25)
            raise TimeoutError("The web UI did not start")
        finally:
            process.terminate()
            process.wait(timeout=15)


if __name__ == "__main__":
    if sys.argv[1].startswith("http://"):
        check(sys.argv[1])
    else:
        smoke(Path(sys.argv[1]))
