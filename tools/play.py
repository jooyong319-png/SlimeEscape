"""Serve only the local Unity build. Keep the port stable for browser saves."""
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.request import urlopen
import sys
import webbrowser

ROOT = Path(__file__).resolve().parents[1] / "build" / "web"
HOST, PORT = "127.0.0.1", 8777
URL = f"http://{HOST}:{PORT}/"


def main():
    if not (ROOT / "index.html").is_file() or not (ROOT / "Build" / "web.wasm").is_file():
        sys.exit("먼저 Unity에서 WebGL 빌드를 만들어 주세요.")
    handler = partial(SimpleHTTPRequestHandler, directory=str(ROOT))
    try:
        server = ThreadingHTTPServer((HOST, PORT), handler)
    except OSError:
        try:
            with urlopen(URL, timeout=2) as r:
                if r.read() == (ROOT / "index.html").read_bytes():
                    webbrowser.open(URL)
                    return
        except OSError:
            pass
        sys.exit(f"{PORT} 포트를 사용 중입니다. 해당 서버를 확인해 주세요.")
    with server:
        print(f"슬라임 탈출  {URL}    종료 Ctrl+C", flush=True)
        if "--no-browser" not in sys.argv:
            webbrowser.open(URL)
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass


if __name__ == "__main__":
    main()
