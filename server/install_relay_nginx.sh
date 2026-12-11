#!/bin/bash
set -e
CONF=/www/server/panel/vhost/nginx/pcl-update.conf
cp "$CONF" "$CONF.bak-relay"

if ! grep -q '_mfilecache' "$CONF"; then
python3 - <<'PY'
import io
conf = "/www/server/panel/vhost/nginx/pcl-update.conf"
s = io.open(conf, encoding="utf-8").read()
block = """    location /_mfilecache/ {
        internal;
        alias /www/wwwroot/pcl-update/mfilecache/;
        sendfile on;
        add_header Access-Control-Allow-Origin *;
    }
"""
anchor = "    location ~ \\.php$ {"
assert anchor in s
s = s.replace(anchor, block + anchor, 1)
io.open(conf, "w", encoding="utf-8", newline="").write(s)
print("inserted")
PY
fi

nginx -t && nginx -s reload
php -l /www/wwwroot/pcl-update/fileget.php
echo done
