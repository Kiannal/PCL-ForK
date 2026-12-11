#!/bin/bash
# 保证 PHP-FPM 与 /tmp 状态正常，避免 socket 权限或 /tmp 权限异常导致全站 502
set -u
SOCK=/tmp/php-cgi-82.sock
FIXED=0

# /tmp 必须是 1777，否则 nginx 连不上 unix socket
TMP_MODE=$(stat -c '%a' /tmp 2>/dev/null || echo "")
if [ "$TMP_MODE" != "1777" ]; then
    chmod 1777 /tmp
    FIXED=1
fi

if [ -S "$SOCK" ]; then
    OWNER=$(stat -c '%U:%G' "$SOCK" 2>/dev/null || echo "")
    MODE=$(stat -c '%a' "$SOCK" 2>/dev/null || echo "")
    if [ "$OWNER" != "www:www" ]; then
        chown www:www "$SOCK" 2>/dev/null || true
        FIXED=1
    fi
    if [ "$MODE" != "666" ] && [ "$MODE" != "660" ]; then
        chmod 660 "$SOCK" 2>/dev/null || true
        FIXED=1
    fi
else
    systemctl restart php-fpm-82 2>/dev/null || /etc/init.d/php-fpm-82 restart 2>/dev/null || true
    sleep 2
    FIXED=1
fi

# 自检：PHP 与中转接口是否可用
CODE=$(curl -s -o /dev/null -w '%{http_code}' --max-time 8 'http://127.0.0.1:8899/version.json' 2>/dev/null || echo 000)
if [ "$CODE" != "200" ]; then
    systemctl reload nginx 2>/dev/null || true
    systemctl restart php-fpm-82 2>/dev/null || /etc/init.d/php-fpm-82 restart 2>/dev/null || true
    FIXED=1
fi

if [ "$FIXED" = "1" ]; then
    echo "$(date '+%F %T') 已自动修复（tmp=$TMP_MODE http=$CODE）"
fi
