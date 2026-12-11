#!/bin/bash
echo "--- nginx error tail ---"
tail -6 /www/wwwlogs/pcl-update.log 2>/dev/null
tail -6 /www/wwwlogs/nginx_error.log 2>/dev/null
echo "--- php-fpm slow/errors ---"
tail -6 /www/server/php/82/var/log/php-fpm.log 2>/dev/null
echo "--- 直接 curl 本机 ---"
curl -s -o /dev/null -w 'status=%{http_code}\n' 'http://127.0.0.1:8899/fileget.php?u=https%3A%2F%2Fcdn.modrinth.com%2Fdata%2FAANobbMI%2Fversions%2FsDssEy9Z%2Fsodium.jar'
echo "--- php-cli 语法与运行 ---"
cd /www/wwwroot/pcl-update
php -l fileget.php
php -r '$_GET["u"]="https://cdn.modrinth.com/data/AANobbMI/versions/sDssEy9Z/sodium.jar"; $_SERVER["HTTP_RANGE"]=""; ob_start(); include "fileget.php"; $o=ob_get_clean(); echo "cli-output-bytes=", strlen($o), PHP_EOL;' 2>&1 | tail -5
echo "--- 缓存目录 ---"
find /www/wwwroot/pcl-update/mfilecache -name '*.bin' | head -3
