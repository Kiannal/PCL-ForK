#!/bin/bash
set -e
CONF=/www/server/panel/vhost/nginx/pcl-update.conf
cp "$CONF" "$CONF.bak-perf"

# 1) 静态资源长缓存 + PHP 连接复用（幂等：已存在则跳过）
python3 - <<'PY'
import io
conf = "/www/server/panel/vhost/nginx/pcl-update.conf"
s = io.open(conf, encoding="utf-8").read()

if "cache-static-assets" not in s:
    block = """    # cache-static-assets
    location ~* \\.(jar|zip|mrpack|litematic|litematic\\.gz|png|jpg|jpeg|webp|gif|json|txt|log)$ {
        expires 30d;
        add_header Cache-Control "public, max-age=2592000";
        try_files $uri =404;
    }
"""
    anchor = "    location ~ \\.php$ {"
    s = s.replace(anchor, block + anchor, 1)

if "fastcgi_keep_conn" not in s:
    s = s.replace("""        fastcgi_read_timeout 600s;""",
                  """        fastcgi_read_timeout 600s;
        fastcgi_keep_conn on;
        fastcgi_buffers 16 32k;
        fastcgi_buffer_size 64k;""", 1)

if "gzip on;" not in s:
    s = s.replace("server {", """server {
    gzip on;
    gzip_comp_level 5;
    gzip_min_length 1024;
    gzip_types application/json application/javascript text/css text/plain application/xml;""", 1)

io.open(conf, "w", encoding="utf-8", newline="").write(s)
print("nginx 配置已更新")
PY

# 2) 自愈脚本 + 定时器
install -m 755 /tmp/guard_env.sh /usr/local/bin/pcl-guard-env.sh
cat > /etc/systemd/system/pcl-guard-env.service <<'EOF'
[Unit]
Description=PCL-ForK environment guard (php-fpm socket, /tmp perms, http health)

[Service]
Type=oneshot
ExecStart=/usr/local/bin/pcl-guard-env.sh
EOF

cat > /etc/systemd/system/pcl-guard-env.timer <<'EOF'
[Unit]
Description=Run PCL-ForK environment guard every 2 minutes

[Timer]
OnBootSec=60
OnUnitActiveSec=120

[Install]
WantedBy=timers.target
EOF

systemctl daemon-reload
systemctl enable --now pcl-guard-env.timer >/dev/null 2>&1 || true

nginx -t && nginx -s reload
/usr/local/bin/pcl-guard-env.sh || true
systemctl is-active pcl-guard-env.timer
echo done
