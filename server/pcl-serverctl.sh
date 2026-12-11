#!/bin/bash
# PCL-ForK 开服控制：由 systemd 常驻，每秒检查一次性指令文件
CTL_DIR=/www/pcl-server-ctl
UNIT=mc-26.3-fabric
mkdir -p "$CTL_DIR"
while true; do
    if [ -f "$CTL_DIR/cmd" ]; then
        action=$(head -n1 "$CTL_DIR/cmd" 2>/dev/null | tr -cd 'a-z')
        nonce=$(sed -n '2p' "$CTL_DIR/cmd" 2>/dev/null | tr -cd 'a-zA-Z0-9')
        case "$action" in
            start|stop|restart)
                systemctl "$action" "$UNIT" >/dev/null 2>&1
                ;;
        esac
        state=$(systemctl is-active "$UNIT" 2>/dev/null)
        printf '{"action":"%s","nonce":"%s","state":"%s","ts":%s}\n' \
            "$action" "$nonce" "$state" "$(date +%s)" > "$CTL_DIR/state.json.tmp"
        mv "$CTL_DIR/state.json.tmp" "$CTL_DIR/state.json"
        rm -f "$CTL_DIR/cmd"
    fi
    sleep 1
done
