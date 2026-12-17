#!/usr/bin/env python3
"""Local HTTP server for res://Scenes/Test/ModelDownloadCheck.tscn.

Serves one file with Range support at /model.bin, plus:
  /redirect/<path>   302 to /<path> (query kept), like Hugging Face's redirect to its CDN
  /norange/model.bin ignores Range and always answers 200 with the whole file
Query options on any path:
  drop=N&key=K  the first request carrying key K drops the connection after N bytes
  rate=B        throttle the body to B bytes per second
Every request is logged to --log as: <path> range=<Range header or ->.

Usage: model_download_test_server.py --file F --port P --log L
"""
import argparse
import os
import socket
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import parse_qs, urlsplit

ARGS = None
DROPPED = set()
LOCK = threading.Lock()


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, fmt, *args):
        pass

    def do_GET(self):
        url = urlsplit(self.path)
        query = parse_qs(url.query)
        with LOCK, open(ARGS.log, "a") as log:
            log.write(f"{url.path} range={self.headers.get('Range', '-')}\n")
        if url.path.startswith("/redirect/"):
            target = url.path[len("/redirect"):] + ("?" + url.query if url.query else "")
            self.send_response(302)
            self.send_header("Location", target)
            self.send_header("Content-Length", "0")
            self.end_headers()
            return
        if url.path not in ("/model.bin", "/norange/model.bin"):
            self.send_error(404)
            return

        size = os.path.getsize(ARGS.file)
        start = 0
        rng = self.headers.get("Range")
        if rng and url.path == "/model.bin" and rng.startswith("bytes="):
            start = int(rng[6:].split("-")[0])
            if start >= size:
                self.send_response(416)
                self.send_header("Content-Range", f"bytes */{size}")
                self.send_header("Content-Length", "0")
                self.end_headers()
                return
            self.send_response(206)
            self.send_header("Content-Range", f"bytes {start}-{size - 1}/{size}")
        else:
            self.send_response(200)
        self.send_header("Content-Length", str(size - start))
        self.send_header("Accept-Ranges", "bytes")
        self.end_headers()

        drop = None
        key = query.get("key", [None])[0]
        if "drop" in query and key is not None:
            with LOCK:
                if key not in DROPPED:
                    DROPPED.add(key)
                    drop = int(query["drop"][0])
        rate = float(query.get("rate", ["0"])[0])
        sent = 0
        began = time.monotonic()
        try:
            with open(ARGS.file, "rb") as f:
                f.seek(start)
                while True:
                    piece = f.read(64 * 1024)
                    if not piece:
                        break
                    if drop is not None and sent + len(piece) > drop:
                        self.wfile.write(piece[: drop - sent])
                        self.wfile.flush()
                        self.connection.shutdown(socket.SHUT_RDWR)
                        self.close_connection = True
                        return
                    self.wfile.write(piece)
                    sent += len(piece)
                    if rate > 0:
                        ahead = sent / rate - (time.monotonic() - began)
                        if ahead > 0:
                            time.sleep(ahead)
        except (BrokenPipeError, ConnectionResetError, OSError):
            self.close_connection = True


def main():
    global ARGS
    parser = argparse.ArgumentParser()
    parser.add_argument("--file", required=True)
    parser.add_argument("--port", type=int, required=True)
    parser.add_argument("--log", required=True)
    ARGS = parser.parse_args()
    ThreadingHTTPServer(("127.0.0.1", ARGS.port), Handler).serve_forever()


if __name__ == "__main__":
    main()
