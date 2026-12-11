#!/usr/bin/env python3
"""把公开仓库的 .litematic 投影镜像到对象存储（mc/litematic/），并生成公开索引。

用法：
  litemsync.py            全量同步
  litemsync.py --limit 5  只同步前 5 个
  litemsync.py --index    只重建索引（不重新下载）
"""
import hashlib
import os
import json
import sys
import urllib.parse
import urllib.request

import boto3
from botocore.config import Config

AK = os.environ.get("PCL_OS_AK", "")
SK = os.environ.get("PCL_OS_SK", "")
BUCKET = "pcl-update"
PREFIX = "mc/litematic/"
HOST = "pcl-update.cn-nb2.rains3.com"
UA = {"User-Agent": "PCL-ForK-litematic-mirror/1.0"}

REPOS = [
    ("Mindstormman06/litematics", "main"),
    ("Arcadi4/LitematicaPreview", "main"),
]

MAX_PER_REPO = 800
MAX_BYTES = 8 * 1024 * 1024

s3 = boto3.client(
    "s3",
    endpoint_url="https://cn-nb2.rains3.com",
    aws_access_key_id=AK,
    aws_secret_access_key=SK,
    region_name="cn-nb2",
    config=Config(signature_version="s3v4", s3={"addressing_style": "path"}),
)


def fetch(url, timeout=90):
    req = urllib.request.Request(url, headers=UA)
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return resp.read()


def repo_files(repo, branch):
    tree = json.loads(fetch(f"https://api.github.com/repos/{repo}/git/trees/{branch}?recursive=1"))
    result = []
    for node in tree.get("tree", []):
        if node.get("type") != "blob":
            continue
        path = node.get("path", "")
        if not path.lower().endswith(".litematic"):
            continue
        result.append({"path": path, "size": node.get("size", 0)})
        if len(result) >= MAX_PER_REPO:
            break
    return result


def safe_name(path):
    name = path.rsplit("/", 1)[-1]
    keep = []
    for ch in name:
        if ch.isalnum() or ch in "-_. ":
            keep.append(ch)
        else:
            keep.append("_")
    return ("".join(keep).strip() or "unnamed.litematic")[:120]


def load_existing():
    try:
        body = s3.get_object(Bucket=BUCKET, Key=PREFIX + "index.json")["Body"].read()
        data = json.loads(body)
        return {item["sha256"]: item for item in data.get("items", []) if item.get("sha256")}
    except Exception:
        return {}


def main():
    limit = None
    if "--limit" in sys.argv:
        limit = int(sys.argv[sys.argv.index("--limit") + 1])
    index_only = "--index" in sys.argv

    items = load_existing()
    uploaded = 0
    skipped = 0

    if not index_only:
        for repo, branch in REPOS:
            try:
                files = repo_files(repo, branch)
            except Exception as ex:
                print(f"[warn] 读取 {repo} 列表失败：{ex}")
                continue
            print(f"[info] {repo} 共 {len(files)} 个 litematic")
            for node in files:
                if limit is not None and uploaded >= limit:
                    break
                path = node["path"]
                display = path.rsplit("/", 1)[-1]
                raw_url = f"https://raw.githubusercontent.com/{repo}/{branch}/" + urllib.parse.quote(path)
                try:
                    data = fetch(raw_url)
                except Exception as ex:
                    print(f"[warn] 下载失败 {raw_url}：{ex}")
                    continue
                if not data or len(data) > MAX_BYTES:
                    continue
                digest = hashlib.sha256(data).hexdigest()
                if digest in items:
                    skipped += 1
                    continue
                key = f"{PREFIX}{digest[:10]}-{safe_name(path)}"
                try:
                    s3.put_object(
                        Bucket=BUCKET,
                        Key=key,
                        Body=data,
                        ContentType="application/octet-stream",
                        CacheControl="public, max-age=31536000",
                    )
                except Exception as ex:
                    print(f"[error] 上传失败 {key}：{ex}")
                    continue
                uploaded += 1
                items[digest] = {
                    "name": display,
                    "path": path,
                    "repo": repo,
                    "size": len(data),
                    "sha256": digest,
                    "key": key,
                    "url": f"https://{HOST}/{urllib.parse.quote(key)}",
                }
                if uploaded % 25 == 0:
                    print(f"[info] 已上传 {uploaded}")

    ordered = sorted(items.values(), key=lambda x: (x["repo"], x["name"].lower()))
    body = json.dumps({"version": 2, "count": len(ordered), "items": ordered},
                      ensure_ascii=False, indent=1).encode("utf-8")
    s3.put_object(
        Bucket=BUCKET,
        Key=PREFIX + "index.json",
        Body=body,
        ContentType="application/json; charset=utf-8",
        CacheControl="public, max-age=300",
    )
    print(f"[done] 新增 {uploaded}，跳过 {skipped}，索引共 {len(ordered)} 条（{len(body)} 字节）")


if __name__ == "__main__":
    main()
