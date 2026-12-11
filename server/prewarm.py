#!/usr/bin/env python3
"""把资源文件提前拉进中转缓存。

用法：
  prewarm.py <url> [url ...]   预热指定地址
  prewarm.py --top 40          预热 Modrinth 热搜前 N 个项目的文件
"""
import hashlib
import json
import os
import sys
import urllib.parse
import urllib.request

CACHE_DIR = "/www/wwwroot/pcl-update/mfilecache"
UA = {"User-Agent": "PCL-ForK/2.99 (relay-warm)"}
ALLOW = ("cdn.modrinth.com/", "edge.forgecdn.net/", "mediafilez.forgecdn.net/", "media.forgecdn.net/")


def cache_path(url):
    key = hashlib.sha1(url.encode()).hexdigest()
    return os.path.join(CACHE_DIR, key[:2], key + ".bin")


def warm(url):
    if not any(host in url for host in ALLOW):
        return False
    dest = cache_path(url)
    if os.path.exists(dest) and os.path.getsize(dest) > 0:
        return True
    os.makedirs(os.path.dirname(dest), exist_ok=True)
    tmp = dest + ".warm"
    try:
        req = urllib.request.Request(url, headers=UA)
        with urllib.request.urlopen(req, timeout=180) as resp, open(tmp, "wb") as fh:
            while True:
                chunk = resp.read(262144)
                if not chunk:
                    break
                fh.write(chunk)
        os.replace(tmp, dest)
        return True
    except Exception as ex:
        print(f"[warn] {url}: {ex}")
        if os.path.exists(tmp):
            os.remove(tmp)
        return False


def top_urls(count):
    url = "http://127.0.0.1:8899/modrinth.php?_p=/v2/search&limit=%d&index=downloads" % count
    data = json.loads(urllib.request.urlopen(url, timeout=30).read())
    urls = []
    for hit in data.get("hits", []):
        slug = hit.get("slug")
        if not slug:
            continue
        try:
            versions = json.loads(urllib.request.urlopen(
                f"http://127.0.0.1:8899/modrinth.php?_p=/v2/project/{slug}/version&limit=1", timeout=30).read())
        except Exception:
            continue
        for ver in versions[:1]:
            for f in ver.get("files", [])[:1]:
                if f.get("url"):
                    urls.append(f["url"])
    return urls


def main():
    args = sys.argv[1:]
    if not args:
        print(__doc__)
        return
    if args[0] == "--top":
        urls = top_urls(int(args[1]) if len(args) > 1 else 20)
    else:
        urls = [urllib.parse.unquote(a) for a in args]
    ok = 0
    for url in urls:
        if warm(url):
            ok += 1
            print(f"[ok] {url.rsplit('/', 1)[-1]}")
    print(f"[done] {ok}/{len(urls)}")


if __name__ == "__main__":
    main()
