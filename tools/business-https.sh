set -eu
# Existing approved host and loopback service only. No auth-policy changes.
target=/etc/caddy/resources.d/civilization-reset.caddy
backup="${target}.before-business-$(date +%s)"
# Backups must be outside the wildcard-imported directory.
backup="/etc/caddy/$(basename "$backup")"
sudo test -f "$target"
curl --fail --silent --max-time 5 http://127.0.0.1:8787/health >/dev/null
sudo cp "$target" "$backup"
restore() {
    sudo cp "$backup" "$target"
    sudo systemctl reload caddy
}
trap 'restore' EXIT
sudo tee "$target" >/dev/null <<'EOF'
res.likebing.asia {
    header X-Content-Type-Options nosniff
    @business path /v1/* /room /tutorial/open /training/open /training/status /training/action /training/save
    handle @business {
        request_body {
            max_size 1MB
        }
        reverse_proxy 127.0.0.1:8787
    }
    @private path /dev/* /internal/* /admin/*
    handle @private {
        respond 404
    }
    handle {
        root * /srv/civilization-reset-res
        header Access-Control-Allow-Origin *
        file_server
    }
}
EOF
sudo caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile
sudo systemctl reload caddy
curl --fail --silent --max-time 10 --resolve res.likebing.asia:443:127.0.0.1 https://res.likebing.asia/health.txt >/dev/null
status=$(curl --silent --output /dev/null --write-out '%{http_code}' --max-time 10 --resolve res.likebing.asia:443:127.0.0.1 https://res.likebing.asia/v1/servers)
test "$status" = 401
for route in /dev/login /internal/v1/content/drafts; do
    status=$(curl --silent --output /dev/null --write-out '%{http_code}' --max-time 10 --resolve res.likebing.asia:443:127.0.0.1 "https://res.likebing.asia$route")
    test "$status" = 404
done
trap - EXIT
printf 'Business HTTPS gateway verified locally; external/device verification still required.\n'
