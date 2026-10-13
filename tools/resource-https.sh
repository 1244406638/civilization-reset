set -eu
# Fixed, user-approved resource-only host. No application proxy or build upload.
if ! command -v caddy >/dev/null; then
    sudo apt-get update -qq
    sudo DEBIAN_FRONTEND=noninteractive apt-get install -y caddy
fi
sudo install -d -m 755 /srv/civilization-reset-res /etc/caddy/resources.d
if ! sudo test -f /etc/caddy/Caddyfile.before-resources; then
    sudo cp /etc/caddy/Caddyfile /etc/caddy/Caddyfile.before-resources
fi
if ! sudo grep -q '^import /etc/caddy/resources.d/\*' /etc/caddy/Caddyfile; then
    printf '\nimport /etc/caddy/resources.d/*\n' | sudo tee -a /etc/caddy/Caddyfile >/dev/null
fi
# Preserve an already configured business gateway on the same host.
if ! sudo test -f /etc/caddy/resources.d/civilization-reset.caddy; then
sudo tee /etc/caddy/resources.d/civilization-reset.caddy >/dev/null <<'EOF'
res.likebing.asia {
    root * /srv/civilization-reset-res
    header X-Content-Type-Options nosniff
    header Access-Control-Allow-Origin *
    file_server
}
EOF
fi
printf 'civilization-reset resource endpoint ready\n' | sudo tee /srv/civilization-reset-res/health.txt >/dev/null
sudo caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile
sudo systemctl enable --now caddy
sudo systemctl reload caddy
sudo systemctl is-active caddy
curl --fail --silent http://127.0.0.1:8787/health
