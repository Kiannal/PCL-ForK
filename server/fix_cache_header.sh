#!/bin/bash
set -e
CONF=/www/server/panel/vhost/nginx/pcl-update.conf
python3 - <<'PY'
import io
conf = "/www/server/panel/vhost/nginx/pcl-update.conf"
s = io.open(conf, encoding="utf-8").read()
s = s.replace("""        expires 30d;
        add_header Cache-Control "public, max-age=2592000";
""", """        add_header Cache-Control "public, max-age=2592000, immutable";
""")
io.open(conf, "w", encoding="utf-8", newline="").write(s)
print("static cache header normalized")
PY
nginx -t && nginx -s reload
echo reloaded
