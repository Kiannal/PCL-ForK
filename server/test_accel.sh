#!/bin/bash
F=$(find /www/wwwroot/pcl-update/mfilecache -name '*.bin' | head -1)
if [ -z "$F" ]; then
  echo "cache empty"
  exit 0
fi
REL=${F#/www/wwwroot/pcl-update/mfilecache/}
echo "file=$REL"
echo "--- 无 Range ---"
curl -s -D - -o /dev/null "http://127.0.0.1:8899/accel_test.php?f=$REL" | head -5
echo "--- 带 Range ---"
curl -s -D - -o /dev/null -r 0-65535 "http://127.0.0.1:8899/accel_test.php?f=$REL" | head -6
rm -f /www/wwwroot/pcl-update/accel_test.php
